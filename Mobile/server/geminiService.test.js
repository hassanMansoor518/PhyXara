/**
 * PhyXara Gemini Multi-Model Fallback Test Suite
 *
 * Tests all 12 required scenarios using mocked API responses.
 * Does NOT consume real API quota.
 *
 * Run: node server/geminiService.test.js
 */

const assert = require('assert');
const fs = require('fs');
const path = require('path');

// ─── Mock fetch globally before requiring geminiService ───

let fetchCallCount = 0;
let fetchMockResponses = [];
let fetchCallLog = [];

global.fetch = async (url, options) => {
  fetchCallCount++;
  const callIndex = fetchCallCount - 1;
  fetchCallLog.push({ url, options, index: callIndex });

  // Extract model name from URL for matching
  const modelMatch = url.match(/models\/([^:]+):/);
  const model = modelMatch ? modelMatch[1] : 'unknown';

  // Find the matching response in the mock queue
  let mockResponse;
  if (typeof fetchMockResponses === 'function') {
    mockResponse = fetchMockResponses(callIndex, model, url);
  } else if (fetchMockResponses.length > 0) {
    mockResponse = fetchMockResponses.shift();
  } else {
    mockResponse = {
      ok: false,
      status: 500,
      headers: new Map(),
      text: async () => 'No mock responses configured',
    };
  }

  // If mockResponse is an Error, throw it (simulating network failure)
  if (mockResponse instanceof Error) {
    throw mockResponse;
  }

  return mockResponse;
};

// Now require the service after mocking fetch
const {
  analyzeImageWithGemini,
  askPhysicsTutor,
  processDiagramScan,
  VERIFIED_3D_MODELS,
  PHYSICS_CATALOG,
  _testing,
} = require('./geminiService');

const {
  classifyError,
  calculateBackoffDelay,
  getModelList,
  getRetryConfig,
  isCircuitOpen,
  recordModelFailure,
  recordModelSuccess,
  modelCircuitBreaker,
  ERROR_CATEGORY,
  CIRCUIT_BREAKER_THRESHOLD,
} = _testing;

// ─── Test helpers ───

const FAKE_API_KEY = 'test-api-key-fake-12345';
const FAKE_BASE64 = 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';

function makeSuccessResponse(diagramType = 'electric-motor', overrides = {}) {
  const geminiOutput = JSON.stringify({
    recognized: true,
    diagramType,
    objectName: 'DC Electric Motor',
    confidence: 0.95,
    detectedComponents: ['Armature Coil', 'Magnets', 'Commutator'],
    principle: 'Electromagnetic torque',
    formula: 'τ = NIAB sin(θ)',
    reason: 'Visible coil, magnets, and commutator',
    ...overrides,
  });

  return {
    ok: true,
    status: 200,
    headers: new Map(),
    text: async () => JSON.stringify({
      candidates: [{ content: { parts: [{ text: geminiOutput }] } }],
    }),
  };
}

function makeErrorResponse(status, body = '', retryAfter = null) {
  const headers = new Map();
  if (retryAfter) headers.set('retry-after', retryAfter);
  return {
    ok: false,
    status,
    headers: { get: (key) => headers.get(key) },
    text: async () => body || `Error ${status}`,
  };
}

function resetMocks() {
  _testing.analysisCache.clear();
  _testing.tutorCache._testing.entries.clear();
  fetchCallCount = 0;
  fetchMockResponses = [];
  fetchCallLog = [];
  modelCircuitBreaker.clear();
}

// Override env for tests to use fast retries
process.env.GEMINI_PRIMARY_MODEL = 'gemini-3.8-flash';
process.env.GEMINI_FALLBACK_MODELS = 'gemini-3.5-flash,gemini-2.5-flash';
process.env.GEMINI_TUTOR_MODEL = 'gemini-3.8-flash';
process.env.GEMINI_TUTOR_FALLBACK_MODELS = 'gemini-3.5-flash,gemini-2.5-flash';
process.env.GEMINI_MAX_RETRIES = '1';
process.env.GEMINI_RETRY_BASE_DELAY_MS = '10';    // Fast for tests
process.env.GEMINI_RETRY_MAX_DELAY_MS = '50';
process.env.GEMINI_REQUEST_TIMEOUT_MS = '5000';
process.env.GEMINI_TOTAL_TIMEOUT_MS = '30000';

