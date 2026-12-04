// Local test Worker (CF-02): serves the same gateways the app container uses in production, over plain HTTP, so .NET
// tests can run the app against a local D1, KV and R2 (wrangler dev). Never deployed.
//
//   POST /d1/query | /d1/run | /d1/batch      GET|PUT|DELETE /kv/<key>      GET|PUT|DELETE /r2/<key>, GET /r2/?prefix=

import { handleD1, handleKv, handleR2, remainder } from "../src/gateways";

interface TestEnv {
  DB: D1Database;
  CACHE: KVNamespace;
  STORAGE: R2Bucket;
}

export default {
  fetch(request: Request, env: TestEnv): Promise<Response> | Response {
    const url = new URL(request.url);
    if (url.pathname.startsWith("/d1/")) {
      return handleD1(request, env.DB, remainder(url, "/d1/"));
    }

    if (url.pathname.startsWith("/kv/")) {
      return handleKv(request, env.CACHE, remainder(url, "/kv/"), url);
    }

    if (url.pathname.startsWith("/r2/")) {
      return handleR2(request, env.STORAGE, remainder(url, "/r2/"), url);
    }

    return url.pathname === "/" ? new Response("gateway test worker") : new Response("not found", { status: 404 });
  },
} satisfies ExportedHandler<TestEnv>;
