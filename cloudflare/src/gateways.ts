// Gateways between the app container and the Worker's bindings (CF-02, D-148).
//
// The container has no Cloudflare SDK: it makes plain HTTP requests to http://d1.internal/, http://kv.internal/ and
// http://r2.internal/, and the AppContainer Durable Object routes those hostnames here (interceptOutboundHttp). The
// handlers are plain functions so the local test Worker (test/gateway-entry.ts) serves exactly the same protocol.

import { WorkerEntrypoint } from "cloudflare:workers";

/** One SQL statement with positional parameters, as the app's D1 ADO.NET provider sends it. */
interface Statement {
  sql: string;
  params?: unknown[];
}

const json = (body: unknown, status = 200) => Response.json(body, { status });

const errorMessage = (error: unknown) => {
  const e = error as { message?: string; cause?: { message?: string } };
  return e?.cause?.message ?? e?.message ?? String(error);
};

const bind = (db: D1Database, statement: Statement) => db.prepare(statement.sql).bind(...(statement.params ?? []));

/**
 * D1. <c>POST query</c> runs one statement and returns rows by position with the column names first, so duplicate
 * names (joins) survive; <c>POST run</c> runs one statement and returns how many rows changed; <c>POST batch</c> runs
 * several statements as one SQLite transaction (all or nothing). SQL errors are 400 with the D1 message.
 */
export async function handleD1(request: Request, db: D1Database, action: string): Promise<Response> {
  if (request.method !== "POST") {
    return json({ error: "Use POST." }, 405);
  }

  try {
    switch (action) {
      case "query": {
        const statement = await request.json<Statement>();
        const [columns, ...rows] = await bind(db, statement).raw({ columnNames: true });
        return json({ columns: columns ?? [], rows });
      }
      case "run": {
        const statement = await request.json<Statement>();
        const result = await bind(db, statement).run();
        return json({ changes: result.meta.changes });
      }
      case "batch": {
        const { statements } = await request.json<{ statements: Statement[] }>();
        if (statements.length === 0) {
          return json({ changes: [] });
        }

        const results = await db.batch(statements.map((s) => bind(db, s)));
        return json({ changes: results.map((r) => r.meta.changes) });
      }
      default:
        return json({ error: `Unknown D1 action '${action}'.` }, 404);
    }
  } catch (error) {
    return json({ error: errorMessage(error) }, 400);
  }
}

/**
 * KV, used as the app's distributed cache. <c>GET key</c> returns the value or 404, <c>PUT key?ttl=seconds</c> stores
 * the body (KV's shortest expiry is 60 seconds), <c>DELETE key</c> removes it.
 */
export async function handleKv(request: Request, kv: KVNamespace, key: string, url: URL): Promise<Response> {
  if (!key) {
    return json({ error: "A key is required." }, 400);
  }

  switch (request.method) {
    case "GET": {
      const value = await kv.get(key, "arrayBuffer");
      return value === null ? new Response(null, { status: 404 }) : new Response(value);
    }
    case "PUT": {
      const ttl = Number(url.searchParams.get("ttl") ?? "0");
      await kv.put(key, await request.arrayBuffer(), ttl > 0 ? { expirationTtl: Math.max(60, Math.ceil(ttl)) } : {});
      return new Response(null, { status: 204 });
    }
    case "DELETE":
      await kv.delete(key);
      return new Response(null, { status: 204 });
    default:
      return json({ error: "Use GET, PUT or DELETE." }, 405);
  }
}

/**
 * R2, the app's file storage. <c>GET key</c> returns the object or 404, <c>PUT key</c> stores the body,
 * <c>DELETE key</c> removes it, and <c>GET ?prefix=p</c> (no key) lists the keys under a prefix as JSON.
 */
export async function handleR2(request: Request, bucket: R2Bucket, key: string, url: URL): Promise<Response> {
  if (!key) {
    if (request.method !== "GET") {
      return json({ error: "A key is required." }, 400);
    }

    const prefix = url.searchParams.get("prefix") ?? "";
    const keys: string[] = [];
    let cursor: string | undefined;
    do {
      const page = await bucket.list({ prefix, cursor });
      keys.push(...page.objects.map((o) => o.key));
      cursor = page.truncated ? page.cursor : undefined;
    } while (cursor);
    return json({ keys });
  }

  switch (request.method) {
    case "GET": {
      const object = await bucket.get(key);
      return object === null
        ? new Response(null, { status: 404 })
        : new Response(object.body, { headers: { "content-type": object.httpMetadata?.contentType ?? "application/octet-stream" } });
    }
    case "PUT":
      await bucket.put(key, await request.arrayBuffer(), {
        httpMetadata: { contentType: request.headers.get("content-type") ?? "application/octet-stream" },
      });
      return new Response(null, { status: 204 });
    case "DELETE":
      await bucket.delete(key);
      return new Response(null, { status: 204 });
    default:
      return json({ error: "Use GET, PUT or DELETE." }, 405);
  }
}

/** The key or action after the gateway's base path, for example "query" or "data-protection/key-1.xml". */
export const remainder = (url: URL, base = "/") => decodeURIComponent(url.pathname.slice(base.length));

export class D1Gateway extends WorkerEntrypoint<Env> {
  override fetch(request: Request) {
    return handleD1(request, this.env.DB, remainder(new URL(request.url)));
  }
}

export class KvGateway extends WorkerEntrypoint<Env> {
  override fetch(request: Request) {
    const url = new URL(request.url);
    return handleKv(request, this.env.CACHE, remainder(url), url);
  }
}

export class R2Gateway extends WorkerEntrypoint<Env> {
  override fetch(request: Request) {
    const url = new URL(request.url);
    return handleR2(request, this.env.STORAGE, remainder(url), url);
  }
}
