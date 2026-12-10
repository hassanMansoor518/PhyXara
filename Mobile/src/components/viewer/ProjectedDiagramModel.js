import React, { useMemo } from 'react';
import Svg, { Path } from 'react-native-svg';
import { AnimationMixer, Box3, Euler, MathUtils, Vector3 } from 'three';

// A software view of the same mesh for phones that cannot initialize Expo GL.
function collectGeometry(scene) {
  const bounds = new Box3().setFromObject(scene);
  const center = bounds.getCenter(new Vector3());
  const radius = Math.max(bounds.getSize(new Vector3()).length() / 2, 0.001);
  const meshes = [];
  scene.traverse(mesh => {
    if (!mesh.isMesh || !mesh.geometry.attributes.position) return;
    const geometry = mesh.geometry;
    const index = geometry.index;
    const attribute = geometry.attributes.position;
    const positions = Array.from({ length: attribute.count }, (_, i) =>
      new Vector3().fromBufferAttribute(attribute, i).applyMatrix4(mesh.matrixWorld)
        .sub(center).multiplyScalar(1 / radius));
    const materials = Array.isArray(mesh.material) ? mesh.material : [mesh.material];
    const groups = Array.isArray(mesh.material)
      ? geometry.groups : [{ start: 0, count: index?.count ?? attribute.count, materialIndex: 0 }];
    const triangles = [];
    for (const { start, count, materialIndex } of groups) {
      const color = materials[materialIndex]?.color;
      const colors = Array.from({ length: 6 }, (_, i) =>
        color ? '#' + color.clone().multiplyScalar(.48 + i * .102).getHexString() : '#94A3B8');
      for (let i = start; i + 2 < start + count; i += 3) {
        triangles.push({
          a: index ? index.getX(i) : i,
          b: index ? index.getX(i + 1) : i + 1,
          c: index ? index.getX(i + 2) : i + 2,
          colors,
        });
      }
    }
    meshes.push({ positions, triangles });
  });
  return meshes;
}

function project(meshes, yaw, pitch) {
  const rotation = new Euler(
    MathUtils.degToRad(18 + pitch),
    MathUtils.degToRad(-28 + yaw),
    0,
    'XYZ',
  );
  // Batch triangles by color within depth bands to keep the native SVG tree small.
  const bands = Array.from({ length: 32 }, () => new Map());
  const edge = new Vector3();
  const normal = new Vector3();
  const light = new Vector3(-.35, .45, 1).normalize();
  for (const { positions, triangles } of meshes) {
    const vertices = positions.map(position => {
      const v = position.clone().applyEuler(rotation);
      const scale = 740 / (3.8 - v.z);
      return { v, x: Math.round(240 + v.x * scale), y: Math.round(240 - v.y * scale) };
    });
    for (const { a, b, c, colors } of triangles) {
      const first = vertices[a], second = vertices[b], third = vertices[c];
      normal.subVectors(second.v, first.v).cross(edge.subVectors(third.v, first.v));
      if (normal.dot(first.v) - 3.8 * normal.z >= 0) continue;
      const shade = Math.round(5 * Math.max(0, normal.normalize().dot(light)));
      const color = colors[shade];
      const depth = (first.v.z + second.v.z + third.v.z) / 3;
      const band = bands[MathUtils.clamp(Math.floor((depth + 1) * 16), 0, 31)];
      const path = `M${first.x} ${first.y}L${second.x} ${second.y} ${third.x} ${third.y}Z`;
      band.set(color, (band.get(color) || '') + path);
    }
  }
  return bands.flatMap(band => [...band].map(([color, path]) => ({ color, path })));
}

export const ProjectedDiagramModel = React.memo(function ProjectedDiagramModel({ scene, clip, progress, yaw, pitch, width, height }) {
  const animation = useMemo(() => {
    const model = scene.clone();
    const mixer = clip ? new AnimationMixer(model) : null;
    mixer?.clipAction(clip).play();
    return { model, mixer };
  }, [scene, clip]);
  // The mobile projection only needs a new pose ten times per second.
  const time = Math.min(Math.floor((progress || 0) * (clip?.duration || 0) * 10) / 10, (clip?.duration || 0) * .999);
  const meshes = useMemo(() => {
    animation.mixer?.setTime(time);
    return collectGeometry(animation.model);
  }, [animation, time]);
  const paths = useMemo(() => project(meshes, yaw, pitch), [meshes, yaw, pitch]);
  return (
    <Svg width={width} height={height} viewBox="0 0 480 480" accessibilityLabel="Interactive 3D apparatus">
      {paths.map(({ color, path }, index) => (
        <Path key={index} fill={color} d={path} />
      ))}
    </Svg>
  );
});
