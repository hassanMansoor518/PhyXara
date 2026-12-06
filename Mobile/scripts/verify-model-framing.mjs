// Static viewport regression for every bundled GLB; run from Mobile with Node 24.
import * as THREE from 'three';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { changeOrbitCameraDistance, fitPerspectiveCameraToBounds } from '../src/components/viewer/modelFraming.js';

const mobile = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const models = [
  'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
  ...Array.from({ length: 12 }, (_, i) => `assets/class10/three/experiment-${String(i + 1).padStart(2, '0')}.glb`),
];
const viewports = [[240, 320], [320, 260], [393, 320], [720, 480], [393, 740]];
let checked = 0;

for (const model of models) {
  const bytes = await readFile(path.join(mobile, model));
  if (bytes.toString('utf8', 0, 4) !== 'glTF') throw new Error(`${model}: invalid GLB`);
  const jsonLength = bytes.readUInt32LE(12);
  const gltf = JSON.parse(bytes.toString('utf8', 20, 20 + jsonLength));
  const bounds = new THREE.Box3().makeEmpty();
  const visit = (index, parentMatrix) => {
    const node = gltf.nodes[index];
    const local = node.matrix ? new THREE.Matrix4().fromArray(node.matrix) : new THREE.Matrix4().compose(
      new THREE.Vector3(...(node.translation || [0, 0, 0])),
      new THREE.Quaternion(...(node.rotation || [0, 0, 0, 1])),
      new THREE.Vector3(...(node.scale || [1, 1, 1])));
    const world = parentMatrix.clone().multiply(local);
    if (node.mesh !== undefined) for (const primitive of gltf.meshes[node.mesh].primitives) {
      const accessor = gltf.accessors[primitive.attributes.POSITION];
      if (accessor.min && accessor.max) {
        bounds.union(new THREE.Box3(new THREE.Vector3(...accessor.min), new THREE.Vector3(...accessor.max)).applyMatrix4(world));
      }
    }
    for (const child of node.children || []) visit(child, world);
  };
  const scene = gltf.scenes[gltf.scene || 0];
  for (const root of scene.nodes || []) visit(root, new THREE.Matrix4());
  if (bounds.isEmpty()) throw new Error(`${model}: empty geometry`);
  const center = bounds.getCenter(new THREE.Vector3());
  for (const [width, height] of viewports) {
    const camera = new THREE.PerspectiveCamera(45, width / height, 0.01, 100);
    camera.position.set(3, 3, 4.6);
    const distance = fitPerspectiveCameraToBounds(camera, null, bounds, { width, height });
    if (!Number.isFinite(distance) || distance <= 0) throw new Error(`${model}: invalid camera distance`);
    const controls = { object: camera, target: new THREE.Vector3(), minDistance: distance * 0.2,
      maxDistance: distance * 6, update() {} };
    if (!changeOrbitCameraDistance(controls, 1 / 1.25) || camera.position.length() >= distance) {
      throw new Error(`${model}: zoom in did not approach the model`);
    }
    if (!changeOrbitCameraDistance(controls, 1.25) || Math.abs(camera.position.length() - distance) > 1e-6) {
      throw new Error(`${model}: zoom out did not restore the camera`);
    }
    let maxX = 0, maxY = 0;
    for (const x of [bounds.min.x, bounds.max.x]) for (const y of [bounds.min.y, bounds.max.y]) for (const z of [bounds.min.z, bounds.max.z]) {
      const point = new THREE.Vector3(x, y, z).sub(center).project(camera);
      maxX = Math.max(maxX, Math.abs(point.x));
      maxY = Math.max(maxY, Math.abs(point.y));
    }
    if (maxX > 0.81 || maxY > 0.73 || Math.max(maxX, maxY) < 0.48) {
      throw new Error(`${model} ${width}x${height}: coverage ${maxX.toFixed(2)} x ${maxY.toFixed(2)}`);
    }
    checked++;
  }
}
console.log(`${checked} camera fits passed for ${models.length} GLBs across ${viewports.length} viewports`);
