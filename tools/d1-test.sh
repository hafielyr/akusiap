#!/usr/bin/env bash
# Runs the integration tests against a local Cloudflare D1 instead of SQLite files (CF-02): applies
# cloudflare/migrations with wrangler, starts the gateway test Worker (cloudflare/test) and points the shared test
# database at it. Schema tests still use their own SQLite files. Needs Node 20+.
# Usage: tools/d1-test.sh [extra dotnet test arguments, e.g. --filter FullyQualifiedName~Catalog]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PORT="${D1_TEST_PORT:-8799}"
STATE="$(mktemp -d)"

cd "$ROOT/cloudflare"
[ -d node_modules ] || npm ci --no-audit --no-fund
npx wrangler d1 migrations apply DB --local -c test/wrangler.jsonc --persist-to "$STATE" > "$STATE/migrations.log" 2>&1 \
  || { cat "$STATE/migrations.log"; exit 1; }

setsid npx wrangler dev -c test/wrangler.jsonc --ip 127.0.0.1 --port "$PORT" --persist-to "$STATE" \
  --show-interactive-dev-session=false > "$STATE/wrangler.log" 2>&1 &
WRANGLER=$!
cleanup() { kill -- -"$WRANGLER" 2>/dev/null || true; rm -rf "$STATE"; }
trap cleanup EXIT

for _ in $(seq 1 90); do
  curl -sf -o /dev/null "http://127.0.0.1:$PORT/" && break
  sleep 1
done
curl -sf -o /dev/null "http://127.0.0.1:$PORT/" || { echo "The gateway test Worker did not start:"; cat "$STATE/wrangler.log"; exit 1; }

cd "$ROOT"
AKUSIAP_TEST_D1="http://127.0.0.1:$PORT/d1/" dotnet test tests/Akusiap.IntegrationTests "$@"
