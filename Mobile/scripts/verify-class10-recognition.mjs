// Run from Mobile: node --env-file=.env scripts/verify-class10-recognition.mjs --source=book
// Sends only the bundled reference images to the configured Gemini provider.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { processDiagramScan } = require('../server/geminiService');
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const source = process.argv.includes('--source=book') ? 'book' : 'render';
const selectedArg = process.argv.find(arg => arg.startsWith('--numbers='));
const selected = selectedArg ? new Set(selectedArg.slice('--numbers='.length).split(',').map(Number)) : null;
const mapping = JSON.parse(fs.readFileSync(path.join(root, 'docs/class-10/book-mapping.json'), 'utf8'));
const results = [];

if (!process.env.GEMINI_API_KEY) throw new Error('GEMINI_API_KEY is required for live recognition validation.');

for (const lab of mapping.experiments) {
  if (selected && !selected.has(lab.number)) continue;
  const expectedId = String(100 + lab.number);
  const image = source === 'book'
    ? path.join(root, 'docs/class-10', `book-page-${String(lab.pdf_diagram_page).padStart(2, '0')}.jpg`)
    : path.join(root, 'docs/class-10/models', `experiment-${String(lab.number).padStart(2, '0')}.png`);
  const started = Date.now();
  let result;
  try {
    const mimeType = source === 'book' ? 'image/jpeg' : 'image/png';
    const response = await processDiagramScan(fs.readFileSync(image).toString('base64'), mimeType, process.env.GEMINI_API_KEY);
    result = {
      number: lab.number, title: lab.title, expectedId,
      recognizedId: response.diagramId ?? null,
      confidence: response.confidence ?? null,
      modelKey: response.modelKey ?? null,
      status: response.success && response.diagramId === expectedId ? 'pass' : 'fail',
      reason: response.success ? response.geminiReason ?? '' : response.message ?? response.error ?? '',
    };
  } catch (error) {
    result = { number: lab.number, title: lab.title, expectedId, recognizedId: null,
      confidence: null, modelKey: null, status: 'error', reason: error.message };
  }
  result.durationMs = Date.now() - started;
  results.push(result);
  process.stdout.write(`${String(lab.number).padStart(2, '0')} ${result.status} ${result.recognizedId ?? '-'} ${result.durationMs}ms\n`);
}

const suffix = selected ? `-${[...selected].join('-')}` : '';
const output = path.join(root, 'docs/class-10', `recognition-${source}${suffix}-results.json`);
fs.writeFileSync(output, JSON.stringify({ source, testedAt: new Date().toISOString(), results }, null, 2) + '\n');
process.stdout.write(`Saved ${output}\n`);
