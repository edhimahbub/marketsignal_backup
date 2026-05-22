#!/usr/bin/env python3
import json
import os
import re
from datetime import datetime, date, timedelta, timezone
from decimal import Decimal, InvalidOperation

import requests
from mongo_store import upsert_earnings_event as mongo_upsert_earnings_event
from mongo_store import upsert_news_item as mongo_upsert_news_item

FMP_URL = "https://financialmodelingprep.com/api/v3/earning_calendar"
FINNHUB_URL = "https://finnhub.io/api/v1/calendar/earnings"


def load_env(path=".env"):
    if not os.path.exists(path):
        return

    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            line = line.strip()

            if not line or line.startswith("#") or "=" not in line:
                continue

            key, value = line.split("=", 1)
            os.environ.setdefault(
                key.strip(),
                value.strip().strip('"').strip("'")
            )


load_env()

FMP_API_TOKEN = (os.getenv("FMP_API_TOKEN") or os.getenv("FMP_API_KEY", "")).strip()
FINNHUB_API_KEY = os.getenv("FINNHUB_API_KEY", "").strip()

DAYS_BACK = int(os.getenv("EARNINGS_DAYS_BACK", "2"))
DAYS_FORWARD = int(os.getenv("EARNINGS_DAYS_FORWARD", "14"))


def as_decimal(value):
    if value is None or value == "":
        return None

    try:
        return Decimal(str(value))
    except (InvalidOperation, ValueError):
        return None


def as_date(value):
    if not value:
        return None

    if isinstance(value, date):
        return value

    try:
        return datetime.strptime(str(value)[:10], "%Y-%m-%d").date()
    except ValueError:
        return None


def clean_symbol(symbol):
    return re.sub(r"[^A-Z0-9.\-]", "", (symbol or "").strip().upper())


def normalize_time(value):
    text = (value or "").strip().lower()

    if text in ("bmo", "before", "before market open", "pre-market"):
        return "BMO"

    if text in ("amc", "after", "after market close", "post-market"):
        return "AMC"

    return "Unknown"


def pct_surprise(actual, estimate):
    if actual is None or estimate is None or estimate == 0:
        return None

    try:
        return float(((actual - estimate) / abs(estimate)) * Decimal("100"))
    except Exception:
        return None


def classify_event(e):
    eps_s = pct_surprise(e.get("eps_actual"), e.get("eps_estimate"))
    rev_s = pct_surprise(e.get("revenue_actual"), e.get("revenue_estimate"))

    if e.get("eps_actual") is None and e.get("revenue_actual") is None:
        return "Neutral", "Upcoming", eps_s, rev_s

    positives = 0
    negatives = 0

    for s in (eps_s, rev_s):
        if s is None:
            continue

        if s >= 1:
            positives += 1
        elif s <= -1:
            negatives += 1

    if positives > negatives:
        return "Positive", "Bullish", eps_s, rev_s

    if negatives > positives:
        return "Negative", "Bearish", eps_s, rev_s

    return "Neutral", "Mixed", eps_s, rev_s
def score_event(e):
    report_date = e["report_date"]
    today = datetime.now(timezone.utc).date()
    days_diff = (report_date - today).days

    source_score = 90 if e.get("source_name") == "FMP + Finnhub" else 84
    proximity = max(0, 100 - min(abs(days_diff), 14) * 7)
    sentiment, bias, eps_s, rev_s = classify_event(e)

    actual_available = (
        e.get("eps_actual") is not None
        or e.get("revenue_actual") is not None
    )

    if actual_available:
        surprise_strength = max(abs(eps_s or 0), abs(rev_s or 0))
        surprise_score = min(100, surprise_strength * 8)

        ranking = round(
            0.45 * surprise_score
            + 0.25 * proximity
            + 0.20 * 75
            + 0.10 * source_score,
            2
        )

        impact = round(
            0.60 * surprise_score
            + 0.25 * source_score
            + 0.15 * proximity,
            2
        )
    else:
        ranking = round(
            0.50 * proximity
            + 0.30 * 60
            + 0.20 * source_score,
            2
        )

        impact = round(
            0.45 * proximity
            + 0.35 * source_score
            + 0.20 * 50,
            2
        )

    return min(100, ranking), min(100, impact), sentiment, bias, eps_s, rev_s


