// Turns the Unity Class 10 book models into the app's Class 10 GLBs (web) and embedded GLB bytes (Android).
// 1. In Unity export the models: Unity -batchmode -quit -projectPath "AR mode class 9" -executeMethod Class10FbxExport.Export
// 2. Run from Mobile: node scripts/bake-class10-unity-models.mjs
// Replaces the output of build-class10-models.mjs (the older three.js-built apparatus).
import * as THREE from 'three';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
import { SimplifyModifier } from 'three/addons/modifiers/SimplifyModifier.js';
import { mergeVertices } from 'three/addons/utils/BufferGeometryUtils.js';
import { mkdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { loadFbx, unityColor, unityProject, unitySurface, unmatchedMaterials } from './unityMaterials.mjs';

// GLTFExporter uses browser FileReader for its binary blob in Node.
if (!globalThis.FileReader) globalThis.FileReader = class {
  readAsArrayBuffer(blob) { blob.arrayBuffer().then(data => { this.result = data; this.onloadend?.(); }).catch(error => this.onerror?.(error)); }
  readAsDataURL(blob) { blob.arrayBuffer().then(data => { this.result = `data:${blob.type};base64,${Buffer.from(data).toString('base64')}`; this.onloadend?.(); }).catch(error => this.onerror?.(error)); }
};

const mobileRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const fbxFolder = path.join(unityProject, 'Library/Class10 FBX');
const webOutput = path.join(mobileRoot, 'assets/class10/three');
// Web renders with WebGL; Android draws every triangle as SVG (ProjectedDiagramModel), so it gets a lighter copy.
const BUDGET = { web: 8000, mobile: 3000 };
// Same overall size as the earlier three.js apparatus, so framing and lighting stay comparable.
const MODEL_SIZE = 3.5;
// The Android renderer paints triangles back to front by their centre's depth. A board's two huge top triangles can then
// paint over the paper lying on it, so for Android wide triangles are split until each one's centre follows its surface.
// Thin ones (rods, rails, rays) are left whole: their width, not their length, decides how they overlap.
const MOBILE_MAX_EDGE = .35, MOBILE_MIN_WIDTH = .12;

/** Halves triangles across their longest edge while that edge is longer than maxEdge and the triangle wider than minWidth. */
function splitWideTriangles(geometry, maxEdge, minWidth) {
  const source = (geometry.index ? geometry.toNonIndexed() : geometry).attributes.position;
  const pending = [];
  for (let i = 0; i < source.count; i += 3) pending.push([0, 1, 2].map(k => new THREE.Vector3().fromBufferAttribute(source, i + k)));
  const out = [], edge = new THREE.Vector3(), other = new THREE.Vector3();
  while (pending.length) {
    const triangle = pending.pop();
    const lengths = [0, 1, 2].map(k => triangle[k].distanceTo(triangle[(k + 1) % 3]));
    const longest = lengths.indexOf(Math.max(...lengths));
    const [a, b, c] = [triangle[longest], triangle[(longest + 1) % 3], triangle[(longest + 2) % 3]];
    const width = edge.subVectors(b, a).cross(other.subVectors(c, a)).length() / lengths[longest];
    if (lengths[longest] > maxEdge && width > minWidth) {
      const middle = a.clone().add(b).multiplyScalar(.5);
      pending.push([a, middle, c], [middle, b, c]);
    } else out.push(...a.toArray(), ...b.toArray(), ...c.toArray());
  }
  return mergeVertices(new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(out, 3)), 1e-5);
}

/** Material ranges of a multi-material mesh become child meshes, so each part simplifies without losing its material. */
function splitByMaterial(root) {
  const meshes = [];
  root.traverse(object => { if (object.isMesh) meshes.push(object); });
  for (const mesh of meshes) {
    const materials = [].concat(mesh.material);
    if (materials.length < 2 || !mesh.geometry.groups.length) continue;
    // Keep the node (and its name) in place for the procedure clip; it just stops drawing itself.
    const source = mesh.geometry.index ? mesh.geometry.toNonIndexed() : mesh.geometry;
    for (const { start, count, materialIndex } of mesh.geometry.groups) {
      const part = new THREE.BufferGeometry();
      // Group ranges count index entries, which match vertex positions once the geometry is non-indexed.
      for (const [name, attribute] of Object.entries(source.attributes))
        part.setAttribute(name, new THREE.BufferAttribute(attribute.array.slice(start * attribute.itemSize, (start + count) * attribute.itemSize), attribute.itemSize));
      mesh.add(new THREE.Mesh(part, materials[materialIndex] ?? materials[0]));
    }
    mesh.geometry = new THREE.BufferGeometry();
    mesh.material = materials[0];
  }
}

