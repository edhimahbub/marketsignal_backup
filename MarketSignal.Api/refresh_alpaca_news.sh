#!/usr/bin/env bash
set -euo pipefail

cd /root/softfire-core/MarketSignal/MarketSignal.Api

# Alpaca API credentials
export APCA_API_KEY_ID="PKWSGUKVWZZATQO437JC3HJHL6"
export APCA_API_SECRET_KEY="H3hvESxKf39BKU4njhM85XMryRP2McSgvCTFmGgQQeHB"

# MongoDB
export MONGO_URI="mongodb://localhost:27017"
export MONGO_DB="marketsignal_db"

LOG_TS="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
echo "[$LOG_TS] Starting Alpaca News refresh"

PYTHON_BIN="${PYTHON_BIN:-python3}"
if [ -x ".venv/bin/python" ]; then
  PYTHON_BIN=".venv/bin/python"
fi

"$PYTHON_BIN" alpaca_news_ingest.py

echo "[$LOG_TS] Alpaca News refresh completed"
