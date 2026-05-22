import os
from datetime import date, datetime, time, timezone
from decimal import Decimal

from pymongo import ASCENDING, MongoClient


MONGO_URI = os.getenv("MONGO_URI", os.getenv("MongoDb__ConnectionString", "mongodb://localhost:27017"))
MONGO_DB = os.getenv("MONGO_DB", os.getenv("MongoDb__DatabaseName", "marketsignal_db"))
_INDEXES_READY = False


def _clean(value):
    if isinstance(value, Decimal):
        return float(value)
    if isinstance(value, datetime):
        return value.astimezone(timezone.utc).replace(tzinfo=None) if value.tzinfo else value
    if isinstance(value, date):
        return datetime.combine(value, time.min)
    if isinstance(value, dict):
        return {k: _clean(v) for k, v in value.items()}
    if isinstance(value, list):
        return [_clean(v) for v in value]
    return value


def get_db():
    return MongoClient(MONGO_URI)[MONGO_DB]


def ensure_indexes(db=None):
    global _INDEXES_READY
    if _INDEXES_READY:
        return

    if db is None:
        db = get_db()

    db.news_items.create_index([("SourceUrl", ASCENDING)], sparse=True)
    db.news_items.create_index(
        [("ExternalId", ASCENDING)],
        unique=True,
        partialFilterExpression={"ExternalId": {"$type": "string"}},
    )
    db.news_items.create_index([("PublishedAt", ASCENDING)])
    db.earnings_events.create_index([("Symbol", ASCENDING), ("ReportDate", ASCENDING)], unique=True)
    db.earnings_events.create_index([("ReportDate", ASCENDING)])
    db.api_health_logs.create_index([("CheckedAt", ASCENDING)])
    _INDEXES_READY = True


def upsert_news_item(document, existing_filter):
    db = get_db()
    ensure_indexes(db)
    now = datetime.now(timezone.utc).replace(tzinfo=None)
    clean_doc = _clean(document)
    created_at = clean_doc.pop("CreatedAt", now)
    clean_doc["UpdatedAt"] = now

    result = db.news_items.update_one(
        existing_filter,
        {
            "$set": clean_doc,
            "$setOnInsert": {"CreatedAt": created_at},
        },
        upsert=True,
    )
    return result.upserted_id is not None


def upsert_earnings_event(document):
    db = get_db()
    ensure_indexes(db)
    now = datetime.now(timezone.utc).replace(tzinfo=None)
    clean_doc = _clean(document)
    created_at = clean_doc.pop("CreatedAt", now)
    clean_doc["UpdatedAt"] = now

    result = db.earnings_events.update_one(
        {
            "Symbol": clean_doc["Symbol"],
            "ReportDate": clean_doc["ReportDate"],
        },
        {
            "$set": clean_doc,
            "$setOnInsert": {"CreatedAt": created_at},
        },
        upsert=True,
    )
    return result.upserted_id is not None