async function simplify(geometry, ratio) {
  const triangles = (geometry.index ? geometry.index.count : geometry.attributes.position.count) / 3;
  // Small parts (needles, pins, scale marks) are what make the apparatus readable; leave them whole.
  if (ratio >= 1 || triangles <= 60) return geometry;
  return new SimplifyModifier().modify(geometry, Math.floor(geometry.attributes.position.count * (1 - ratio)));
}

async function bake(number, target) {
  const root = loadFbx(path.join(fbxFolder, `Class 10 ${String(number).padStart(2, '0')}.fbx`));
  splitByMaterial(root);
  const meshes = [];
  root.traverse(object => { if (object.isMesh && object.geometry.attributes.position) meshes.push(object); });
  const total = meshes.reduce((sum, mesh) => sum + (mesh.geometry.index ? mesh.geometry.index.count : mesh.geometry.attributes.position.count) / 3, 0);
  const ratio = Math.min(1, BUDGET[target] / total);
  const bounds = new THREE.Box3().setFromObject(root);
  const sceneScale = MODEL_SIZE / Math.max(...bounds.getSize(new THREE.Vector3()).toArray());
  const materials = new Map();
  for (const mesh of meshes) {
    // Positions only: with no normals GLTFLoader turns on flat shading (and the Android renderer computes its own),
    // so triangles can share vertices. Texture coordinates and vertex colours are unused by the app's flat colours.
    for (const name of Object.keys(mesh.geometry.attributes)) if (name !== 'position') mesh.geometry.deleteAttribute(name);
    mesh.geometry = mergeVertices(mesh.geometry.index ? mesh.geometry.toNonIndexed() : mesh.geometry, 1e-5);
    mesh.geometry = await simplify(mesh.geometry, ratio);
    if (target === 'mobile') {
      const unit = sceneScale * mesh.matrixWorld.getMaxScaleOnAxis();
      mesh.geometry = splitWideTriangles(mesh.geometry, MOBILE_MAX_EDGE / unit, MOBILE_MIN_WIDTH / unit);
    }
    const source = [].concat(mesh.material)[0];
    if (!materials.has(source)) {
      const [r, g, b, alpha] = unityColor(source);
      materials.set(source, new THREE.MeshStandardMaterial({
        name: source.name, color: new THREE.Color().setRGB(r / 255, g / 255, b / 255, THREE.SRGBColorSpace),
        ...unitySurface(source), transparent: alpha < 1, opacity: alpha, depthWrite: alpha >= 1, side: THREE.DoubleSide,
      }));
    }
    mesh.material = materials.get(source);
  }
  // Centre and size the model; the procedure clip animates parts inside `root`, so the offset sits on wrappers.
  const offset = new THREE.Group(), scene = new THREE.Group();
  offset.position.copy(bounds.getCenter(new THREE.Vector3()).negate());
  offset.add(root);
  scene.add(offset);
  scene.name = root.name;
  scene.scale.setScalar(sceneScale);
  // Unity's front faces the other way along Z from the app's camera.
  scene.rotation.y = Math.PI;
  // Unity's exporter writes a key every frame; drop the ones that change nothing.
  for (const clip of root.animations) clip.optimize();
  const binary = Buffer.from(await new GLTFExporter().parseAsync(scene, { binary: true, animations: root.animations, trs: true, onlyVisible: true }));
  const triangles = meshes.reduce((sum, mesh) => sum + (mesh.geometry.index ? mesh.geometry.index.count : mesh.geometry.attributes.position.count) / 3, 0);
  console.log(`${target} experiment-${String(number).padStart(2, '0')}: ${Math.round(total)} -> ${Math.round(triangles)} triangles, ${Math.round(binary.length / 1024)}KB, ${root.animations.length} animation`);
  return binary;
}

mkdirSync(webOutput, { recursive: true });
const mobileEntries = [];
for (let number = 1; number <= 12; number++) {
  writeFileSync(path.join(webOutput, `experiment-${String(number).padStart(2, '0')}.glb`), await bake(number, 'web'));
  mobileEntries.push(`  ${100 + number}: '${(await bake(number, 'mobile')).toString('base64')}',`);
}
writeFileSync(path.join(mobileRoot, 'src/data/class10ModelBytes.native.js'),
  `// Generated by scripts/bake-class10-unity-models.mjs from the Unity Class 10 models.\nexport const class10ModelBytes = {\n${mobileEntries.join('\n')}\n};\n`);
if (unmatchedMaterials.size) console.log('no Unity material found (kept FBX colour):', [...unmatchedMaterials].join(', '));