def money_text(value):
    if value is None:
        return "N/A"

    try:
        return f"{float(value):,.2f}"
    except Exception:
        return str(value)


def build_news_text(e):
    ranking, impact, sentiment, bias, eps_s, rev_s = score_event(e)

    symbol = e["symbol"]
    company = e.get("company_name") or symbol
    report_date = e["report_date"].isoformat()
    time_of_day = e.get("time_of_day") or "Unknown"

    actual_available = (
        e.get("eps_actual") is not None
        or e.get("revenue_actual") is not None
    )

    if actual_available:
        title = (
            f"{symbol} earnings reported: "
            f"EPS {money_text(e.get('eps_actual'))} vs "
            f"{money_text(e.get('eps_estimate'))} estimate"
        )

        summary = f"{company} reported earnings for {report_date}. "

        if eps_s is not None:
            summary += f"EPS surprise: {eps_s:.2f}%. "

        if rev_s is not None:
            summary += f"Revenue surprise: {rev_s:.2f}%. "

        summary += f"Bias: {bias}. Source: {e.get('source_name')}."

        category = "Earnings Report"
        status = "Reported"
    else:
        title = f"{symbol} earnings scheduled for {report_date}"

        summary = (
            f"{company} has an upcoming earnings event on {report_date} "
            f"({time_of_day}). Source: {e.get('source_name')}."
        )

        category = "Earnings Calendar"
        status = "Upcoming"

    return {
        "title": title,
        "summary": summary,
        "sentiment": sentiment,
        "bias": bias,
        "ranking_score": ranking,
        "impact_score": impact,
        "category": category,
        "status": status,
    }
def fetch_fmp(from_date, to_date):
    if not FMP_API_TOKEN:
        print("FMP_API_TOKEN missing; skipping FMP")
        return []

    params = {
        "from": from_date.isoformat(),
        "to": to_date.isoformat(),
        "apikey": FMP_API_TOKEN,
    }

    response = requests.get(FMP_URL, params=params, timeout=30)
    response.raise_for_status()

    payload = response.json()
    if not isinstance(payload, list):
        return []

    events = []

    for row in payload:
        symbol = clean_symbol(row.get("symbol"))
        report_date = as_date(row.get("date"))

        if not symbol or not report_date:
            continue

        events.append({
            "symbol": symbol,
            "company_name": row.get("companyName") or row.get("name"),
            "report_date": report_date,
            "fiscal_year": row.get("fiscalYear"),
            "fiscal_period": row.get("fiscalDateEnding") or row.get("period"),
            "time_of_day": normalize_time(row.get("time")),
            "eps_estimate": as_decimal(row.get("epsEstimated")),
            "eps_actual": as_decimal(row.get("eps")),
            "revenue_estimate": as_decimal(row.get("revenueEstimated")),
            "revenue_actual": as_decimal(row.get("revenue")),
            "source_name": "FMP",
            "source_url": "https://financialmodelingprep.com/",
            "raw_json": row,
        })

    return events
def fetch_finnhub(from_date, to_date):
    if not FINNHUB_API_KEY:
        print("FINNHUB_API_KEY missing; skipping Finnhub")
        return []

    params = {
        "from": from_date.isoformat(),
        "to": to_date.isoformat(),
        "token": FINNHUB_API_KEY,
    }

    response = requests.get(FINNHUB_URL, params=params, timeout=30)
    response.raise_for_status()

    payload = response.json()
    rows = payload.get("earningsCalendar", [])

    events = []

    for row in rows:
        symbol = clean_symbol(row.get("symbol"))
        report_date = as_date(row.get("date"))

        if not symbol or not report_date:
            continue

        events.append({
            "symbol": symbol,
            "company_name": row.get("company"),
            "report_date": report_date,
            "fiscal_year": row.get("year"),
            "fiscal_period": row.get("quarter"),
            "time_of_day": normalize_time(row.get("hour")),
            "eps_estimate": as_decimal(row.get("epsEstimate")),
            "eps_actual": as_decimal(row.get("epsActual")),
            "revenue_estimate": as_decimal(row.get("revenueEstimate")),
            "revenue_actual": as_decimal(row.get("revenueActual")),
            "source_name": "Finnhub",
            "source_url": "https://finnhub.io/",
            "raw_json": row,
        })

    return events


