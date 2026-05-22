#!/usr/bin/env python3
import json
import math
import os
import re
from datetime import datetime, timezone, timedelta
from functools import lru_cache
from pathlib import Path

try:
    from transformers import pipeline
except Exception:
    pipeline = None
from mongo_store import upsert_news_item

JSONL_PATH = Path(os.getenv("TWITTER_OUTPUT_JSONL", "twitter_posts.jsonl"))
LOOKBACK_HOURS = int(os.getenv("TWITTER_LOOKBACK_HOURS", "24"))

SOURCE_NAME = "Twitter / X"
SOURCE_TYPE = "Social"

FALSE_POSITIVES = {
    "USA", "CEO", "GDP", "CPI", "PPI", "FOMC", "ETF", "IPO",
    "ATH", "USD", "BUY", "SELL", "HOLD", "ALL", "THE", "AND", "FED"
}

ALIAS_MAP = {
    "TESLA": "TSLA",
    "NVIDIA": "NVDA",
    "APPLE": "AAPL",
    "MICROSOFT": "MSFT",
    "AMAZON": "AMZN",
    "PALANTIR": "PLTR",
    "META": "META",
    "GOOGLE": "GOOGL",
    "ALPHABET": "GOOGL",
    "NETFLIX": "NFLX",
    "ADVANCED MICRO DEVICES": "AMD",
}

TRUSTED_ACCOUNTS = {"Reuters", "Bloomberg", "CNBC", "DeItaone", "unusual_whales"}


def utcnow():
    return datetime.now(timezone.utc)


def clamp(value, low=0, high=100):
    return max(low, min(high, value))


def clean_text(value):
    if not value:
        return ""
    return re.sub(r"\s+", " ", value).strip()


def parse_dt(value: str):
    if not value:
        return utcnow()
    try:
        dt = datetime.fromisoformat(value.replace("Z", "+00:00"))
        return dt if dt.tzinfo else dt.replace(tzinfo=timezone.utc)
    except Exception:
        return utcnow()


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


def extract_tickers(text):
    text_upper = (text or "").upper()
    found = []
    seen = set()

    def add(symbol):
        symbol = symbol.strip().upper()
        if not symbol or symbol in FALSE_POSITIVES:
            return
        if symbol not in seen:
            seen.add(symbol)
            found.append(symbol)

    for match in re.findall(r"\$([A-Z]{1,5})\b", text_upper):
        add(match)

    for alias, ticker in ALIAS_MAP.items():
        if alias in text_upper:
            add(ticker)

    return found[:5]


def score_post(text, published_at, like_count, retweet_count, reply_count, account_name):
    text = (text or "").strip()
    if not text:
        return "Neutral", 50, 50

    classifier = get_finbert()
    if classifier is None:
        return "Neutral", 50, 50

    result = classifier(text[:512])

    if isinstance(result, list) and result and isinstance(result[0], list):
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

    age_minutes = max(0, (utcnow() - published_at).total_seconds() / 60)
    recency_score = max(0, 100 - min(age_minutes, 360) / 360 * 100)

    engagement_score = min(
        100,
        (math.log10(max(like_count, 0) + 1) * 30) +
        (math.log10(max(retweet_count, 0) + 1) * 35) +
        (math.log10(max(reply_count, 0) + 1) * 20)
    )

    source_reliability = 85 if account_name in TRUSTED_ACCOUNTS else 70

    ranking = round(clamp(
        (0.50 * sentiment_strength) +
        (0.20 * recency_score) +
        (0.20 * engagement_score) +
        (0.10 * source_reliability)
    ))

    impact = round(clamp(
        (0.40 * sentiment_strength) +
        (0.20 * recency_score) +
        (0.30 * engagement_score) +
        (0.10 * source_reliability)
    ))

    return sentiment, impact, ranking


def load_posts():
    if not JSONL_PATH.exists():
        raise FileNotFoundError(f"{JSONL_PATH} not found")

    cutoff = utcnow() - timedelta(hours=LOOKBACK_HOURS)
    posts = []
    seen = set()

    for raw in JSONL_PATH.read_text(encoding="utf-8", errors="ignore").splitlines():
        line = raw.strip()
        if not line:
            continue

        try:
            item = json.loads(line)
        except Exception:
            continue

        post_id = str(item.get("id") or "")
        if not post_id or post_id in seen:
            continue

        created_at = parse_dt(item.get("createdAt"))
        if created_at < cutoff:
            continue

        seen.add(post_id)
        posts.append(item)

    posts.sort(key=lambda x: x.get("createdAt", ""), reverse=True)
    return posts



def upsert_posts(posts):
    inserted = 0
    skipped = 0
    now = utcnow()

    for post in posts:
        external_id = str(post.get("id") or "")
        url = str(post.get("url") or "").strip()
        text = clean_text(post.get("text") or "")
        account = str(post.get("userName") or "").strip()

        if not external_id or not url or not text:
            skipped += 1
            continue

        published_at = parse_dt(post.get("createdAt"))
        like_count = int(post.get("likeCount") or 0)
        retweet_count = int(post.get("retweetCount") or 0)
        reply_count = int(post.get("replyCount") or 0)

        tickers = extract_tickers(text)
        asset_name = ", ".join(tickers[:3]) if tickers else None
        category = f"X {str(post.get('queryKind') or 'Feed').title()}"

        sentiment, impact, ranking = score_post(
            text,
            published_at,
            like_count,
            retweet_count,
            reply_count,
            account
        )

        was_inserted = upsert_news_item(
            {
                "Title": text[:480],
                "Summary": text[:1900],
                "SourceName": SOURCE_NAME,
                "SourceUrl": url,
                "Sentiment": sentiment,
                "ImpactScore": impact,
                "RankingScore": ranking,
                "PublishedAt": published_at,
                "AnalyzedAt": now,
                "AssetName": asset_name,
                "Category": category,
                "SourceType": SOURCE_TYPE,
                "IngestionStatus": "Synced",
                "ExternalId": external_id,
            },
            {"$or": [{"ExternalId": external_id}, {"SourceUrl": url}]},
        )
        if was_inserted:
            inserted += 1
        else:
            skipped += 1

    return inserted, skipped

if __name__ == "__main__":
    posts = load_posts()
    inserted, skipped = upsert_posts(posts)
    print(json.dumps({
        "source": SOURCE_NAME,
        "fetched": len(posts),
        "inserted": inserted,
        "skipped": skipped,
        "timestamp": utcnow().isoformat(),
    }))