// ─── Test runner ───

const tests = [];
let passed = 0;
let failed = 0;

function test(name, fn) {
  tests.push({ name, fn });
}

async function runTests() {
  console.log('\n══════════════════════════════════════════════════════');
  console.log('  PhyXara Gemini Fallback Test Suite');
  console.log('══════════════════════════════════════════════════════\n');

  for (const { name, fn } of tests) {
    resetMocks();
    try {
      await fn();
      passed++;
      console.log(`  ✅ PASS: ${name}`);
    } catch (err) {
      failed++;
      console.log(`  ❌ FAIL: ${name}`);
      console.log(`          ${err.message}`);
    }
  }

  console.log('\n──────────────────────────────────────────────────────');
  console.log(`  Results: ${passed} passed, ${failed} failed, ${tests.length} total`);
  console.log('──────────────────────────────────────────────────────\n');

  process.exit(failed > 0 ? 1 : 0);
}

// ═══════════════════════════════════════════════════════════════════════════════
// Test Cases
// ═══════════════════════════════════════════════════════════════════════════════

// 1. Primary model succeeds
test('Primary model succeeds on first try', async () => {
  fetchMockResponses = [makeSuccessResponse('electric-motor')];
  const result = await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramType, 'electric-motor');
  assert.strictEqual(fetchCallCount, 1, 'Should only make 1 API call');
});

// 2. Primary model returns 503; retry succeeds
test('Primary model 503 then retry succeeds', async () => {
  fetchMockResponses = [
    makeErrorResponse(503, 'Service temporarily unavailable'),
    makeSuccessResponse('micrometer'),
  ];
  const result = await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramType, 'micrometer');
  assert.strictEqual(fetchCallCount, 2, 'Should retry once on 503');
});

// 3. Primary model repeatedly returns 503; fallback model succeeds
test('Primary 503 exhausted, fallback model succeeds', async () => {
  fetchMockResponses = (callIndex, model) => {
    if (model === 'gemini-3.8-flash') {
      return makeErrorResponse(503, 'This model is currently experiencing high demand');
    }
    if (model === 'gemini-3.5-flash') {
      return makeSuccessResponse('circuit');
    }
    return makeErrorResponse(503, 'Still busy');
  };
  const result = await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramType, 'circuit');
  // Primary should be tried maxRetries+1 times (2), then fallback should succeed
  assert.ok(fetchCallCount >= 3, `Expected >= 3 calls, got ${fetchCallCount}`);
});

// 4. Primary model returns 429 quota exhaustion; fallback succeeds
test('Primary 429 quota exhaustion, immediate fallback', async () => {
  fetchMockResponses = (callIndex, model) => {
    if (model === 'gemini-3.8-flash') {
      return makeErrorResponse(429, 'Resource has been exhausted. Quota exceeded.');
    }
    if (model === 'gemini-3.5-flash') {
      return makeSuccessResponse('transformer');
    }
    return makeErrorResponse(429, 'quota');
  };
  const result = await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramType, 'transformer');
  // Should NOT retry the primary model multiple times for quota — should switch immediately
  const primaryCalls = fetchCallLog.filter(c => c.url.includes('gemini-3.8-flash')).length;
  assert.strictEqual(primaryCalls, 1, `Quota exhaustion should not retry same model, got ${primaryCalls} calls`);
});

// 5. One fallback fails and a later fallback succeeds
test('First fallback fails, second fallback succeeds', async () => {
  fetchMockResponses = (callIndex, model) => {
    if (model === 'gemini-3.8-flash') {
      return makeErrorResponse(503, 'Unavailable');
    }
    if (model === 'gemini-3.5-flash') {
      return makeErrorResponse(404, 'Model not found');
    }
    if (model === 'gemini-2.5-flash') {
      return makeSuccessResponse('vernier');
    }
    return makeErrorResponse(500, 'Error');
  };
  const result = await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramType, 'vernier');
});

