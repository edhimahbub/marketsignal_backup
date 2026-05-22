#!/usr/bin/env python3
import json
import os
import re
from datetime import datetime, timezone, timedelta
from pathlib import Path
from functools import lru_cache

try:
    from transformers import pipeline
except Exception:
    pipeline = None
from mongo_store import upsert_news_item

JSONL_PATH = Path(os.getenv('TRUTHBRUSH_JSONL_PATH', 'trump_posts.jsonl'))
LOOKBACK_HOURS = int(os.getenv('TRUTHBRUSH_LOOKBACK_HOURS', '48'))
SOURCE_NAME = 'Truth Social'
TARGET_HANDLE = os.getenv('TRUTHSOCIAL_HANDLE', 'realDonaldTrump').lower()


def strip_html(value: str) -> str:
    if not value:
        return ''
    value = re.sub(r'<br\s*/?>', '\n', value, flags=re.I)
    value = re.sub(r'</p>', '\n', value, flags=re.I)
    value = re.sub(r'<[^>]+>', ' ', value)
    value = value.replace('&nbsp;', ' ').replace('&amp;', '&').replace('&lt;', '<').replace('&gt;', '>')
    value = re.sub(r'\n\s+', '\n', value)
    value = re.sub(r'\s+\n', '\n', value)
    value = re.sub(r'\n{3,}', '\n\n', value)
    return value.strip()


def parse_dt(value: str):
    return datetime.fromisoformat(value.replace('Z', '+00:00'))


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

    source_reliability = 85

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


def read_text_auto(path: Path) -> str:
    data = path.read_bytes()
    if data.startswith(b'\xff\xfe') or data.startswith(b'\xfe\xff'):
        return data.decode('utf-16', errors='ignore')
    if b'\x00' in data[:200]:
        try:
            return data.decode('utf-16', errors='ignore')
        except Exception:
            pass
    try:
        return data.decode('utf-8', errors='ignore')
    except Exception:
        return data.decode(errors='ignore')


def load_posts():
    if not JSONL_PATH.exists():
        raise FileNotFoundError(f'{JSONL_PATH} not found')

    now = datetime.now(timezone.utc)
    cutoff = now - timedelta(hours=LOOKBACK_HOURS)
    posts = []
    seen = set()

    content = read_text_auto(JSONL_PATH)

    for raw in content.splitlines():
        line = raw.replace('\x00', '').strip()
        if not line.startswith('{'):
            continue
        try:
            item = json.loads(line)
        except Exception:
            continue

        post_id = str(item.get('id') or '')
        if not post_id or post_id in seen:
            continue

        acct = str(item.get('account', {}).get('acct') or item.get('account', {}).get('username') or '').lower()
        reblog = item.get('reblog') or {}
        quote = item.get('quote') or {}
        reblog_acct = str(reblog.get('account', {}).get('acct') or reblog.get('account', {}).get('username') or '').lower()
        quote_acct = str(quote.get('account', {}).get('acct') or quote.get('account', {}).get('username') or '').lower()

        if acct != TARGET_HANDLE and reblog_acct != TARGET_HANDLE and quote_acct != TARGET_HANDLE:
            continue

        created_at = item.get('created_at') or reblog.get('created_at') or quote.get('created_at')
        if not created_at:
            continue

        created_dt = parse_dt(created_at)
        if created_dt < cutoff:
            continue

        if acct != TARGET_HANDLE and reblog_acct == TARGET_HANDLE:
            item = {**item, 'content': reblog.get('content') or item.get('content'), 'url': reblog.get('url') or item.get('url'), 'created_at': reblog.get('created_at') or item.get('created_at')}
        elif acct != TARGET_HANDLE and quote_acct == TARGET_HANDLE:
            item = {**item, 'content': quote.get('content') or item.get('content'), 'url': quote.get('url') or item.get('url'), 'created_at': quote.get('created_at') or item.get('created_at')}

        seen.add(post_id)
        posts.append(item)

    posts.sort(key=lambda x: x.get('created_at', ''), reverse=True)
    return posts


def upsert_posts(posts):
    inserted = 0
    skipped = 0

    for post in posts:
        url = post.get('url')
        if not url:
            skipped += 1
            continue

        text = strip_html(post.get('content', ''))
        quote_text = strip_html((post.get('quote') or {}).get('content', ''))
        reblog_text = strip_html((post.get('reblog') or {}).get('content', ''))
        summary = text or quote_text or reblog_text or '(media-only Truth post)'
        title = summary.replace('\n', ' ')[:480] or f'Trump Truth Post {post.get("id")}'
        published_at = parse_dt(post.get('created_at'))
        sentiment, impact, ranking = score_post(summary, published_at)
        asset_name = 'TRUTHSOCIAL'

        was_inserted = upsert_news_item(
            {
                "Title": title,
                "Summary": summary[:1900],
                "SourceName": SOURCE_NAME,
                "SourceUrl": url,
                "Sentiment": sentiment,
                "ImpactScore": impact,
                "RankingScore": ranking,
                "PublishedAt": published_at,
                "AnalyzedAt": datetime.now(timezone.utc),
                "AssetName": asset_name,
                "Category": "Social Feed",
                "SourceType": "Social",
                "IngestionStatus": "Synced",
                "ExternalId": str(post.get('id') or url),
            },
            {"$or": [{"SourceUrl": url}, {"ExternalId": str(post.get('id') or url)}]},
        )
        if was_inserted:
            inserted += 1
        else:
            skipped += 1

    return inserted, skipped


if __name__ == '__main__':
    posts = load_posts()
    inserted, skipped = upsert_posts(posts)
    print(json.dumps({
        'sourceFile': str(JSONL_PATH),
        'lookbackHours': LOOKBACK_HOURS,
        'eligiblePosts': len(posts),
        'inserted': inserted,
        'skipped': skipped,
        'timestamp': datetime.now(timezone.utc).isoformat(),
    }))
