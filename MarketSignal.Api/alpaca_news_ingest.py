#!/usr/bin/env python3
import json
import os
from datetime import datetime, timezone, timedelta
from functools import lru_cache
from email.utils import parsedate_to_datetime

import requests
try:
    from transformers import pipeline
except Exception:
    pipeline = None
from dotenv import load_dotenv
from mongo_store import upsert_news_item
load_dotenv()

ALPACA_NEWS_URL = os.getenv("ALPACA_NEWS_URL", "https://data.alpaca.markets/v1beta1/news")
ALPACA_API_KEY = os.getenv("APCA_API_KEY_ID", "")
ALPACA_API_SECRET = os.getenv("APCA_API_SECRET_KEY", "")
ALPACA_NEWS_LIMIT = int(os.getenv("ALPACA_NEWS_LIMIT", "20"))

SOURCE_NAME = "Alpaca News"
CATEGORY_NAME = "Market News"


def parse_dt(value: str):
    if not value:
        return datetime.now(timezone.utc)

    try:
        return datetime.fromisoformat(value.replace("Z", "+00:00"))
    except Exception:
        pass

    try:
        return parsedate_to_datetime(value).astimezone(timezone.utc)
    except Exception:
        return datetime.now(timezone.utc)


@lru_cache(maxsize=1)
def get_finbert():
    if pipeline is None:
        return None

    return pipeline(
        "text-classification",
        model="ProsusAI/finbert",
        tokenizer="ProsusAI/finbert",
        return_all_scores=True
    )


def score_post(text: str, published_at):
    text = (text or "").strip()
    if not text:
        return "Neutral", 50, 50

    classifier = get_finbert()
    if classifier is None:
        return "Neutral", 50, 50

    result = classifier(text[:512])

    if isinstance(result, list) and len(result) > 0 and isinstance(result[0], list):
        result = result[0]

    scores = {}
    for item in result:
        if isinstance(item, dict) and "label" in item and "score" in item:
            scores[item["label"].lower()] = item["score"]

    positive = scores.get("positive", 0.0) * 100
    neutral = scores.get("neutral", 0.0) * 100
    negative = scores.get("negative", 0.0) * 100

    if positive >= negative and positive >= neutral:
        sentiment = "Positive"
        sentiment_strength = positive
    elif negative >= positive and negative >= neutral:
        sentiment = "Negative"
        sentiment_strength = negative
    else:
        sentiment = "Neutral"
        sentiment_strength = neutral

    age_minutes = max(0, (datetime.now(timezone.utc) - published_at).total_seconds() / 60)
    recency_score = max(0, 100 - min(age_minutes, 300) / 300 * 100)

    source_reliability = 90

    ranking = round(
        0.70 * sentiment_strength +
        0.20 * recency_score +
        0.10 * source_reliability
    )

    impact = round(
        0.60 * sentiment_strength +
        0.25 * recency_score +
        0.15 * source_reliability
    )

    ranking = max(0, min(100, ranking))
    impact = max(0, min(100, impact))

    return sentiment, impact, ranking


def fetch_alpaca_news():
    if not ALPACA_API_KEY or not ALPACA_API_SECRET:
        raise RuntimeError("Missing APCA_API_KEY_ID or APCA_API_SECRET_KEY")

    headers = {
        "APCA-API-KEY-ID": ALPACA_API_KEY,
        "APCA-API-SECRET-KEY": ALPACA_API_SECRET,
        "Accept": "application/json",
    }

    params = {
        "limit": ALPACA_NEWS_LIMIT,
        "sort": "desc",
    }

    response = requests.get(ALPACA_NEWS_URL, headers=headers, params=params, timeout=30)
    response.raise_for_status()

    payload = response.json()
    if isinstance(payload, dict):
        return payload.get("news", []) or payload.get("articles", []) or []
    if isinstance(payload, list):
        return payload
    return []


def upsert_posts(posts):
    inserted = 0
    skipped = 0

    for post in posts:
        source_url = post.get("url") or post.get("article_url") or post.get("id")
        if not source_url:
            skipped += 1
            continue

        headline = (post.get("headline") or post.get("title") or "").strip()
        summary = (post.get("summary") or post.get("content") or headline or "").strip()
        published_at = parse_dt(post.get("created_at") or post.get("updated_at") or post.get("timestamp"))
        sentiment, impact, ranking = score_post(summary or headline, published_at)

        symbols = post.get("symbols") or []
        if isinstance(symbols, list):
            asset_name = ", ".join(symbols[:5]) if symbols else "Market"
        else:
            asset_name = str(symbols)

        title = headline[:480] if headline else "Alpaca News Item"

        was_inserted = upsert_news_item(
            {
                "Title": title,
                "Summary": summary[:1900],
                "SourceName": SOURCE_NAME,
                "SourceUrl": source_url,
                "Sentiment": sentiment,
                "ImpactScore": impact,
                "RankingScore": ranking,
                "PublishedAt": published_at,
                "AnalyzedAt": datetime.now(timezone.utc),
                "AssetName": asset_name,
                "Category": CATEGORY_NAME,
                "SourceType": "News",
                "IngestionStatus": "Synced",
                "ExternalId": str(post.get("id") or source_url),
            },
            {"$or": [{"SourceUrl": source_url}, {"ExternalId": str(post.get("id") or source_url)}]},
        )
        if was_inserted:
            inserted += 1
        else:
            skipped += 1

    return inserted, skipped


if __name__ == "__main__":
    posts = fetch_alpaca_news()
    inserted, skipped = upsert_posts(posts)
    print(json.dumps({
        "source": SOURCE_NAME,
        "fetched": len(posts),
        "inserted": inserted,
        "skipped": skipped,
        "timestamp": datetime.now(timezone.utc).isoformat(),
    }))
