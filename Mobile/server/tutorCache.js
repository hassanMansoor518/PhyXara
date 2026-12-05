const { createHash } = require('crypto');

const entries = new Map();
const MAX_ENTRIES = 100;
const TTL_MS = 10 * 60 * 1000;

function cacheKey(question, history, topicName, apiKey, models) {
  if (!Array.isArray(history) || history.length || typeof question !== 'string' || question.length > 160) {
    return null;
  }
  const normalized = question.trim().replace(/\s+/g, ' ').toLowerCase();
  if (!normalized) return null;
  return createHash('sha256').update(JSON.stringify([
    normalized, String(topicName || '').slice(0, 80),
    createHash('sha256').update(apiKey).digest('hex'), models,
  ])).digest('hex');
}

function get(key) {
  if (!key) return null;
  const entry = entries.get(key);
  if (!entry) return null;
  if (Date.now() - entry.savedAt >= TTL_MS) {
    entries.delete(key);
    return null;
  }
  entries.delete(key);
  entries.set(key, entry);
  return { ...entry.value };
}

function set(key, value) {
  if (!key) return;
  entries.delete(key);
  entries.set(key, { savedAt: Date.now(), value: { ...value } });
  if (entries.size > MAX_ENTRIES) entries.delete(entries.keys().next().value);
}

module.exports = { cacheKey, get, set, _testing: { entries } };
