const { buildTutorPayload, getTutorModelList, _testing } = require('./geminiService');
const tutorCache = require('./tutorCache');

const { cleanTutorReply } = _testing;

function tutorFailure(code, message, retryable = true) {
  const error = new Error(message);
  error.code = code;
  error.retryable = retryable;
  return error;
}

function waitForRetry(attempt, signal) {
  const delay = Math.min(2000, 250 * 2 ** attempt) + Math.floor(Math.random() * 250);
  return new Promise((resolve, reject) => {
    if (signal?.aborted) return reject(tutorFailure('CANCELLED', 'Response stopped.', false));
    const timer = setTimeout(() => { signal?.removeEventListener('abort', cancel); resolve(); }, delay);
    const cancel = () => { clearTimeout(timer); reject(tutorFailure('CANCELLED', 'Response stopped.', false)); };
    signal?.addEventListener('abort', cancel, { once: true });
  });
}

function parseProviderEvent(frame) {
  const data = frame.split('\n')
    .filter(line => line.startsWith('data:'))
    .map(line => line.slice(5).trimStart())
    .join('\n');
  if (!data || data === '[DONE]') return null;
  const event = JSON.parse(data);
  const candidate = event.candidates?.[0];
  return {
    text: (candidate?.content?.parts || [])
      .filter(part => !part.thought && typeof part.text === 'string')
      .map(part => part.text).join(''),
    finishReason: candidate?.finishReason || null,
  };
}

async function streamPhysicsTutor(question, history, apiKey, options = {}) {
  if (!apiKey) throw tutorFailure('CONFIGURATION', 'AI Tutor is not configured on the server.', false);
  const payload = buildTutorPayload(question, history, options);
  const models = getTutorModelList();
  const startedAt = Date.now();
  const key = tutorCache.cacheKey(question, history, options.topicName, apiKey, models);
  const cached = tutorCache.get(key);
  if (cached) {
    options.onDelta?.(cached.reply);
    return { ...cached, firstTokenMs: 0, totalMs: Date.now() - startedAt, attempts: 0, cacheHit: true };
  }
  const attemptLog = [];
  let lastFailure = tutorFailure('PROVIDER_UNAVAILABLE', 'AI Tutor is temporarily busy. Please try again.');

  for (const model of models) {
    for (let attempt = 0; attempt < 2; attempt++) {
      if (options.signal?.aborted) throw tutorFailure('CANCELLED', 'Response stopped.', false);
      if (Date.now() - startedAt >= 35000) break;

      const controller = new AbortController();
      const abort = () => controller.abort();
      options.signal?.addEventListener('abort', abort, { once: true });
      let timeout = setTimeout(abort, 10000);
      let rawReply = '';
      let firstTokenMs = null;
      let retrySameModel = false;
      try {
        const response = await fetch(
          `https://generativelanguage.googleapis.com/v1beta/models/${encodeURIComponent(model)}:streamGenerateContent?alt=sse`,
          {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'x-goog-api-key': apiKey },
            body: JSON.stringify(payload),
            signal: controller.signal,
          }
        );

        if (!response.ok) {
          const status = response.status;
          const body = (await response.text()).slice(0, 300);
          const quota = status === 429 && /quota|resource.exhausted/i.test(body);
          const code = status === 401 || status === 403 ? 'CONFIGURATION'
            : status === 429 ? 'RATE_LIMIT'
            : status === 400 ? 'BAD_REQUEST'
            : 'PROVIDER_UNAVAILABLE';
          lastFailure = tutorFailure(code,
            code === 'CONFIGURATION' ? 'AI Tutor server configuration needs attention.'
              : code === 'RATE_LIMIT' ? 'AI Tutor is busy right now. Please retry shortly.'
              : code === 'BAD_REQUEST' ? 'AI Tutor could not process this question.'
              : 'AI provider is temporarily unavailable. Please retry.',
            code !== 'CONFIGURATION' && code !== 'BAD_REQUEST');
          attemptLog.push({ model, status, code, elapsedMs: Date.now() - startedAt });
          if (code === 'CONFIGURATION' || code === 'BAD_REQUEST') throw lastFailure;
          retrySameModel = !quota && [429, 500, 502, 503, 504].includes(status) && attempt === 0;
        } else if (!response.body) {
          lastFailure = tutorFailure('PROVIDER_UNAVAILABLE', 'AI provider sent an empty response. Please retry.');
          attemptLog.push({ model, code: lastFailure.code, elapsedMs: Date.now() - startedAt });
        } else {
          const reader = response.body.getReader();
          const decoder = new TextDecoder();
          let pending = '';
          try {
            while (true) {
              const { value, done } = await reader.read();
              if (done) break;
              pending = (pending + decoder.decode(value, { stream: true })).replace(/\r\n/g, '\n');
              let boundary;
              while ((boundary = pending.indexOf('\n\n')) >= 0) {
                const frame = pending.slice(0, boundary);
                pending = pending.slice(boundary + 2);
                const parsed = parseProviderEvent(frame);
                if (!parsed?.text) continue;
                if (firstTokenMs === null) {
                  firstTokenMs = Date.now() - startedAt;
                  clearTimeout(timeout);
                  timeout = setTimeout(abort, 30000);
                }
                rawReply += parsed.text;
                options.onDelta?.(parsed.text);
              }
            }
            pending += decoder.decode();
            if (pending.trim()) {
              const parsed = parseProviderEvent(pending);
              if (parsed?.text) {
                if (firstTokenMs === null) firstTokenMs = Date.now() - startedAt;
                rawReply += parsed.text;
                options.onDelta?.(parsed.text);
              }
            }
          } finally {
            reader.releaseLock();
          }
          const reply = cleanTutorReply(rawReply);
          if (reply) {
            const result = {
              reply,
              model,
              hasModelPreview: /\b(dc\s+motor|electric\s+motor|armature|commutator)\b/i.test(`${question} ${reply}`),
            };
            tutorCache.set(key, result);
            return { ...result, firstTokenMs, totalMs: Date.now() - startedAt, attempts: attemptLog.length + 1 };
          }
          lastFailure = tutorFailure('EMPTY_RESPONSE', 'AI provider returned no answer. Please retry.');
          attemptLog.push({ model, code: lastFailure.code, elapsedMs: Date.now() - startedAt });
        }
      } catch (error) {
        if (options.signal?.aborted) throw tutorFailure('CANCELLED', 'Response stopped.', false);
        if (error.code === 'CONFIGURATION' || error.code === 'BAD_REQUEST') throw error;
        if (rawReply) throw tutorFailure('INTERRUPTED', 'The AI response was interrupted. Please retry.');
        lastFailure = error.name === 'AbortError'
          ? tutorFailure('TIMEOUT', 'AI provider took too long to start. Please retry.')
          : error.code ? error : tutorFailure('NETWORK', 'Could not reach the AI provider. Please retry.');
        attemptLog.push({ model, code: lastFailure.code, elapsedMs: Date.now() - startedAt });
      } finally {
        clearTimeout(timeout);
        options.signal?.removeEventListener('abort', abort);
      }
      if (retrySameModel) {
        await waitForRetry(attempt, options.signal);
        continue;
      }
      break;
    }
  }
  lastFailure.attempts = attemptLog;
  lastFailure.totalMs = Date.now() - startedAt;
  throw lastFailure;
}

module.exports = { streamPhysicsTutor, _testing: { parseProviderEvent } };
