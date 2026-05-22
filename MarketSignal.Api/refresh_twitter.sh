#!/usr/bin/env bash
set -euo pipefail

cd /root/softfire-core/MarketSignal/MarketSignal.Api

if [ -f .env ]; then
  set -a
  . ./.env
  set +a
fi

LOG_TS="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
echo "[$LOG_TS] Starting Twitter/X refresh"

cd twitter-x
node collect_twitter.mjs
cd ..

PYTHON_BIN="${PYTHON_BIN:-python3}"
if [ -x ".venv/bin/python" ]; then
  PYTHON_BIN=".venv/bin/python"
fi

"$PYTHON_BIN" twitter_ingest_from_file.py

echo "[$LOG_TS] Twitter/X refresh completed"