// 6. Every model fails
test('All models fail throws comprehensive error', async () => {
  fetchMockResponses = () => makeErrorResponse(503, 'Overloaded');
  try {
    await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
    assert.fail('Should have thrown');
  } catch (err) {
    assert.ok(
      err.message.includes('unavailable') || err.message.includes('All'),
      `Error message should indicate all models failed: ${err.message}`
    );
    assert.ok(err.attemptLog, 'Should include attemptLog');
    assert.ok(err.attemptLog.length > 0, 'attemptLog should not be empty');
  }
});

// 7. Invalid API key / permission error does not trigger pointless retries
test('401 auth error aborts immediately without trying fallback models', async () => {
  fetchMockResponses = [
    makeErrorResponse(401, 'API key not valid. Please pass a valid API key.'),
  ];
  try {
    await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
    assert.fail('Should have thrown');
  } catch (err) {
    assert.ok(err.message.includes('authentication'), `Got: ${err.message}`);
    assert.strictEqual(fetchCallCount, 1, 'Should NOT try other models after auth error');
  }
});

// 8. Invalid request (400) does not trigger endless fallback
test('400 bad request aborts without retrying or falling back', async () => {
  fetchMockResponses = [
    makeErrorResponse(400, 'Invalid argument: image format not supported'),
  ];
  try {
    await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
    assert.fail('Should have thrown');
  } catch (err) {
    assert.ok(err.message.includes('rejected'), `Got: ${err.message}`);
    assert.strictEqual(fetchCallCount, 1, 'Should NOT retry on 400');
  }
});

// 9. Malformed model output is handled safely
test('Malformed JSON output retries then fails gracefully', async () => {
  // Return invalid JSON from all models
  fetchMockResponses = () => ({
    ok: true,
    status: 200,
    headers: new Map(),
    text: async () => JSON.stringify({
      candidates: [{ content: { parts: [{ text: 'This is not valid JSON {{{' }] } }],
    }),
  });

  try {
    await analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
    assert.fail('Should have thrown on malformed JSON');
  } catch (err) {
    assert.ok(
      err.message.includes('unparseable') || err.message.includes('unavailable') || err.message.includes('All'),
      `Error should mention parse failure or exhaustion: ${err.message}`
    );
  }
});

// 10. Concurrent requests do not create infinite loops
test('Concurrent requests resolve independently', async () => {
  let callCounter = 0;
  fetchMockResponses = () => {
    callCounter++;
    if (callCounter <= 6) {
      // First few calls: 503 for primary, then success for fallback
      return makeErrorResponse(503, 'Busy');
    }
    return makeSuccessResponse('generator');
  };

  // Run 3 concurrent requests
  const promises = [
    analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY).catch(e => ({ error: e.message })),
    analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY).catch(e => ({ error: e.message })),
    analyzeImageWithGemini(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY).catch(e => ({ error: e.message })),
  ];

  const results = await Promise.all(promises);
  // At least some should complete (success or structured failure, not infinite hang)
  assert.strictEqual(results.length, 3, 'All 3 concurrent requests should resolve');
  for (const r of results) {
    assert.ok(
      r.diagramType || r.error,
      'Each result should be a success or a structured error'
    );
  }
});

// 11. Existing diagram scan response structure remains unchanged
test('processDiagramScan returns expected response structure', async () => {
  fetchMockResponses = [makeSuccessResponse('electric-motor')];
  const result = await processDiagramScan(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);

  // Verify all expected fields exist
  const requiredFields = [
    'success', 'recognized', 'diagramId', 'name', 'title',
    'chapter', 'board', 'confidence', 'components', 'principle',
    'formula', 'has3DModel', 'modelKey', 'modelName', 'statusNotice',
    'geminiReason',
  ];

  for (const field of requiredFields) {
    assert.ok(field in result, `Response missing required field: ${field}`);
  }

  assert.strictEqual(result.success, true);
  assert.strictEqual(result.recognized, true);
  assert.strictEqual(result.diagramId, 'electric-motor');
  assert.ok(Array.isArray(result.components), 'components should be an array');
});

