#!/usr/bin/env bash
set -euo pipefail

if [[ "${GITHUB_ACTIONS:-}" != "true" ]]; then
    echo "Caddy host routing uses a temporary Docker Compose project and is CI-only." >&2
    exit 2
fi

repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)
project_name="novais-test-caddy-${GITHUB_RUN_ID:-local}-${RANDOM}"
if [[ ! "$project_name" =~ ^novais-test-caddy-[A-Za-z0-9-]+$ ]]; then
    echo "Refusing unexpected Caddy test project name." >&2
    exit 2
fi

test_port=$((20000 + RANDOM % 30000))
tailscale_api_port=$((test_port + 1))
compose_override=$(mktemp)
printf 'services:\n  web:\n    ports:\n      - "127.0.0.1:%s:8080"\n      - "127.0.0.1:%s:8081"\n' "$test_port" "$tailscale_api_port" > "$compose_override"
compose=(docker compose
    --project-name "$project_name"
    --env-file "$repo_root/server/deploy/.env.example"
    --file "$repo_root/server/deploy/compose.yaml"
    --file "$compose_override")

cleanup() {
    exit_code=$?
    trap - EXIT INT TERM
    if [[ "$project_name" =~ ^novais-test-caddy-[A-Za-z0-9-]+$ ]]; then
        "${compose[@]}" down --volumes --remove-orphans >/dev/null || \
            echo "Could not clean isolated Compose project '$project_name'." >&2
    fi
    rm -f -- "$compose_override"
    exit "$exit_code"
}
trap cleanup EXIT INT TERM

SERVER_API_IMAGE=novais-server-api:ci \
SERVER_WEB_IMAGE=novais-server-web:ci \
SERVER_BACKUP_IMAGE=novais-server-backup:ci \
    "${compose[@]}" up --detach --wait postgres api web

request_code() {
    local host_name=$1
    local path=$2
    curl --silent --show-error --output /dev/null --write-out '%{http_code}' \
        --header "Host: $host_name" "http://127.0.0.1:$test_port$path"
}

request_code_on_port() {
    local port=$1
    local host_name=$2
    local path=$3
    curl --silent --show-error --output /dev/null --write-out '%{http_code}' \
        --header "Host: $host_name" "http://127.0.0.1:$port$path"
}

api_ready=false
for attempt in $(seq 1 60); do
    if [[ "$(request_code api.example.invalid /health || true)" == "200" ]]; then
        api_ready=true
        break
    fi
    sleep 1
done
if [[ "$api_ready" != true ]]; then
    echo "The API host did not become ready through Caddy." >&2
    exit 1
fi

api_health=$(request_code api.example.invalid /health)
api_host_denied=$(request_code api.example.invalid /api/admin/state)
panel_host_denied=$(request_code painel.example.invalid /v1/installations)
api_route_forwarded=$(request_code api.example.invalid /v1/installations)
panel_route_forwarded=$(request_code painel.example.invalid /api/admin/state)
tailscale_api_health=$(request_code_on_port "$tailscale_api_port" novais-server.example-tailnet.ts.net /health)
tailscale_api_route_forwarded=$(request_code_on_port "$tailscale_api_port" novais-server.example-tailnet.ts.net /v1/installations)
tailscale_panel_denied=$(request_code_on_port "$tailscale_api_port" novais-server.example-tailnet.ts.net /api/admin/state)

if [[ "$api_health" != "200" || "$api_host_denied" != "404" || "$panel_host_denied" != "404" ||
    "$api_route_forwarded" != "405" || "$panel_route_forwarded" != "401" ||
    "$tailscale_api_health" != "200" || "$tailscale_api_route_forwarded" != "405" || "$tailscale_panel_denied" != "404" ]]; then
    echo "Unexpected Caddy host routing: health=$api_health apiHostApi=$api_host_denied panelHostV1=$panel_host_denied apiV1=$api_route_forwarded panelApi=$panel_route_forwarded tailscaleHealth=$tailscale_api_health tailscaleV1=$tailscale_api_route_forwarded tailscalePanel=$tailscale_panel_denied" >&2
    exit 1
fi

echo 'Caddy denied cross-host routes and the Tailscale Funnel API listener denied panel paths; allowed routes reached the API.'

# One MagicDNS name serves both sites on Tailscale; Caddy must start and keep the panel on :8080.
tailscale_host=novais-server.example-tailnet.ts.net
API_DOMAIN=$tailscale_host PANEL_DOMAIN=$tailscale_host WEB_API_HOST=api.tailscale.invalid \
SERVER_API_IMAGE=novais-server-api:ci \
SERVER_WEB_IMAGE=novais-server-web:ci \
SERVER_BACKUP_IMAGE=novais-server-backup:ci \
    "${compose[@]}" up --detach --wait --no-deps web
shared_host_panel=$(request_code "$tailscale_host" /)
shared_host_panel_api=$(request_code "$tailscale_host" /api/admin/state)
shared_host_funnel_health=$(request_code_on_port "$tailscale_api_port" "$tailscale_host" /health)
shared_host_funnel_panel=$(request_code_on_port "$tailscale_api_port" "$tailscale_host" /)
if [[ "$shared_host_panel" != "200" || "$shared_host_panel_api" != "401" ||
    "$shared_host_funnel_health" != "200" || "$shared_host_funnel_panel" != "404" ]]; then
    echo "Unexpected shared-host routing: panel=$shared_host_panel panelApi=$shared_host_panel_api funnelHealth=$shared_host_funnel_health funnelPanel=$shared_host_funnel_panel" >&2
    exit 1
fi
echo 'Caddy served the panel and the API-only listener with one shared Tailscale hostname.'

# The header checks below need the default hosts again.
SERVER_API_IMAGE=novais-server-api:ci \
SERVER_WEB_IMAGE=novais-server-web:ci \
SERVER_BACKUP_IMAGE=novais-server-backup:ci \
    "${compose[@]}" up --detach --wait --no-deps web

(
    cd "$repo_root/server/web"
    NOVAIS_CSP_PANEL_URL="http://painel.example.invalid:$test_port/" \
    NOVAIS_CSP_API_URL="http://127.0.0.1:$test_port/health" \
    NOVAIS_CSP_API_HOST=api.example.invalid \
        pnpm exec playwright test e2e/security-headers.spec.ts
)
