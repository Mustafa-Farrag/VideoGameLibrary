#!/usr/bin/env bash
# VideoGameLibrary - one-command local setup (Docker Compose).
#
# Usage:
#   ./run.sh          build images, create .env on first run, start everything
#   ./run.sh logs     follow logs
#   ./run.sh down     stop containers (keeps the database volume)
#   ./run.sh reset    stop containers AND delete the database volume
#
# Non-interactive first run:
#   TWITCH_CLIENT_ID=xxx TWITCH_CLIENT_SECRET=yyy ./run.sh
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

API_IMAGE="videogamelibrary-api"
WEB_IMAGE="videogamelibrary-web"
WEB_URL="http://localhost:8080"
CMD="${1:-up}"

die()  { echo "ERROR: $*" >&2; exit 1; }
info() { echo "==> $*"; }

# Random alphanumeric string (no shell/compose/connection-string special characters).
rand() { LC_ALL=C tr -dc 'A-Za-z0-9' </dev/urandom | head -c "$1" || true; }

preflight() {
  command -v docker >/dev/null 2>&1 || die "Docker is not installed. Get Docker Desktop: https://www.docker.com/products/docker-desktop"
  docker compose version >/dev/null 2>&1 || die "'docker compose' (v2) is not available. Update Docker Desktop."
  docker info >/dev/null 2>&1 || die "Docker is installed but not running. Start Docker Desktop and retry."
}

preflight_build() {
  command -v dotnet >/dev/null 2>&1 || die "The .NET SDK is not installed (needed to build the container images). Get it: https://dotnet.microsoft.com/download"
  local major
  major="$(dotnet --version | cut -d. -f1)"
  [[ "$major" -ge 11 ]] || die "This project targets net11.0 but your SDK is $(dotnet --version). Install the .NET 11 SDK."
}

create_env() {
  local id="${TWITCH_CLIENT_ID:-}" secret="${TWITCH_CLIENT_SECRET:-}"
  echo
  echo "First run: IGDB needs free Twitch API credentials."
  echo "Create an app at https://dev.twitch.tv/console/apps (OAuth redirect URL: http://localhost), then copy the Client ID and a Client Secret."
  echo
  if [[ -z "$id" ]]; then
    [[ -t 0 ]] || die "No terminal to prompt on. Set TWITCH_CLIENT_ID and TWITCH_CLIENT_SECRET and rerun."
    read -r -p "Twitch Client ID: " id
  fi
  if [[ -z "$secret" ]]; then
    [[ -t 0 ]] || die "No terminal to prompt on. Set TWITCH_CLIENT_ID and TWITCH_CLIENT_SECRET and rerun."
    read -r -s -p "Twitch Client Secret: " secret
    echo
  fi
  [[ -n "$id" && -n "$secret" ]] || die "Both the Twitch Client ID and Client Secret are required."

  umask 077
  # SQL Server needs a complex password: the suffix guarantees upper + lower + digit.
  cat > .env <<EOF
APISERVICE_IMAGE=${API_IMAGE}:latest
APISERVICE_PORT=8080
WEBFRONTEND_IMAGE=${WEB_IMAGE}:latest
WEBFRONTEND_PORT=8080
SQL_PASSWORD=$(rand 20)aA1
CACHE_PASSWORD=$(rand 24)
TWITCH_CLIENT_ID=${id}
TWITCH_CLIENT_SECRET=${secret}
EOF
  info "Created .env with generated database/cache passwords (it is git-ignored; keep it private)."
}

build_images() {
  preflight_build
  info "Building ApiService image..."
  dotnet publish VideoGameLibrary.ApiService -t:PublishContainer -c Release \
    -p:ContainerRepository="$API_IMAGE" -p:ContainerImageTags=latest -nologo -v:minimal
  info "Building Web image..."
  dotnet publish VideoGameLibrary.Web -t:PublishContainer -c Release \
    -p:ContainerRepository="$WEB_IMAGE" -p:ContainerImageTags=latest -nologo -v:minimal
}

wait_for_web() {
  command -v curl >/dev/null 2>&1 || return 0
  info "Waiting for the web app (first start runs migrations and IGDB seeding; this can take a few minutes)..."
  local code
  for _ in $(seq 1 100); do
    code="$(curl -s -o /dev/null -w '%{http_code}' "$WEB_URL" || true)"
    [[ "$code" != "000" && "$code" != "502" && "$code" != "503" ]] && return 0
    sleep 3
  done
  echo "Still starting. Follow progress with: ./run.sh logs"
}

compose() { docker compose --env-file .env "$@"; }

require_env() { [[ -f .env ]] || die "No .env found - nothing has been started yet. Run ./run.sh first."; }

case "$CMD" in
  up)
    preflight
    [[ -f .env ]] || create_env
    build_images
    info "Starting containers..."
    compose up -d
    wait_for_web
    echo
    info "VideoGameLibrary is running:  $WEB_URL"
    echo "    logs:   ./run.sh logs"
    echo "    stop:   ./run.sh down"
    ;;
  logs)  preflight; require_env; compose logs -f --tail=100 ;;
  down)  preflight; require_env; compose down ;;
  reset)
    preflight; require_env
    read -r -p "This deletes the database volume (accounts, favorites, caches). Continue? [y/N] " ans
    [[ "$ans" =~ ^[Yy]$ ]] || { echo "Cancelled."; exit 0; }
    compose down -v
    ;;
  *) die "Unknown command '$CMD'. Use: up | logs | down | reset" ;;
esac
