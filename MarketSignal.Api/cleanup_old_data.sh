#!/usr/bin/env bash
set -euo pipefail

PYTHON_BIN="${PYTHON_BIN:-python3}"
if [ -x ".venv/bin/python" ]; then
  PYTHON_BIN=".venv/bin/python"
fi

"$PYTHON_BIN" - <<'PY'
from datetime import datetime, timedelta, timezone
from mongo_store import get_db

cutoff = datetime.now(timezone.utc).replace(tzinfo=None) - timedelta(days=7)
db = get_db()

db.news_items.delete_many({"PublishedAt": {"$lt": cutoff}})
db.api_health_logs.delete_many({"CheckedAt": {"$lt": cutoff}})
db.system_status_snapshots.delete_many({"CapturedAt": {"$lt": cutoff}})
PY

echo "Old data cleanup completed at $(date -u)"