// 12. Frontend receives a useful error when all models fail
test('processDiagramScan returns user-friendly error on total failure', async () => {
  fetchMockResponses = () => makeErrorResponse(503, 'Overloaded');
  try {
    await processDiagramScan(FAKE_BASE64, 'image/jpeg', FAKE_API_KEY);
    assert.fail('Should have thrown');
  } catch (err) {
    // The error should be catchable by the server's try/catch and converted to a user-friendly response
    assert.ok(err.message, 'Error should have a message');
    assert.ok(
      !err.message.includes(FAKE_API_KEY),
      'Error should NOT contain the API key'
    );
  }
});

// ─── Unit tests for helper functions ───

test('classifyError correctly categorizes HTTP statuses', () => {
  assert.strictEqual(classifyError(new Error(''), 401, ''), ERROR_CATEGORY.AUTH_ERROR);
  assert.strictEqual(classifyError(new Error(''), 403, ''), ERROR_CATEGORY.AUTH_ERROR);
  assert.strictEqual(classifyError(new Error(''), 400, ''), ERROR_CATEGORY.BAD_REQUEST);
  assert.strictEqual(classifyError(new Error(''), 404, ''), ERROR_CATEGORY.MODEL_NOT_FOUND);
  assert.strictEqual(classifyError(new Error(''), 429, 'Rate limit'), ERROR_CATEGORY.RATE_LIMITED);
  assert.strictEqual(classifyError(new Error(''), 429, 'resource_exhausted quota'), ERROR_CATEGORY.QUOTA_EXHAUSTED);
  assert.strictEqual(classifyError(new Error(''), 503, ''), ERROR_CATEGORY.TRANSIENT);
  assert.strictEqual(classifyError(new Error(''), 500, ''), ERROR_CATEGORY.TRANSIENT);
  assert.strictEqual(classifyError(new Error('fetch failed'), null, ''), ERROR_CATEGORY.NETWORK_ERROR);
});

test('calculateBackoffDelay respects Retry-After header', () => {
  const delay = calculateBackoffDelay(0, 1000, 10000, '5');
  assert.strictEqual(delay, 5000, 'Should use Retry-After value');
});

test('calculateBackoffDelay increases exponentially', () => {
  // With fixed seed-like behavior, at least verify the order of magnitude
  const d0 = calculateBackoffDelay(0, 1000, 30000, null);
  const d2 = calculateBackoffDelay(2, 1000, 30000, null);
  // d0 ~= 1000 ± 250, d2 ~= 4000 ± 1000
  assert.ok(d0 >= 500 && d0 <= 1500, `d0=${d0} should be ~1000`);
  assert.ok(d2 >= 2500 && d2 <= 5500, `d2=${d2} should be ~4000`);
});

test('getModelList returns primary + fallbacks from env', () => {
  const models = getModelList();
  assert.strictEqual(models[0], 'gemini-3.8-flash');
  assert.ok(models.includes('gemini-3.5-flash'));
  assert.ok(models.includes('gemini-2.5-flash'));
  // No duplicates
  const unique = new Set(models);
  assert.strictEqual(unique.size, models.length, 'No duplicate models');
});

test('Circuit breaker opens after threshold failures', () => {
  const testModel = 'test-circuit-model';
  for (let i = 0; i < CIRCUIT_BREAKER_THRESHOLD; i++) {
    recordModelFailure(testModel);
  }
  assert.strictEqual(isCircuitOpen(testModel), true, 'Circuit should be open');
  recordModelSuccess(testModel);
  assert.strictEqual(isCircuitOpen(testModel), false, 'Circuit should be closed after success');
});

