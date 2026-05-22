#!/usr/bin/env bash
set -euo pipefail

cd /root/softfire-core/MarketSignal/MarketSignal.Api

export TRUTHSOCIAL_USERNAME="rahmany2k"
export TRUTHSOCIAL_PASSWORD="1aQwLguFAQL7JYXIKyfvbs"
export TRUTHSOCIAL_HANDLE="realDonaldTrump"

export MONGO_URI="mongodb://localhost:27017"
export MONGO_DB="marketsignal_db"

LOG_TS="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
echo "[$LOG_TS] Starting TruthSocial refresh"

if truthbrush statuses realDonaldTrump | head -n 20 > trump_posts.jsonl; then
  echo "[$LOG_TS] Truthbrush fetch succeeded"
else
  echo "[$LOG_TS] Truthbrush fetch failed; keeping previous trump_posts.jsonl"
fi

PYTHON_BIN="${PYTHON_BIN:-python3}"
if [ -x ".venv/bin/python" ]; then
  PYTHON_BIN=".venv/bin/python"
fi

"$PYTHON_BIN" truthbrush_ingest_from_file.py

echo "[$LOG_TS] Refresh completed"
