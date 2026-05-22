import fs from "fs";
import path from "path";
import dotenv from "dotenv";
import { Rettiwt } from "rettiwt-api";

const currentDir = process.cwd();
const apiRoot = path.resolve(currentDir, "..");
dotenv.config({ path: path.join(apiRoot, ".env") });

const API_KEY = process.env.RETTIWT_API_KEY || "";
const TRACKED_USERS = (process.env.TWITTER_TRACKED_USERS || "")
  .split(",")
  .map((x) => x.trim())
  .filter(Boolean);

const KEYWORDS = (process.env.TWITTER_KEYWORDS || "")
  .split(",")
  .map((x) => x.trim())
  .filter(Boolean);

const CASHTAGS = (process.env.TWITTER_CASHTAGS || "")
  .split(",")
  .map((x) => x.trim())
  .filter(Boolean);

const SEARCH_COUNT = Number(process.env.TWITTER_SEARCH_COUNT || 8);
const USER_TWEET_COUNT = Number(process.env.TWITTER_USER_TWEET_COUNT || 5);
const OUTPUT_JSONL = path.join(apiRoot, process.env.TWITTER_OUTPUT_JSONL || "twitter_posts.jsonl");

if (!API_KEY) {
  console.error("Missing RETTIWT_API_KEY in .env");
  process.exit(1);
}

const rettiwt = new Rettiwt({
  apiKey: API_KEY,
  logging: false,
  maxRetries: 1,
  delay: 2500,
});

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function asArray(result) {
  if (!result) return [];
  if (Array.isArray(result)) return result;
  if (Array.isArray(result.list)) return result.list;
  if (Array.isArray(result.items)) return result.items;
  if (Array.isArray(result.data)) return result.data;
  return [];
}

function toJson(obj) {
  if (!obj) return null;
  if (typeof obj.toJSON === "function") return obj.toJSON();
  return obj;
}

function normalizeTweet(tweet, meta = {}) {
  const t = toJson(tweet) || {};

  const id = t.id || t.restId || t.rest_id || "";
  const userName =
    t.tweetBy?.userName ||
    t.tweetBy?.username ||
    t.userName ||
    t.username ||
    t.screen_name ||
    "";

  const text =
    t.fullText ||
    t.text ||
    t.tweet ||
    t.noteText ||
    t.legacy?.full_text ||
    "";

  const createdAt =
    t.createdAt ||
    t.created_at ||
    t.legacy?.created_at ||
    new Date().toISOString();

  const likeCount =
    t.likeCount ||
    t.favoriteCount ||
    t.legacy?.favorite_count ||
    0;

  const retweetCount =
    t.retweetCount ||
    t.legacy?.retweet_count ||
    0;

  const replyCount =
    t.replyCount ||
    t.legacy?.reply_count ||
    0;

  const quoteCount =
    t.quoteCount ||
    t.legacy?.quote_count ||
    0;

  const viewCount =
    t.viewCount ||
    t.views ||
    0;

  const url = id && userName ? `https://x.com/${userName}/status/${id}` : "";

  return {
    id: String(id),
    userName: String(userName || ""),
    text: String(text || "").replace(/\s+/g, " ").trim(),
    createdAt,
    likeCount: Number(likeCount || 0),
    retweetCount: Number(retweetCount || 0),
    replyCount: Number(replyCount || 0),
    quoteCount: Number(quoteCount || 0),
    viewCount: Number(viewCount || 0),
    url,
    fetchedAt: new Date().toISOString(),
    queryKind: meta.queryKind || "",
    queryValue: meta.queryValue || "",
    raw: t
  };
}

async function fetchUserTweets(userName) {
  try {
    const result = await rettiwt.tweet.search(
      { includeWords: [`from:${userName}`] },
      USER_TWEET_COUNT
    );
    return asArray(result).map((x) =>
      normalizeTweet(x, { queryKind: "user", queryValue: userName })
    );
  } catch (error) {
    console.error(`from-user query failed for ${userName}:`, error?.message || error);
    return [];
  }
}

async function fetchSearchTweets(term, kind) {
  try {
    const result = await rettiwt.tweet.search(
      { includeWords: [term] },
      SEARCH_COUNT
    );
    return asArray(result).map((x) =>
      normalizeTweet(x, { queryKind: kind, queryValue: term })
    );
  } catch (error) {
    console.error(`search failed for ${term}:`, error?.message || error);
    return [];
  }
}

async function main() {
  const all = [];
  const seen = new Set();

  for (const user of TRACKED_USERS) {
    const tweets = await fetchUserTweets(user);
    for (const tweet of tweets) {
      if (!tweet.id || seen.has(tweet.id)) continue;
      seen.add(tweet.id);
      all.push(tweet);
    }
    await sleep(2500);
  }

  for (const keyword of KEYWORDS) {
    const tweets = await fetchSearchTweets(keyword, "keyword");
    for (const tweet of tweets) {
      if (!tweet.id || seen.has(tweet.id)) continue;
      seen.add(tweet.id);
      all.push(tweet);
    }
    await sleep(2500);
  }

  for (const cashtag of CASHTAGS) {
    const tweets = await fetchSearchTweets(cashtag, "cashtag");
    for (const tweet of tweets) {
      if (!tweet.id || seen.has(tweet.id)) continue;
      seen.add(tweet.id);
      all.push(tweet);
    }
    await sleep(2500);
  }

  all.sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));
  const lines = all.map((x) => JSON.stringify(x)).join("\n");
  fs.writeFileSync(OUTPUT_JSONL, lines ? `${lines}\n` : "", "utf8");

  console.log(JSON.stringify({
    output: OUTPUT_JSONL,
    totalFetched: all.length,
    timestamp: new Date().toISOString()
  }));
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