// ─── Run ───
test('Identical concurrent and repeated scans share one API request', async () => {
  resetMocks();
  fetchMockResponses = [makeSuccessResponse()];
  const [first, second] = await Promise.all([
    analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY),
    analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY),
  ]);
  first.diagramType = 'changed-by-caller';
  const cached = await analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY);
  assert.strictEqual(fetchCallCount, 1);
  assert.strictEqual(second.diagramType, 'electric-motor');
  assert.strictEqual(cached.diagramType, 'electric-motor');
});

test('Expired entries and different API keys require a new request', async () => {
  resetMocks();
  fetchMockResponses = [makeSuccessResponse(), makeSuccessResponse(), makeSuccessResponse()];
  await analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY);
  for (const entry of _testing.analysisCache.values()) entry.savedAt = 0;
  await analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY);
  await analyzeImageWithGemini(FAKE_BASE64, 'image/png', 'different-test-key');
  assert.strictEqual(fetchCallCount, 3);
});

test('Failed requests are not cached and retries can be disabled', async () => {
  resetMocks();
  const retries = process.env.GEMINI_MAX_RETRIES;
  process.env.GEMINI_MAX_RETRIES = '0';
  try {
    assert.strictEqual(getRetryConfig().maxRetries, 0);
    fetchMockResponses = [makeErrorResponse(401), makeSuccessResponse()];
    await assert.rejects(analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY));
    await analyzeImageWithGemini(FAKE_BASE64, 'image/png', FAKE_API_KEY);
    assert.strictEqual(fetchCallCount, 2);
  } finally {
    process.env.GEMINI_MAX_RETRIES = retries;
  }
});

test('askPhysicsTutor returns reply with history and falls back on 503', async () => {
  resetMocks();
  fetchMockResponses = [
    makeErrorResponse(503, 'Overloaded'),
    makeErrorResponse(503, 'Overloaded'),
    {
      ok: true,
      status: 200,
      headers: new Map(),
      text: async () => JSON.stringify({
        candidates: [{ content: { parts: [{ text: 'Torque in a DC motor is given by τ = NIAB sin(θ).' }] } }],
      }),
    },
  ];
  const res = await askPhysicsTutor(
    'How does an electric motor work?',
    [{ sender: 'user', text: 'Hi' }, { sender: 'tutor', text: 'Hello!' }],
    FAKE_API_KEY
  );
  assert.strictEqual(res.success, true);
  assert.ok(res.reply.includes('Torque'));
  assert.strictEqual(res.hasModelPreview, true);
  assert.strictEqual(res.model, 'gemini-3.5-flash');
  assert.strictEqual(fetchCallCount, 3);
  const payload = JSON.parse(fetchCallLog[0].options.body);
  assert.deepStrictEqual(payload.generationConfig.thinkingConfig, { thinkingLevel: 'low' });
  assert.strictEqual(payload.generationConfig.maxOutputTokens, 768);
  assert.strictEqual(payload.contents.length, 3);
});

test('askPhysicsTutor retries a transient failure before showing an error', async () => {
  resetMocks();
  fetchMockResponses = [
    makeErrorResponse(503, 'Overloaded'),
    {
      ok: true,
      status: 200,
      headers: new Map(),
      text: async () => JSON.stringify({
        candidates: [{ content: { parts: [{ text: 'Current is 3 A.' }] } }],
      }),
    },
  ];
  const res = await askPhysicsTutor('Find the current.', [], FAKE_API_KEY);
  assert.strictEqual(res.reply, 'Current is 3 A.');
  assert.strictEqual(fetchCallCount, 2);
  assert.ok(fetchCallLog.every((call) => call.url.includes('gemini-3.8-flash')));
});

test('askPhysicsTutor switches model after a timed out request', async () => {
  resetMocks();
  const abortError = new Error('This operation was aborted');
  abortError.name = 'AbortError';
  fetchMockResponses = [
    abortError,
    {
      ok: true,
      status: 200,
      headers: new Map(),
      text: async () => JSON.stringify({
        candidates: [{ content: { parts: [{ text: 'The answer is 3 A.' }] } }],
      }),
    },
  ];
  const res = await askPhysicsTutor('Find the current.', [], FAKE_API_KEY);
  assert.strictEqual(res.model, 'gemini-3.5-flash');
  assert.strictEqual(fetchCallCount, 2);
});

