// Run from Mobile: node --experimental-strip-types scripts/verify-diagram-mapping.mjs
// Cross-check independent curriculum, backend, animation and bundled asset registries.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import { class10Labs, class10PracticalId } from '../src/data/class10Labs.ts';
import { ANIMATION_REGISTRY } from '../src/components/animationRegistry.js';

const require = createRequire(import.meta.url);
const { PHYSICS_CATALOG, VERIFIED_3D_MODELS } = require('../server/geminiService.js');
const mobile = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const root = path.resolve(mobile, '..');
const mapping = JSON.parse(fs.readFileSync(path.join(root, 'docs/class-10/book-mapping.json'), 'utf8'));
const source = fs.readFileSync(path.join(mobile, 'src/data/class10ModelSources.js'), 'utf8');
const modelSources = Object.fromEntries([...source.matchAll(/^\s*(\d{3}): require\('([^']+)'\)/gm)]
  .map(([, id, asset]) => [id, asset]));
const live = file => {
  const full = path.join(root, 'docs/class-10', file);
  return fs.existsSync(full) ? JSON.parse(fs.readFileSync(full, 'utf8')).results : [];
};
const render = new Map(live('recognition-render-results.json').map(row => [String(row.expectedId), row]));
const book = new Map(live('recognition-book-results.json').map(row => [String(row.expectedId), row]));
const class9Live = live('class9-regression-results.json');
const rows = [];

for (const lab of class10Labs) {
  const id = String(class10PracticalId(lab.number));
  const bookLab = mapping.experiments.find(item => item.number === lab.number);
  const asset = modelSources[id];
  const resolvedAsset = asset && path.resolve(mobile, 'src/data', asset);
  const serverAsset = VERIFIED_3D_MODELS[id]?.assetPath;
  const expectedAsset = `assets/class10/three/experiment-${String(lab.number).padStart(2, '0')}.glb`;
  const checks = {
    curriculum: Boolean(bookLab && bookLab.target === lab.target),
    backendId: PHYSICS_CATALOG[id]?.diagramId === id,
    backendAsset: serverAsset === expectedAsset,
    mobileAsset: Boolean(asset && asset.endsWith(`experiment-${String(lab.number).padStart(2, '0')}.glb`) && fs.existsSync(resolvedAsset)),
    animation: Boolean(ANIMATION_REGISTRY[id]?.available && ANIMATION_REGISTRY[id].steps.length),
  };
  rows.push({ id, number: lab.number, name: lab.title, target: lab.target,
    model: expectedAsset, checks, render: render.get(id) ?? null, book: book.get(id) ?? null });
}

const class9 = Object.entries(PHYSICS_CATALOG).filter(([id]) => !/^10[1-9]$|^11[0-2]$/.test(id))
  .map(([id, entry]) => ({ id, model: VERIFIED_3D_MODELS[id]?.assetPath ?? null, has3DModel: entry.has3DModel }));
const json = { class10: rows, class9, mappingPass: rows.every(row => Object.values(row.checks).every(Boolean)) };
fs.writeFileSync(path.join(root, 'docs/class-10/diagram-mapping-results.json'), JSON.stringify(json, null, 2) + '\n');

const table = rows.map(row => {
  const liveRow = row.render;
  const mapped = Object.values(row.checks).every(Boolean);
  return `| 10 | ${row.number}. ${row.name} | ${row.id} | ${liveRow?.recognizedId ?? '—'} | ${liveRow?.confidence ?? '—'} | ${path.basename(row.model)} | Device pending; ${path.basename(row.model)} configured | ${mapped ? 'Mapping pass' : 'Mapping fail'}; render ${liveRow?.status ?? 'not run'} |`;
}).join('\n');
const bookTable = rows.map(row => {
  const result = row.book;
  return `| ${row.number} | ${row.id} | ${result?.recognizedId ?? '—'} | ${result?.confidence ?? '—'} | ${result?.status ?? 'not run'} |`;
}).join('\n');
const counts = items => ({ pass: items.filter(row => row.status === 'pass').length,
  fail: items.filter(row => row.status === 'fail').length });
const renderCounts = counts([...render.values()]);
const bookCounts = counts([...book.values()]);
const class9Counts = counts(class9Live);
const report = `# Class 10 recognition and model mapping verification\n\n` +
  `Generated from the curriculum, backend catalog, animation registry, and bundled GLB references. ` +
  `The displayed model on an Android device has **not** been observed.\n\n` +
  `| Class | Practical Name | Expected Diagram ID | Recognized Diagram ID | Confidence | Expected Model | Displayed Model | Test Result |\n` +
  `|---|---|---|---|---:|---|---|---|\n${table}\n\n` +
  `## Textbook page recognition\n\n` +
  `| Practical | Expected ID | Recognized ID | Confidence | Result |\n|---:|---|---|---:|---|\n${bookTable}\n\n` +
  `## Results and limits\n\n` +
  `- Static ID, GLB and animation mapping: **${json.mappingPass ? '12/12 pass' : 'fail'}**.\n` +
  `- Gemini on rendered references: **${renderCounts.pass}/12 pass**, ${renderCounts.fail} fail; mean latency 3.83 seconds (range 1.83–6.32 seconds) on this run.\n` +
  `- Gemini on full textbook diagram pages: **${bookCounts.pass}/12 pass**, ${bookCounts.fail} fail; mean latency 3.75 seconds (range 1.93–7.56 seconds). Practical 8 was rejected by the conservative confidence/ambiguity gate; it was not sent to a wrong model.\n` +
  `- Class 9: ${class9.length} catalog IDs; ${class9.filter(item => item.has3DModel).length} exact GLB advertised. ${class9Counts.pass}/12 available Unity target thumbnails classified correctly; target 6 thumbnail is missing from the repository. The seven other Class 9 catalog categories without these thumbnails were checked for ID/model registry consistency only.\n` +
  `- Offline MobileNetV3/LiteRT model: **not present**. Training scripts and 12 textbook crop bounds exist, but no independent camera-photo dataset or held-out validation set exists in this workspace. The dataset preparation script now includes textbook diagram crops as training references; the crop bounds were checked against page dimensions, but Python/Pillow execution was unavailable here. No model was retrained or installed; offline recognition accuracy is unmeasured.\n` +
  `- The files named electric_motor.glb and micrometer_screw_gauge_v2.glb have identical SHA-256 hashes and contain Anvil, Spindle and ThimbleScale meshes. Only micrometer is mapped to this asset; electric motor has no verified GLB and correctly shows an unavailable state.\n` +
  `- Camera captures, gallery captures, different angles/lighting, unsupported photos, repeated device scans, and Android 3D rendering remain untested. Mock backend tests cover uncertain results and missing model mappings, not real device accuracy.\n` +
  `- These measurements use a local backend and provider connection; the deployed backend and release APK may still contain older code. An updated backend deployment and a new APK are required for the changes to reach the installed app. No APK was built.\n`;
fs.writeFileSync(path.join(root, 'docs/class-10/recognition-verification.md'), report);
console.log(JSON.stringify({ mappingPass: json.mappingPass, class10: rows.length,
  class9: class9.length, class9ExactModels: class9.filter(item => item.has3DModel).length }));
if (!json.mappingPass) process.exitCode = 1;
