#!/usr/bin/env python3
import json
import math
import time
import os
import re
from datetime import datetime, timezone
from functools import lru_cache
from requests.adapters import HTTPAdapter
from urllib3.util.retry import Retry

import requests
try:
    from transformers import pipeline
except Exception:
    pipeline = None
from mongo_store import upsert_news_item

from dotenv import load_dotenv
load_dotenv()

REDDIT_BASE = "https://api.reddit.com"
REDDIT_USER_AGENT = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/136.0 Safari/537.36"
REDDIT_SUBREDDITS = [
    x.strip()
    for x in os.getenv("REDDIT_SUBREDDITS", "wallstreetbets,stocks,investing").split(",")
    if x.strip()
]
REDDIT_LISTINGS = [
    x.strip().lower()
    for x in os.getenv("REDDIT_LISTINGS", "new,hot").split(",")
    if x.strip()
]
REDDIT_POST_LIMIT = int(os.getenv("REDDIT_POST_LIMIT", "15"))

SUBREDDIT_SOURCE = {
    "wallstreetbets": "Reddit - WallStreetBets",
    "stocks": "Reddit - Stocks",
    "investing": "Reddit - Investing",
}

SUBREDDIT_RELIABILITY = {
    "wallstreetbets": 60,
    "stocks": 70,
    "investing": 75,
}

FALSE_POSITIVES = {
    "USA", "WSB", "IMO", "TLDR", "GDP", "CPI", "PPI", "FOMC",
    "ETF", "IPO", "ATH", "YOLO", "USD", "CEO", "OTM", "ITM",
    "BUY", "SELL", "HOLD", "ALL", "THE", "AND"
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

def utcnow():
    return datetime.now(timezone.utc)

def clamp(value, low=0, high=100):
    return max(low, min(high, value))

def clean_text(value):
    if not value:
        return ""
    value = value.replace("&amp;", "&").replace("&lt;", "<").replace("&gt;", ">")
    value = re.sub(r"\s+", " ", value).strip()
    return value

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

    for match in re.findall(r"\b[A-Z]{3,5}\b", text_upper):
        add(match)

    for alias, ticker in ALIAS_MAP.items():
        if alias in text_upper:
            add(ticker)

    return found[:5]
def score_post(text, published_at, subreddit, upvotes, num_comments):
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

    age_minutes = max(0, (utcnow() - published_at).total_seconds() / 60)
    recency_score = max(0, 100 - min(age_minutes, 720) / 720 * 100)

    engagement_score = min(
        100,
        (math.log10(max(upvotes, 0) + 1) * 35) +
        (math.log10(max(num_comments, 0) + 1) * 25)
    )

    source_reliability = SUBREDDIT_RELIABILITY.get(subreddit.lower(), 65)

    ranking = round(clamp(
        (0.50 * sentiment_strength) +
        (0.15 * recency_score) +
        (0.20 * engagement_score) +
        (0.15 * source_reliability)
    ))

    impact = round(clamp(
        (0.35 * sentiment_strength) +
        (0.15 * recency_score) +
        (0.35 * engagement_score) +
        (0.15 * source_reliability)
    ))

    return sentiment, impact, ranking

def fetch_posts():
    headers = {
        "User-Agent": REDDIT_USER_AGENT,
        "Accept": "application/json",
        "Connection": "keep-alive",
        "Referer": "https://www.reddit.com/",
    }
    session = requests.Session()

    retry = Retry(
        total=5,
        backoff_factor=2,
        status_forcelist=[429, 500, 502, 503, 504],
    )

    adapter = HTTPAdapter(max_retries=retry)

    session.mount("https://", adapter)
    session.mount("http://", adapter)

    posts = []

    for subreddit in REDDIT_SUBREDDITS:
        for listing in REDDIT_LISTINGS:
            url = f"{REDDIT_BASE}/r/{subreddit}/{listing}.json"
            time.sleep(2)
            response = session.get(
                url,
                headers=headers,
                params={"limit": REDDIT_POST_LIMIT, "raw_json": 1},
                timeout=30,
            )
            response.raise_for_status()

            children = response.json().get("data", {}).get("children", [])
            for child in children:
                data = child.get("data", {}) or {}

                if not data:
                    continue
                if data.get("stickied") or data.get("pinned"):
                    continue

                post_id = data.get("id")
                permalink = data.get("permalink")
                title = clean_text(data.get("title", ""))
                body = clean_text(data.get("selftext", ""))
                combined = clean_text(f"{title} {body}")

                if not post_id or not permalink or not title:
                    continue

                posts.append({
                    "id": post_id,
                    "subreddit": subreddit,
                    "listing": listing,
                    "title": title,
                    "body": body,
                    "text": combined or title,
                    "author": data.get("author"),
                    "score": int(data.get("score") or 0),
                    "num_comments": int(data.get("num_comments") or 0),
                    "published_at": datetime.fromtimestamp(
                        float(data.get("created_utc") or 0),
                        tz=timezone.utc
                    ),
                    "permalink": permalink,
                })

    return posts
def upsert_posts(posts):
    inserted = 0
    skipped = 0
    now = utcnow()

    for post in posts:
        source_url = f"https://www.reddit.com{post['permalink']}"

        tickers = extract_tickers(post["text"])
        asset_name = ", ".join(tickers[:3]) if tickers else None

        sentiment, impact, ranking = score_post(
            post["text"],
            post["published_at"],
            post["subreddit"],
            post["score"],
            post["num_comments"],
        )

        source_name = SUBREDDIT_SOURCE.get(
            post["subreddit"].lower(),
            f"Reddit - {post['subreddit']}"
        )

        summary = post["body"] if post["body"] else post["title"]

        was_inserted = upsert_news_item(
            {
                "Title": post["title"][:480],
                "Summary": summary[:1900],
                "SourceName": source_name,
                "SourceUrl": source_url,
                "Sentiment": sentiment,
                "ImpactScore": impact,
                "RankingScore": ranking,
                "PublishedAt": post["published_at"],
                "AnalyzedAt": now,
                "AssetName": asset_name,
                "Category": f"r/{post['subreddit']}",
                "SourceType": "Social",
                "IngestionStatus": "Synced",
                "ExternalId": post["id"],
            },
            {"$or": [{"ExternalId": post["id"]}, {"SourceUrl": source_url}]},
        )
        if was_inserted:
            inserted += 1
        else:
            skipped += 1

    return inserted, skipped

if __name__ == "__main__":
    posts = fetch_posts()
    inserted, skipped = upsert_posts(posts)
    print(json.dumps({
        "source": "reddit",
        "subreddits": REDDIT_SUBREDDITS,
        "listings": REDDIT_LISTINGS,
        "fetched": len(posts),
        "inserted": inserted,
        "skipped": skipped,
        "timestamp": utcnow().isoformat(),
    }))
