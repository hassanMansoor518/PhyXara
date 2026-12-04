const assert = require('node:assert/strict');
const { once } = require('node:events');
const { test } = require('node:test');
const { server } = require('./index');

test('AI tutor route validates input and reports missing server key', async () => {
  const savedKey = process.env.GEMINI_API_KEY;
  delete process.env.GEMINI_API_KEY;
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  try {
    const endpoint = `http://127.0.0.1:${server.address().port}/api/ai-tutor`;
    const invalid = await fetch(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: '{}',
    });
    assert.equal(invalid.status, 400);
    const unavailable = await fetch(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ question: 'What is Ohm law?' }),
    });
    assert.equal(unavailable.status, 503);
    assert.match((await unavailable.json()).error, /GEMINI_API_KEY/);
  } finally {
    if (savedKey !== undefined) process.env.GEMINI_API_KEY = savedKey;
    await new Promise(resolve => server.close(resolve));
  }
});
