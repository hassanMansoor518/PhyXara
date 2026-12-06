// Run from Mobile: node --env-file=.env scripts/verify-class9-recognition.mjs
// Uses the existing Unity target thumbnails only; no camera photographs are available.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { processDiagramScan } = require('../server/geminiService');
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const folder = path.join(root, 'AR mode class 9/Assets/Editor/Vuforia/ImageTargetTextures/ARmode');
const expected = [
  'vernier', 'micrometer', 'inclined-plane', 'free-fall', 'limiting-friction',
  'rolling-friction', 'principle-of-moments', 'simple-pendulum', 'helical-spring',
  'archimedes-principle', 'syringe-density', 'calorimeter', 'heating-curve',
];
if (!process.env.GEMINI_API_KEY) throw new Error('GEMINI_API_KEY is required for live validation.');
const results = [];
for (let index = 0; index < expected.length; index++) {
  const number = index + 1;
  const image = path.join(folder, `referencematerial_${number}_scaled.jpg`);
  const started = Date.now();
  let result;
  if (!fs.existsSync(image)) {
    result = { target: `referencematerial_${number}`, expectedId: expected[index],
      recognizedId: null, confidence: null, status: 'missing-reference', reason: 'Unity target thumbnail is absent' };
  } else try {
    const response = await processDiagramScan(fs.readFileSync(image).toString('base64'), 'image/jpeg', process.env.GEMINI_API_KEY);
    result = { target: `referencematerial_${number}`, expectedId: expected[index],
      recognizedId: response.diagramId ?? null, confidence: response.confidence ?? null,
      status: response.success && response.diagramId === expected[index] ? 'pass' : 'fail',
      reason: response.success ? response.geminiReason ?? '' : response.message ?? response.error ?? '' };
  } catch (error) {
    result = { target: `referencematerial_${number}`, expectedId: expected[index],
      recognizedId: null, confidence: null, status: 'error', reason: error.message };
  }
  result.durationMs = Date.now() - started;
  results.push(result);
  process.stdout.write(`${number} ${result.status} ${result.recognizedId ?? '-'} ${result.durationMs}ms\n`);
}
const output = path.join(root, 'docs/class-10/class9-regression-results.json');
fs.writeFileSync(output, JSON.stringify({ testedAt: new Date().toISOString(), results }, null, 2) + '\n');
process.stdout.write(`Saved ${output}\n`);
