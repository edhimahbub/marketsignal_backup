#!/usr/bin/env python3
import json
import os
import re
import sys
import subprocess
from datetime import datetime, timezone
from pathlib import Path

from mongo_store import upsert_news_item

HANDLE = os.getenv('TRUTHSOCIAL_HANDLE', 'realDonaldTrump')
TRUTHBRUSH_COMMAND = os.getenv('TRUTHBRUSH_COMMAND', 'truthbrush')
WORKDIR = os.getenv('TRUTHBRUSH_WORKDIR') or os.getcwd()
SOURCE_NAME = 'Truth Social'
TRUTHSOCIAL_POST_LIMIT = int(os.getenv('TRUTHSOCIAL_POST_LIMIT', '5'))
CACHE_PATH = Path(os.getenv('TRUTHBRUSH_JSONL_PATH', 'trump_posts.jsonl'))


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


def get_trade_scores(text: str):
    text_lower = (text or '').lower()
    sentiment = 'Neutral'
    impact = 62
    ranking = 68
    if any(k in text_lower for k in ['great', 'win', 'success', 'boom', 'strong', 'deal']):
        sentiment = 'Positive'
        impact = 78
        ranking = 82
    elif any(k in text_lower for k in ['bad', 'weak', 'crisis', 'fail', 'problem', 'danger']):
        sentiment = 'Negative'
        impact = 76
        ranking = 80
    return sentiment, impact, ranking


def parse_truthbrush_output(output: str):
    output = (output or '').strip()
    if not output:
        return []

    try:
        parsed = json.loads(output)
        if isinstance(parsed, list):
            return parsed
        if isinstance(parsed, dict):
            return [parsed]
    except json.JSONDecodeError:
        pass

    posts = []
    for raw in output.splitlines():
        line = raw.replace('\x00', '').strip()
        if not line.startswith('{'):
            continue
        try:
            posts.append(json.loads(line))
        except json.JSONDecodeError:
            continue

    return posts


def write_cache(posts):
    if not posts:
        return

    cache_path = CACHE_PATH
    if not cache_path.is_absolute():
        cache_path = Path(WORKDIR) / cache_path

    with cache_path.open('w', encoding='utf-8') as handle:
        for post in posts:
            handle.write(json.dumps(post, ensure_ascii=False) + '\n')


def run_truthbrush():
    cmd = TRUTHBRUSH_COMMAND.split() + ['statuses', HANDLE]
    result = subprocess.run(cmd, cwd=WORKDIR, capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode != 0:
        raise RuntimeError(result.stderr.strip() or f'truthbrush failed with code {result.returncode}')
    posts = parse_truthbrush_output(result.stdout)
    if not posts:
        raise RuntimeError('truthbrush returned no parseable posts')

    posts = posts[:TRUTHSOCIAL_POST_LIMIT]
    write_cache(posts)
    return posts


def run_cached_file_fallback():
    try:
        import truthbrush_ingest_from_file
    except Exception as exc:
        raise RuntimeError(f'cached TruthSocial fallback could not load: {exc}') from exc

    posts = truthbrush_ingest_from_file.load_posts()
    return posts[:TRUTHSOCIAL_POST_LIMIT]


def parse_dt(value: str):
    if not value:
        return datetime.now(timezone.utc)
    return datetime.fromisoformat(value.replace('Z', '+00:00'))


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
        summary = text or quote_text or '(media-only Truth post)'
        title = summary.replace('\n', ' ')[:480] or f'Trump Truth Post {post.get("id")}'
        sentiment, impact, ranking = get_trade_scores(summary)
        published_at = parse_dt(post.get('created_at'))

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
                "AssetName": "TRUTHSOCIAL",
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
    fetch_mode = 'truthbrush'
    fetch_error = None

    try:
        posts = run_truthbrush()
    except Exception as exc:
        fetch_mode = 'cached_file'
        fetch_error = str(exc)
        print(f'TruthSocial live fetch failed; using cached file fallback. Error: {fetch_error}', file=sys.stderr)
        posts = run_cached_file_fallback()

    inserted, skipped = upsert_posts(posts)
    print(json.dumps({
        'handle': HANDLE,
        'mode': fetch_mode,
        'fetchError': fetch_error,
        'fetched': len(posts),
        'inserted': inserted,
        'skipped': skipped,
        'timestamp': datetime.now(timezone.utc).isoformat(),
    }))
