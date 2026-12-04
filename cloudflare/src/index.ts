// The Pilar Pintar Worker (CF-03, D-150). Every request goes to one container running the ASP.NET Core app, managed by
// the AppContainer Durable Object. The container reaches D1, R2 and KV through the gateways in ./gateways.ts: its
// requests to http://d1.internal/, http://r2.internal/ and http://kv.internal/ are routed to them, so it needs no
// Cloudflare credentials. The Worker's cron runs the app's background jobs.

import { DurableObject } from "cloudflare:workers";

export { D1Gateway, KvGateway, R2Gateway } from "./gateways";

/** The port Kestrel listens on inside the container (ASPNETCORE_HTTP_PORTS in the Dockerfile). */
const APP_PORT = 8080;

/** One app instance: D1 serializes writes anyway, and the app keeps small caches in memory. */
const INSTANCE_NAME = "app";

/** Paths the public may never reach; the app's job endpoint is only for the cron below. */
const INTERNAL_PREFIX = "/internal/";

/** How long the container stays up without requests. The 5-minute cron keeps it warm in practice. */
const INACTIVITY_TIMEOUT_MS = 30 * 60 * 1000;

/** How long a cold start may take before visitors get a 503. */
const STARTUP_TIMEOUT_MS = 90 * 1000;

/** How long the app gets to stop cleanly (ASP.NET Core's default shutdown is 30 s) before it is destroyed. */
const STOP_TIMEOUT_MS = 35 * 1000;

const sleep = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

const unavailable = () =>
  new Response("Layanan sedang dimulai ulang. Coba lagi sebentar lagi.", {
    status: 503,
    headers: { "retry-after": "10", "content-type": "text/plain; charset=utf-8" },
  });

export class AppContainer extends DurableObject<Env> {
  private starting: Promise<void> | undefined;

