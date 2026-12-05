import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { readFile, readdir } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../assets/class10/three');
const files = (await readdir(root)).filter(name => /^experiment-\d{2}\.glb$/.test(name)).sort();
if (files.length !== 12) throw Error(`Expected 12 models, found ${files.length}`);
let bytes = 0;
for (const file of files) {
  const binary = await readFile(path.join(root, file));
  const buffer = binary.buffer.slice(binary.byteOffset, binary.byteOffset + binary.byteLength);
  const gltf = await new GLTFLoader().parseAsync(buffer, '');
  let meshes = 0;
  gltf.scene.traverse(node => { if (node.isMesh) meshes++; });
  const bounds = new THREE.Box3().setFromObject(gltf.scene);
  const size = bounds.getSize(new THREE.Vector3());
  console.log(`${file}: ${meshes} meshes, ${gltf.animations.length} clip, ${gltf.animations[0]?.tracks.length || 0} track, ${binary.length} bytes`);
  if (meshes < 10 || gltf.animations.length !== 1 || gltf.animations[0].tracks.length < 1)
    throw Error(`${file}: geometry or animation missing`);
  if ([size.x,size.y,size.z].some(value => !Number.isFinite(value) || value <= 0 || value > 5))
    throw Error(`${file}: invalid bounds ${size.toArray()}`);
  bytes += binary.length;
}
console.log(`12 validated GLBs, ${(bytes / 1048576).toFixed(2)} MiB total`);
