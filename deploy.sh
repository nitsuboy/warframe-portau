#!/usr/bin/env bash
# Deploy Portau on the VPS that runs docker compose.
#
#   ./deploy.sh                # pull, build, restart, wait for health
#   ./deploy.sh --no-pull      # skip git pull (deploy the working tree)
#   ./deploy.sh --no-build     # reuse the images already built
#   ./deploy.sh --allow-dirty  # tolerate local changes during git pull
#   ./deploy.sh --dry-run      # print the steps and exit
#
# It assumes the repository (with the gamekit submodule) and a .env file with
# DOMAIN and PAGES_HOST already exist next to this script.

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

PULL=1
BUILD=1
ALLOW_DIRTY=0
DRY_RUN=0
HEALTH_TIMEOUT=180

for arg in "$@"; do
  case "$arg" in
    --no-pull) PULL=0 ;;
    --no-build) BUILD=0 ;;
    --allow-dirty) ALLOW_DIRTY=1 ;;
    --dry-run) DRY_RUN=1 ;;
    -h|--help)
      sed -n '2,12p' "$0" | sed 's/^# \{0,1\}//'
      exit 0
      ;;
    *)
      echo "unknown argument: $arg" >&2
      exit 2
      ;;
  esac
done

log() { printf '\n==> %s\n' "$*"; }
warn() { printf 'warning: %s\n' "$*" >&2; }
die() { printf 'error: %s\n' "$*" >&2; exit 1; }

run() {
  if [ "$DRY_RUN" = 1 ]; then
    printf '  + %s\n' "$*"
    return 0
  fi
  "$@"
}

capture() {
  if [ "$DRY_RUN" = 1 ]; then
    return 0
  fi
  "$@"
}

log "preflight"

[ "$DRY_RUN" = 1 ] || command -v docker >/dev/null 2>&1 || die "docker not found"
[ "$DRY_RUN" = 1 ] || command -v curl >/dev/null 2>&1 || die "curl not found (needed for the endpoint check)"
[ "$DRY_RUN" = 1 ] || docker compose version >/dev/null 2>&1 || die "docker compose v2 not available"
[ -f docker-compose.yml ] || die "docker-compose.yml not found; run from the repository root"
[ -f .env ] || die ".env missing: cp .env.example .env and set DOMAIN and PAGES_HOST"
[ -d gamekit/web/src/kit ] || die "gamekit submodule missing: git submodule update --init --recursive"

DOMAIN="${DOMAIN:-$(sed -n 's/^DOMAIN=//p' .env | head -1 | tr -d '\r')}"
[ -n "$DOMAIN" ] || die "DOMAIN is empty in .env"

log "configuration"
echo "  domain: $DOMAIN"
echo "  pull:   $([ "$PULL" = 1 ] && echo yes || echo no)"
echo "  build:  $([ "$BUILD" = 1 ] && echo yes || echo no)"
if [ "$DRY_RUN" = 1 ]; then echo "  dry run: yes"; fi

if [ "$PULL" = 1 ]; then
  log "updating sources"

  if [ "$DRY_RUN" = 1 ] || git rev-parse --git-dir >/dev/null 2>&1; then
    if [ "$ALLOW_DIRTY" = 0 ] && [ "$DRY_RUN" = 0 ] && [ -n "$(git status --porcelain)" ]; then
      die "working tree is dirty; commit/stash it or pass --allow-dirty"
    fi
    run git pull --ff-only
    run git submodule update --init --recursive
  else
    warn "not a git checkout, skipping pull"
  fi
fi

if [ "$BUILD" = 1 ]; then
  log "building images"
  run docker compose build api web
fi

log "starting stack"
run docker compose up -d --remove-orphans

if [ "$DRY_RUN" = 0 ]; then
  log "waiting for the API healthcheck"  api_id=$(docker compose ps -q api)
  [ -n "$api_id" ] || die "api container did not start"

  deadline=$(( $(date +%s) + HEALTH_TIMEOUT ))
  status=starting
  while :; do
    status=$(docker inspect --format '{{if .State.Health}}{{.State.Health.Status}}{{else}}unknown{{end}}' "$api_id" 2>/dev/null || echo missing)
    case "$status" in
      healthy) break ;;
      missing|exited|dead|unhealthy)
        docker compose logs --tail 40 api >&2 || true
        die "api container is $status"
        ;;
    esac
    if [ "$(date +%s)" -ge "$deadline" ]; then
      docker compose logs --tail 40 api >&2 || true
      die "api did not become healthy within ${HEALTH_TIMEOUT}s (last status: $status)"
    fi
    sleep 3
  done
  echo "  api: healthy"

  log "checking the public endpoint"
  code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 15 "https://$DOMAIN/health" || true)
  if [ "$code" = "200" ]; then
    echo "  https://$DOMAIN/health -> 200"
  else
    warn "https://$DOMAIN/health returned '${code:-no response}'"
    warn "check DNS, ports 80/443 and the caddy logs: docker compose logs caddy"
  fi

  log "pruning dangling images"
  docker image prune -f >/dev/null

  log "state"
  docker compose ps
  echo
  echo "deployed: https://$DOMAIN"
else
  log "dry run complete: no changes made"
fi
