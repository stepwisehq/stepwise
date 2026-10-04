#!/usr/bin/env bash
set -euo pipefail

image=${1:?Usage: smoke-image.sh IMAGE [DIAGNOSTICS_DIRECTORY]}
diagnostics=${2:-artifacts/image-smoke}
mkdir -p "$diagnostics"
resource="stepwise-ci-$(date +%s)-$$"
network="$resource"
postgres="$resource-postgres"
app="$resource-app"

cleanup() {
    status=$?
    trap - EXIT
    docker logs "$app" > "$diagnostics/app.log" 2>&1 || true
    docker logs "$postgres" > "$diagnostics/postgres.log" 2>&1 || true
    docker inspect "$app" "$postgres" > "$diagnostics/containers.json" 2>&1 || true
    docker rm -f -v "$app" "$postgres" > /dev/null 2>&1 || true
    docker network rm "$network" > /dev/null 2>&1 || true
    exit "$status"
}
trap cleanup EXIT

docker image inspect "$image" > "$diagnostics/image.json"
docker network create "$network" > /dev/null
docker run -d --name "$postgres" --network "$network" --network-alias postgres \
    -e POSTGRES_DB=stepwise -e POSTGRES_PASSWORD=smoke-password \
    pgvector/pgvector:0.8.1-pg18-trixie > /dev/null

ready=false
for attempt in {1..60}; do
    if docker exec "$postgres" pg_isready -U postgres -d stepwise > /dev/null 2>&1; then
        ready=true
        break
    fi
    sleep 2
done
[[ "$ready" == true ]]

docker run -d --name "$app" --network "$network" -p 127.0.0.1::5000 \
    -e ASPNETCORE_ENVIRONMENT=Production \
    -e 'SW_ConnectionStrings__DefaultConnection=Host=postgres;Database=stepwise;Username=postgres;Password=smoke-password' \
    -e SW_Kestrel__Endpoints__https__Url=http://0.0.0.0:5000 \
    -e SW_Data__AutoMigrate=true -e SW_Search__SemanticEnabled=false \
    "$image" > /dev/null
port=$(docker inspect --format '{{(index (index .NetworkSettings.Ports "5000/tcp") 0).HostPort}}' "$app")
base="http://127.0.0.1:$port"
ready=false
for attempt in {1..90}; do
    if curl --fail --silent --show-error --max-time 5 "$base/api/v1/auth" \
        -o "$diagnostics/auth.json" 2> "$diagnostics/readiness.log"; then
        ready=true
        break
    fi
    [[ $(docker inspect --format '{{.State.Running}}' "$app") == true ]]
    sleep 2
done
[[ "$ready" == true ]]

curl --fail --silent --show-error --max-time 10 "$base/" -o "$diagnostics/index.html"
python3 - "$base" "$diagnostics" <<'PY'
import json, pathlib, re, sys, urllib.request
base, directory = sys.argv[1:]
path = pathlib.Path(directory)
auth = json.loads((path / 'auth.json').read_text())
assert any(method['provider'] == 'Password' for method in auth['methods']), auth
assert auth['developmentUsers'] == [], auth
html = (path / 'index.html').read_text()
assets = re.findall(r'(?:src|href)="(/assets/[^\"]+\.(?:js|css))"', html)
assert any(asset.endswith('.js') for asset in assets), html
assert any(asset.endswith('.css') for asset in assets), html
for asset in assets:
    with urllib.request.urlopen(base + asset, timeout=10) as response:
        assert response.status == 200 and response.read(), asset
PY

# This route queries Identity's users table; a SPA fallback cannot satisfy it.
status=$(curl --silent --show-error --max-time 10 -o "$diagnostics/login.json" -w '%{http_code}' \
    -H 'Content-Type: application/json' \
    -d '{"userName":"missing@smoke.invalid","password":"unused"}' "$base/api/v1/auth/login")
[[ "$status" == 401 ]]
python3 - "$diagnostics/login.json" <<'PY'
import json, sys
assert json.load(open(sys.argv[1])) is False
PY

docker exec "$postgres" psql -U postgres -d stepwise -v ON_ERROR_STOP=1 -Atc \
    "SELECT EXISTS (SELECT FROM pg_extension WHERE extname = 'vector')
        AND EXISTS (SELECT FROM __ef_migrations_history)
        AND EXISTS (SELECT FROM stepwise_system WHERE is_initialized);" \
    > "$diagnostics/database.txt"
[[ $(cat "$diagnostics/database.txt") == t ]]
docker exec "$app" sh -c 'test "$(id -u)" != 0 && test -x /stepwise/StepWise.Server'
printf 'Smoke passed: Production API, database migrations/initialization/pgvector, SPA assets, non-root executable (%s)\n' "$image"