def merge_events(fmp_events, finnhub_events):
    merged = {}

    for event in fmp_events + finnhub_events:
        key = (event["symbol"], event["report_date"].isoformat())

        if key not in merged:
            merged[key] = event
            continue

        current = merged[key]
        sources = set(current["source_name"].split(" + "))
        sources.update(event["source_name"].split(" + "))

        # FMP primary; Finnhub missing field fill korbe.
        for field in (
            "company_name",
            "fiscal_year",
            "fiscal_period",
            "time_of_day",
            "eps_estimate",
            "eps_actual",
            "revenue_estimate",
            "revenue_actual",
            "source_url",
        ):
            if current.get(field) in (None, "", "Unknown") and event.get(field) not in (None, ""):
                current[field] = event[field]

        current["source_name"] = " + ".join(
            source for source in ("FMP", "Finnhub") if source in sources
        )

        current["raw_json"] = {
            "current": current.get("raw_json"),
            "incoming": event.get("raw_json"),
        }

    return list(merged.values())
def upsert_earnings_event(e):
    ranking, impact, sentiment, bias, eps_s, rev_s = score_event(e)
    return mongo_upsert_earnings_event({
        "Symbol": e["symbol"],
        "CompanyName": e.get("company_name"),
        "ReportDate": e["report_date"],
        "FiscalYear": int(e.get("fiscal_year")) if str(e.get("fiscal_year") or "").isdigit() else None,
        "FiscalPeriod": str(e.get("fiscal_period")) if e.get("fiscal_period") is not None else None,
        "TimeOfDay": e.get("time_of_day") or "Unknown",
        "EpsEstimate": e.get("eps_estimate"),
        "EpsActual": e.get("eps_actual"),
        "RevenueEstimate": e.get("revenue_estimate"),
        "RevenueActual": e.get("revenue_actual"),
        "SurprisePercent": eps_s if eps_s is not None else rev_s,
        "Status": "Reported" if e.get("eps_actual") is not None or e.get("revenue_actual") is not None else "Upcoming",
        "SourceName": e.get("source_name") or "Earnings",
        "ExternalId": f"earnings:{e['symbol']}:{e['report_date'].isoformat()}",
        "Sentiment": sentiment,
        "TradeBias": bias,
        "ImpactScore": impact,
        "RankingScore": ranking,
        "SourceUrl": e.get("source_url"),
        "RawJson": e.get("raw_json"),
    })


def upsert_news_item(e):
    news = build_news_text(e)
    now = datetime.now(timezone.utc)
    published_at = datetime.combine(e["report_date"], datetime.min.time())
    external_id = f"earnings:{e['symbol']}:{e['report_date'].isoformat()}"

    return mongo_upsert_news_item(
        {
            "Title": news["title"],
            "Summary": news["summary"],
            "SourceName": e.get("source_name") or "Earnings",
            "SourceUrl": e.get("source_url"),
            "Sentiment": news["sentiment"],
            "ImpactScore": news["impact_score"],
            "RankingScore": news["ranking_score"],
            "AssetName": e["symbol"],
            "Category": news["category"],
            "SourceType": "Earnings",
            "IngestionStatus": news["status"],
            "ExternalId": external_id,
            "PublishedAt": published_at,
            "AnalyzedAt": now,
        },
        {"ExternalId": external_id},
    )


def main():
    today = datetime.now(timezone.utc).date()
    from_date = today - timedelta(days=DAYS_BACK)
    to_date = today + timedelta(days=DAYS_FORWARD)

    print(f"Fetching earnings from {from_date} to {to_date}")

    # FMP is disabled because the current API/token is not working.
    # Client requirement is fulfilled from Finnhub earnings calendar/report data.
    fmp_events = []

    try:
        finnhub_events = fetch_finnhub(from_date, to_date)
    except Exception as ex:
        print(f"Finnhub fetch failed: {ex}")
        finnhub_events = []

    events = merge_events(fmp_events, finnhub_events)

    print(f"FMP events: {len(fmp_events)}")
    print(f"Finnhub events: {len(finnhub_events)}")
    print(f"Merged events: {len(events)}")

    for event in events:
        upsert_earnings_event(event)
        upsert_news_item(event)

    print(f"Inserted/updated {len(events)} earnings events")


if __name__ == "__main__":
    main()