test('Class 10 recognition maps each supported ID to its own bundled model', async () => {
  for (let number = 1; number <= 12; number++) {
    resetMocks();
    const id = String(100 + number);
    fetchMockResponses = [makeSuccessResponse(id)];
    const result = await processDiagramScan(FAKE_BASE64, 'image/png', FAKE_API_KEY);
    assert.strictEqual(result.success, true, `Practical ${number} should be recognized`);
    assert.strictEqual(result.diagramId, id);
    assert.strictEqual(result.has3DModel, true);
    assert.strictEqual(result.modelKey, id);
    assert.strictEqual(PHYSICS_CATALOG[id].diagramId, id);
    assert.ok(fs.existsSync(path.join(path.dirname(require.resolve('./geminiService')), '..', VERIFIED_3D_MODELS[id].assetPath)));
    const prompt = JSON.parse(fetchCallLog[0].options.body).contents[0].parts[0].text;
    assert.ok(prompt.includes(`"${id}":`), `Practical ${number} must be in the recognition prompt`);
  }
});

test('Ambiguous or low-confidence recognition does not open a model', async () => {
  for (const overrides of [
    { confidence: 0.7 },
    { confidence: 0.95, secondChoice: '104', secondChoiceConfidence: 0.9 },
  ]) {
    resetMocks();
    fetchMockResponses = [makeSuccessResponse('103', overrides)];
    const result = await processDiagramScan(FAKE_BASE64, 'image/png', FAKE_API_KEY);
    assert.strictEqual(result.success, false);
    assert.strictEqual(result.recognized, false);
    assert.strictEqual(result.diagramId, undefined);
  }
});

test('Class 9 diagrams without an exact GLB remain recognized without a fake model', async () => {
  for (const id of ['circuit', 'electric-motor']) {
    resetMocks();
    fetchMockResponses = [makeSuccessResponse(id)];
    const result = await processDiagramScan(FAKE_BASE64, 'image/png', FAKE_API_KEY);
    assert.strictEqual(result.success, true);
    assert.strictEqual(result.diagramId, id);
    assert.strictEqual(result.has3DModel, false);
    assert.strictEqual(result.modelKey, null);
    assert.strictEqual(VERIFIED_3D_MODELS[id], undefined);
  }
});

test('Consecutive different images do not reuse the previous diagram result', async () => {
  resetMocks();
  fetchMockResponses = [makeSuccessResponse('101'), makeSuccessResponse('102')];
  const first = await processDiagramScan(FAKE_BASE64, 'image/png', FAKE_API_KEY);
  const second = await processDiagramScan(`${FAKE_BASE64}A`, 'image/png', FAKE_API_KEY);
  assert.strictEqual(first.diagramId, '101');
  assert.strictEqual(second.diagramId, '102');
  assert.strictEqual(fetchCallCount, 2);
});

test('Unsupported image does not resolve to a model', async () => {
  resetMocks();
  fetchMockResponses = [makeSuccessResponse('unrecognized', { recognized: false, confidence: 0.1 })];
  const result = await processDiagramScan(FAKE_BASE64, 'image/png', FAKE_API_KEY);
  assert.strictEqual(result.success, false);
  assert.strictEqual(result.diagramId, undefined);
});

test('askPhysicsTutor returns readable plain text from Markdown and LaTeX', async () => {
  resetMocks();
  fetchMockResponses = [{
    ok: true,
    status: 200,
    headers: new Map(),
    text: async () => JSON.stringify({
      candidates: [{ content: { parts: [{ text: '## Velocity\n\n**Formula:** $$v = \\frac{\\text{displacement}}{\\text{time}}$$\n\n---\n- Unit: m/s' }] } }],
    }),
  }];
  const res = await askPhysicsTutor('What is velocity?', [], FAKE_API_KEY);
  assert.strictEqual(res.reply, 'Velocity\n\nFormula: v = (displacement) / (time)\n• Unit: m/s');
});

runTests();