  /** Set once this object has checked that the running container has the current settings. */
  private checked = false;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    // The Durable Object can restart while its container keeps running; keep the container's timeout then.
    if (ctx.container?.running) {
      ctx.blockConcurrencyWhile(() => ctx.container!.setInactivityTimeout(INACTIVITY_TIMEOUT_MS));
    }
  }

  override async fetch(request: Request): Promise<Response> {
    try {
      await this.ensureRunning();
    } catch (error) {
      console.error("The app container did not start", error);
      return unavailable();
    }

    try {
      return await this.container.getTcpPort(APP_PORT).fetch(forwarded(request));
    } catch (error) {
      // The container stopped under this request (a rollout or a crash); the next request checks it again.
      console.error("Forwarding to the app container failed", error);
      this.checked = false;
      return unavailable();
    }
  }

  /** Runs the background jobs that are due (the app's POST /internal/jobs/tick). Called by the Worker's cron. */
  async tick(): Promise<string> {
    await this.ensureRunning();
    const response = await this.container.getTcpPort(APP_PORT).fetch(`http://app${INTERNAL_PREFIX}jobs/tick`, {
      method: "POST",
      headers: { "x-jobs-key": await this.tickKey() },
    });
    const body = await response.text();
    if (!response.ok) {
      throw new Error(`Job tick failed: ${response.status} ${body}`);
    }

    return body;
  }

  private get container(): Container {
    const container = this.ctx.container;
    if (!container) {
      throw new Error("AppContainer has no container: check the containers entry in wrangler.jsonc.");
    }

    return container;
  }

  private async ensureRunning(): Promise<void> {
    if (this.container.running && this.checked && !this.starting) {
      return;
    }

    this.starting ??= this.start().finally(() => {
      this.starting = undefined;
    });
    await this.starting;
  }

  private async start(): Promise<void> {
    const container = this.container;
    const env = await this.containerEnv();
    const settings = await fingerprint(env);
    if (container.running && (await this.ctx.storage.get<string>("settings")) !== settings) {
      // A deploy or `wrangler secret put` changed the settings; the app reads them only at start.
      console.log("Settings changed; restarting the app container.");
      container.signal(15);
      await Promise.race([container.monitor().catch(() => undefined), sleep(STOP_TIMEOUT_MS)]);
      if (container.running) {
        await container.destroy("did not stop after SIGTERM");
      }
    }

    if (!container.running) {
      // Intercepts last until the container stops, so they are set again before every start.
      await container.interceptOutboundHttp("d1.internal", this.ctx.exports.D1Gateway({ props: {} }));
      await container.interceptOutboundHttp("kv.internal", this.ctx.exports.KvGateway({ props: {} }));
      await container.interceptOutboundHttp("r2.internal", this.ctx.exports.R2Gateway({ props: {} }));
      // Internet access stays on: the app sends email (SMTP), calls DOKU and signs in with Google.
      container.start({ enableInternet: true, env });
      await this.ctx.storage.put("settings", settings);
      this.ctx.waitUntil(
        container.monitor().then(
          () => console.log("The app container stopped."),
          (error: unknown) => console.error("The app container exited with an error", error),
        ),
      );
    }

    await container.setInactivityTimeout(INACTIVITY_TIMEOUT_MS);
    await this.waitUntilReady();
    this.checked = true;
  }

  /**
   * start() returns before Kestrel listens; poll /health until the app itself answers. Its JSON report counts even
   * when D1 is unhealthy (503), so visitors then get the app's own error pages.
   */
  private async waitUntilReady(): Promise<void> {
    const deadline = Date.now() + STARTUP_TIMEOUT_MS;
    let last: unknown = "no answer";
    while (Date.now() < deadline) {
      try {
        const response = await this.container.getTcpPort(APP_PORT).fetch("http://app/health");
        await response.body?.cancel();
        if (response.headers.get("content-type")?.includes("application/json")) {
          return;
        }

        last = `HTTP ${response.status}`;
      } catch (error) {
        last = error;
      }

      await sleep(300);
    }

    throw new Error(`The app did not answer on port ${APP_PORT} within ${STARTUP_TIMEOUT_MS / 1000} s: ${String(last)}`);
  }

  /**
   * The app's settings: where the gateways are, the job key, and every Worker variable or secret whose name is an
   * ASP.NET Core setting (contains "__", for example Doku__SecretKey, or starts with ASPNETCORE_ or DOTNET_).
   */
  private async containerEnv(): Promise<Record<string, string>> {
    const settings: Record<string, string> = {};
    for (const [name, value] of Object.entries(this.env as unknown as Record<string, unknown>)) {
      if (typeof value === "string" && (name.includes("__") || name.startsWith("ASPNETCORE_") || name.startsWith("DOTNET_"))) {
        settings[name] = value;
      }
    }

    return {
      ...settings,
      ConnectionStrings__Default: "D1 Gateway=http://d1.internal/",
      Cache__Gateway: "http://kv.internal/",
      Storage__Gateway: "http://r2.internal/",
      Jobs__TickKey: await this.tickKey(),
      Jobs__TickMinutes: "5",
      ASPNETCORE_FORWARDEDHEADERS_ENABLED: "true",
    };
  }

  /** A random key, kept in this object's storage, that only this object sends to the job endpoint. */
  private async tickKey(): Promise<string> {
    let key = await this.ctx.storage.get<string>("tick-key");
    if (!key) {
      const bytes = crypto.getRandomValues(new Uint8Array(32));
      key = [...bytes].map((b) => b.toString(16).padStart(2, "0")).join("");
      await this.ctx.storage.put("tick-key", key);
    }

    return key;
  }
}

/** A short hash of the container's settings, to notice when a deploy or a secret changed them. */
async function fingerprint(env: Record<string, string>): Promise<string> {
  const text = JSON.stringify(Object.entries(env).sort(([a], [b]) => (a < b ? -1 : a > b ? 1 : 0)));
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text));
  return [...new Uint8Array(digest)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

/**
 * The visitor's request as the app should see it: plain HTTP to Kestrel with the public host, and the original scheme
 * and client address in X-Forwarded-* (the app trusts them; nothing but this Worker can reach the container).
 */
function forwarded(request: Request): Request {
  const url = new URL(request.url);
  const headers = new Headers(request.headers);
  headers.set("x-forwarded-proto", url.protocol.replace(":", ""));
  headers.set("x-forwarded-host", url.host);
  headers.set("x-forwarded-for", request.headers.get("cf-connecting-ip") ?? "");
  return new Request(`http://${url.host}${url.pathname}${url.search}`, {
    method: request.method,
    headers,
    body: request.body,
    redirect: "manual",
  });
}

export default {
  async fetch(request, env): Promise<Response> {
    const url = new URL(request.url);
    if (url.pathname.startsWith(INTERNAL_PREFIX)) {
      return new Response("Not found", { status: 404 });
    }

    return env.APP.getByName(INSTANCE_NAME).fetch(request);
  },

  async scheduled(_controller, env): Promise<void> {
    // Awaited, so a failed tick shows as a failed cron run in the dashboard.
    console.log("Jobs ran", await env.APP.getByName(INSTANCE_NAME).tick());
  },
} satisfies ExportedHandler<Env>;
