// Shared by the Unity model bakes (build-class9-models.mjs, bake-class10-unity-models.mjs):
// loads Unity FBX exports in Node and looks up the colour Unity actually renders for each material.
import * as THREE from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
import { readFileSync, readdirSync } from 'node:fs';
// shortcut: pngjs is only installed as a dependency of @clerk; add it as a devDependency if that ever drops it.
import { PNG } from 'pngjs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

// FBXLoader decodes embedded textures through the DOM; in Node let it create empty images.
globalThis.document = { createElementNS: () => ({ addEventListener() {}, removeEventListener() {}, style: {} }) };
globalThis.self = globalThis;

export const unityProject = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../AR mode class 9');
const unityAssets = path.join(unityProject, 'Assets');

export function loadFbx(file) {
  const bytes = readFileSync(file);
  const root = new FBXLoader().parse(bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength), '');
  root.updateMatrixWorld(true);
  return root;
}

// Unity materials by name (the FBX keeps only a white tint plus a texture) and asset files by GUID.
const materialFiles = new Map(), guidFiles = new Map();
for (const entry of readdirSync(unityAssets, { recursive: true })) {
  const file = path.join(unityAssets, entry);
  if (entry.endsWith('.mat') && !materialFiles.has(path.basename(entry, '.mat'))) materialFiles.set(path.basename(entry, '.mat'), file);
  if (entry.endsWith('.meta')) {
    const guid = /^guid: ([0-9a-f]+)/m.exec(readFileSync(file, 'utf8'))?.[1];
    if (guid) guidFiles.set(guid, file.slice(0, -5));
  }
}
const textureAverages = new Map();
function textureAverage(file) {
  if (!textureAverages.has(file)) {
    let average = null;
    if (file?.toLowerCase().endsWith('.png')) {
      const { data } = PNG.sync.read(readFileSync(file));
      const sum = [0, 0, 0];
      for (let i = 0; i < data.length; i += 4) for (let c = 0; c < 3; c++) sum[c] += data[i + c];
      average = sum.map(value => value / (data.length / 4) / 255);
    }
    textureAverages.set(file, average);
  }
  return textureAverages.get(file);
}

export const unmatchedMaterials = new Set();
/** [r, g, b, alpha] (0-255 sRGB) as Unity renders the material: _BaseColor times its texture's average colour.
 *  Falls back to the FBX colour when no Unity material has this name. */
export function unityColor(material) {
  const file = materialFiles.get(material.name);
  const text = file && readFileSync(file, 'utf8');
  const base = text && (/- _BaseColor: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+), a: ([\d.e-]+)\}/.exec(text)
    ?? /- _Color: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+), a: ([\d.e-]+)\}/.exec(text));
  if (!base) {
    unmatchedMaterials.add(material.name);
    const { r, g, b } = material.color ? material.color.getRGB({ r: 0, g: 0, b: 0 }, THREE.SRGBColorSpace) : { r: .6, g: .65, b: .7 };
    return [r, g, b].map(v => Math.round(v * 255)).concat(material.transparent ? Math.round(material.opacity * 100) / 100 : 1);
  }
  const [r, g, b, a] = base.slice(1).map(Number);
  const textureGuid = /- _BaseMap:\s*\n\s*m_Texture: \{fileID: \d+, guid: ([0-9a-f]+)/.exec(text)?.[1]
    ?? /- _MainTex:\s*\n\s*m_Texture: \{fileID: \d+, guid: ([0-9a-f]+)/.exec(text)?.[1];
  const tint = textureAverage(guidFiles.get(textureGuid)) ?? [1, 1, 1];
  const transparent = /- _Surface: 1\b/.test(text);
  return [r * tint[0], g * tint[1], b * tint[2]].map(v => Math.round(Math.min(1, v) * 255)).concat(transparent ? Math.round(a * 100) / 100 : 1);
}
/** Unity's _Metallic and _Smoothness for the material, when it has a Unity .mat file. */
export function unitySurface(material) {
  const file = materialFiles.get(material.name);
  const text = file ? readFileSync(file, 'utf8') : '';
  const metallic = Number(/- _Metallic: ([\d.e-]+)/.exec(text)?.[1] ?? 0);
  const smoothness = Number(/- _Smoothness: ([\d.e-]+)/.exec(text)?.[1] ?? /- _Glossiness: ([\d.e-]+)/.exec(text)?.[1] ?? .35);
  return { metalness: metallic, roughness: 1 - smoothness };
}
