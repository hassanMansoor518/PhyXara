import { Euler, Vector3 } from 'three';

/** Fit a centered model inside the perspective viewport without clipping its corners. */
export function fitPerspectiveCameraToBounds(camera, controls, bounds, {
  width,
  height,
  scale = 1,
  rotation = [0, 0, 0],
  position = [0, 0, 0],
  horizontalFill = 0.78,
  verticalFill = 0.70,
} = {}) {
  if (!camera?.isPerspectiveCamera || !bounds || bounds.isEmpty()) return null;

  const target = new Vector3(...position);
  const center = bounds.getCenter(new Vector3());
  const { min, max } = bounds;
  const euler = new Euler(...rotation);
  camera.lookAt(target);
  camera.updateMatrixWorld();
  const right = new Vector3(1, 0, 0).applyQuaternion(camera.quaternion);
  const up = new Vector3(0, 1, 0).applyQuaternion(camera.quaternion);
  const forward = new Vector3(0, 0, -1).applyQuaternion(camera.quaternion);
  const verticalTangent = Math.tan((camera.fov * Math.PI / 180) / 2);
  const horizontalTangent = verticalTangent * Math.max(width, 1) / Math.max(height, 1);
  let distance = 0;
  let farthestCorner = 0;

  for (const x of [min.x, max.x]) for (const y of [min.y, max.y]) for (const z of [min.z, max.z]) {
    const corner = new Vector3(x, y, z).sub(center).multiplyScalar(scale).applyEuler(euler);
    const depth = corner.dot(forward);
    farthestCorner = Math.max(farthestCorner, corner.length());
    distance = Math.max(distance,
      Math.abs(corner.dot(right)) / (horizontalTangent * horizontalFill) + depth,
      Math.abs(corner.dot(up)) / (verticalTangent * verticalFill) + depth);
  }

  distance = Math.max(distance * 1.04, farthestCorner * 1.2, 0.1);
  camera.position.copy(target).addScaledVector(forward, -distance);
  camera.near = Math.max(0.01, (distance - farthestCorner) / 20);
  camera.far = Math.max(100, distance + farthestCorner * 8);
  camera.updateProjectionMatrix();
  camera.lookAt(target);
  camera.updateMatrixWorld();
  if (controls) {
    controls.target.copy(target);
    controls.minDistance = Math.max(0.05, distance * 0.2);
    controls.maxDistance = Math.max(distance * 6, controls.minDistance + 1);
    controls.update();
    controls.saveState?.();
  }
  return distance;
}

/** Move an OrbitControls camera toward or away from its target. */
export function changeOrbitCameraDistance(controls, factor) {
  if (!controls?.object?.position || !controls?.target || !Number.isFinite(factor) || factor <= 0) return false;
  const offset = controls.object.position.clone().sub(controls.target);
  const currentDistance = offset.length();
  if (currentDistance <= 0) return false;
  const minimum = Math.max(controls.minDistance || 0, 0.01);
  const maximum = Math.max(controls.maxDistance || Infinity, minimum);
  const nextDistance = Math.min(maximum, Math.max(minimum, currentDistance * factor));
  controls.object.position.copy(controls.target).addScaledVector(offset, nextDistance / currentDistance);
  controls.update();
  return true;
}
