#!/usr/bin/env bash
set -euo pipefail

cd /root/softfire-core/MarketSignal/MarketSignal.Api

if [ -f .env ]; then
  set -a
  . ./.env
  set +a
fi

LOG_TS="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
echo "[$LOG_TS] Starting Reddit refresh"

PYTHON_BIN="${PYTHON_BIN:-python3}"
if [ -x ".venv/bin/python" ]; then
  PYTHON_BIN=".venv/bin/python"
fi

"$PYTHON_BIN" reddit_ingest.py

echo "[$LOG_TS] Reddit refresh completed"
