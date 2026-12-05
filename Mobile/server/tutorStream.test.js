const assert = require('node:assert/strict');
const { once } = require('node:events');
const { test } = require('node:test');

const originalFetch = global.fetch;
const savedKey = process.env.GEMINI_API_KEY;
process.env.GEMINI_API_KEY = 'test-key-not-real';
process.env.GEMINI_TUTOR_MODEL = 'gemini-3.5-flash-lite';
process.env.GEMINI_TUTOR_FALLBACK_MODELS = 'gemini-3.1-flash-lite';

const { streamPhysicsTutor, _testing } = require('./tutorStream');
const tutorCache = require('./tutorCache');
const { server } = require('./index');

function event(text) {
  return `data: ${JSON.stringify({ candidates: [{ content: { parts: [{ text }] } }] })}\r\n\r\n`;
}

function providerResponse(parts = [event('Force is a push or pull.')]) {
  const encoder = new TextEncoder();
  return new Response(new ReadableStream({
    start(controller) {
      for (const part of parts) controller.enqueue(encoder.encode(part));
      controller.close();
    },
  }), { status: 200, headers: { 'Content-Type': 'text/event-stream' } });
}

test('AI Tutor streaming, fallback, cache, cancellation and route', async t => {
  try {
    await t.test('parses provider frames split across network chunks', async () => {
      tutorCache._testing.entries.clear();
      const calls = [];
      global.fetch = async (url, options) => {
        calls.push({ url, options });
        const data = event('Force ') + event('is a push or pull.');
        return providerResponse([data.slice(0, 16), data.slice(16, 29), data.slice(29)]);
      };
      const chunks = [];
      const result = await streamPhysicsTutor('What is force?', [], 'test-key-not-real', {
        onDelta: chunk => chunks.push(chunk),
      });
      assert.deepEqual(chunks, ['Force ', 'is a push or pull.']);
      assert.equal(result.reply, 'Force is a push or pull.');
      assert.equal(result.model, 'gemini-3.5-flash-lite');
      assert.equal(calls.length, 1);
      assert.ok(!calls[0].url.includes('test-key-not-real'));
      assert.equal(calls[0].options.headers['x-goog-api-key'], 'test-key-not-real');
      assert.ok(result.firstTokenMs >= 0);
    });

    await t.test('reuses a completed generic answer without another provider call', async () => {
      tutorCache._testing.entries.clear();
      let calls = 0;
      global.fetch = async () => { calls++; return providerResponse(); };
      await streamPhysicsTutor('What is force?', [], 'test-key-not-real');
      const chunks = [];
      const cached = await streamPhysicsTutor('What is force?', [], 'test-key-not-real', {
        onDelta: chunk => chunks.push(chunk),
      });
      assert.equal(calls, 1);
      assert.equal(cached.cacheHit, true);
      assert.deepEqual(chunks, ['Force is a push or pull.']);
      await streamPhysicsTutor('What is force?', [{ sender: 'user', text: 'Hello' }], 'test-key-not-real');
      assert.equal(calls, 2);
    });

    await t.test('retries a transient 503 once and avoids duplicate text', async () => {
      tutorCache._testing.entries.clear();
      let calls = 0;
      global.fetch = async () => ++calls === 1
        ? new Response('overloaded', { status: 503 }) : providerResponse();
      const chunks = [];
      const result = await streamPhysicsTutor('What is momentum?', [], 'test-key-not-real', {
        onDelta: chunk => chunks.push(chunk),
      });
      assert.equal(calls, 2);
      assert.equal(result.reply, chunks.join(''));
    });

    await t.test('switches model after a provider timeout', async () => {
      tutorCache._testing.entries.clear();
      const urls = [];
      global.fetch = async url => {
        urls.push(url);
        if (urls.length === 1) throw new DOMException('aborted', 'AbortError');
        return providerResponse();
      };
      const result = await streamPhysicsTutor('What is inertia?', [], 'test-key-not-real');
      assert.equal(result.model, 'gemini-3.1-flash-lite');
      assert.equal(urls.length, 2);
    });

    await t.test('quota failure switches model without retrying the same quota', async () => {
      tutorCache._testing.entries.clear();
      const urls = [];
      global.fetch = async url => {
        urls.push(url);
        if (urls.length === 1) return new Response('quota exceeded', { status: 429 });
        return providerResponse();
      };
      const result = await streamPhysicsTutor('Define energy.', [], 'test-key-not-real');
      assert.equal(result.model, 'gemini-3.1-flash-lite');
      assert.equal(urls.length, 2);
    });

    await t.test('keeps only recent conversation context in the provider payload', async () => {
      tutorCache._testing.entries.clear();
      let payload;
      global.fetch = async (_url, options) => {
        payload = JSON.parse(options.body);
        return providerResponse();
      };
      const history = Array.from({ length: 20 }, (_, index) => ({
        sender: index % 2 ? 'tutor' : 'user', text: `Turn ${index} ` + 'x'.repeat(1000),
      }));
      await streamPhysicsTutor('Follow up?', history, 'test-key-not-real');
      assert.equal(payload.contents.length, 7);
      assert.ok(payload.contents.slice(0, 6).every(item => item.parts[0].text.length <= 600));
      assert.match(payload.contents[0].parts[0].text, /Turn 14/);
    });

    await t.test('serves concurrent questions independently', async () => {
      tutorCache._testing.entries.clear();
      global.fetch = async (_url, options) => {
        const question = JSON.parse(options.body).contents.at(-1).parts[0].text;
        return providerResponse([event(`Answer to ${question}`)]);
      };
      const [first, second] = await Promise.all([
        streamPhysicsTutor('Question A?', [], 'test-key-not-real'),
        streamPhysicsTutor('Question B?', [], 'test-key-not-real'),
      ]);
      assert.equal(first.reply, 'Answer to Question A?');
      assert.equal(second.reply, 'Answer to Question B?');
    });

    await t.test('cancels the upstream provider request', async () => {
      tutorCache._testing.entries.clear();
      const controller = new AbortController();
      let providerAborted = false;
      global.fetch = (_url, options) => new Promise((_resolve, reject) => {
        options.signal.addEventListener('abort', () => {
          providerAborted = true;
          reject(new DOMException('aborted', 'AbortError'));
        });
      });
      const pending = streamPhysicsTutor('Explain acceleration.', [], 'test-key-not-real', {
        signal: controller.signal,
      });
      setTimeout(() => controller.abort(), 10);
      await assert.rejects(pending, error => error.code === 'CANCELLED');
      assert.equal(providerAborted, true);
    });

    await t.test('HTTP route sends ready, deltas and completion as SSE', async () => {
      tutorCache._testing.entries.clear();
      global.fetch = async () => providerResponse([event('Velocity '), event('is displacement per time.')]);
      server.listen(0, '127.0.0.1');
      await once(server, 'listening');
      try {
        const response = await originalFetch(`http://127.0.0.1:${server.address().port}/api/ai-tutor/stream`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ question: 'Define velocity.' }),
        });
        assert.equal(response.status, 200);
        assert.match(response.headers.get('content-type'), /text\/event-stream/);
        const body = await response.text();
        assert.match(body, /event: ready/);
        assert.match(body, /event: delta/);
        assert.match(body, /event: done/);
        assert.ok(body.indexOf('event: ready') < body.indexOf('event: delta'));
      } finally {
        await new Promise(resolve => server.close(resolve));
      }
    });

    await t.test('HTTP route sends an in-stream error after provider failure', async () => {
      tutorCache._testing.entries.clear();
      global.fetch = async () => new Response('service unavailable', { status: 503 });
      server.listen(0, '127.0.0.1');
      await once(server, 'listening');
      try {
        const response = await originalFetch(`http://127.0.0.1:${server.address().port}/api/ai-tutor/stream`, {
          method: 'POST', headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ question: 'Explain refraction.' }),
        });
        const body = await response.text();
        assert.equal(response.status, 200);
        assert.match(body, /event: ready/);
        assert.match(body, /event: error/);
        assert.doesNotMatch(body, /event: done/);
      } finally {
        await new Promise(resolve => server.close(resolve));
      }
    });

    assert.equal(_testing.parseProviderEvent(event('ok').trim()).text, 'ok');
  } finally {
    global.fetch = originalFetch;
    if (savedKey === undefined) delete process.env.GEMINI_API_KEY;
    else process.env.GEMINI_API_KEY = savedKey;
  }
});
