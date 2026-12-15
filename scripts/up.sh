#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

if [ ! -f ".env" ]; then
  echo "[setup] Creating .env from .env.example..."
  cp .env.example .env
fi

set -a
# shellcheck disable=SC1091
source .env
set +a

PROFILES=()
BUILD_FLAG=""
HAS_BACKEND=false
HAS_FRONTEND=false

if [ -f "docker/backend.Dockerfile" ] && find src/Backend -name "*.csproj" -print -quit 2>/dev/null | grep -q .; then
  HAS_BACKEND=true
  PROFILES+=("--profile" "backend")
  BUILD_FLAG="--build"
fi

if [ -f "docker/frontend.Dockerfile" ] && find src/Frontend -name "*.csproj" -print -quit 2>/dev/null | grep -q .; then
  HAS_FRONTEND=true
  if [ "$HAS_BACKEND" = true ]; then
    PROFILES+=("--profile" "frontend")
    BUILD_FLAG="--build"
  else
    echo "[info] Frontend found, waiting for Backend (`backend.Dockerfile` + `.csproj`) before starting frontend container."
  fi
fi

echo "[up] Starting Docker Compose stack (SQL Server${HAS_BACKEND:+, Backend=$HAS_BACKEND}${HAS_FRONTEND:+, Frontend=$HAS_FRONTEND})..."
docker compose "${PROFILES[@]}" up -d ${BUILD_FLAG:+"$BUILD_FLAG"} --wait

echo ""
docker compose "${PROFILES[@]}" ps
echo ""
echo "=== Running Endpoints ==="
echo "- SQL Server : localhost:${SQLSERVER_PORT:-1433} (db: ${SQLSERVER_DB:-LibraryManagementDb})"
if [ "$HAS_BACKEND" = true ]; then
  echo "- Backend API: http://localhost:${BACKEND_PORT:-8080} (Swagger: /swagger, Health: /health)"
else
  echo "- Backend API: not started yet (waiting for TV1 src/Backend/*.csproj + docker/backend.Dockerfile)"
fi
if [ "$HAS_FRONTEND" = true ] && [ "$HAS_BACKEND" = true ]; then
  echo "- Frontend   : http://localhost:${FRONTEND_PORT:-3000}"
else
  echo "- Frontend   : not started yet (waiting for TV3 src/Frontend/**/*.csproj + docker/frontend.Dockerfile)"
fi
