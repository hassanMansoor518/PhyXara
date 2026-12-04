import React, { memo, useMemo } from 'react';
import Svg, { Polygon } from 'react-native-svg';
import { BoxGeometry, CylinderGeometry, Vector3 } from 'three';

type Point = [number, number, number];
type Face = { vertices: Vector3[]; color: number[] };

export type Class9ApparatusKey =
  | 'inclined-plane'
  | 'free-fall'
  | 'limiting-friction'
  | 'rolling-friction'
  | 'principle-of-moments'
  | 'force-table'
  | 'simple-pendulum'
  | 'helical-spring'
  | 'archimedes-principle'
  | 'syringe-density'
  | 'calorimeter'
  | 'heating-curve';

function buildApparatusFaces(model: Class9ApparatusKey): Face[] {
  const faces: Face[] = [];
  const metal = [176, 198, 214];
  const blue = [56, 168, 224];
  const water = [34, 139, 208];
  const dark = [52, 68, 92];
  const wood = [179, 116, 67];
  const gold = [242, 181, 60];
  const red = [232, 88, 75];
  const white = [238, 244, 252];

  function add(geometry: BoxGeometry | CylinderGeometry, position: Point, color: number[], angle = 0) {
    geometry.rotateZ(angle).translate(...position);
    const vertices = geometry.getAttribute('position');
    const index = geometry.getIndex()!;
    for (let i = 0; i < index.count; i += 3) {
      faces.push({
        color,
        vertices: [0, 1, 2].map((offset) =>
          new Vector3().fromBufferAttribute(vertices, index.getX(i + offset))
        ),
      });
    }
    geometry.dispose();
  }

  const box = (size: Point, position: Point, color = metal, angle = 0) =>
    add(new BoxGeometry(...size), position, color, angle);
  const rod = (radius: number, length: number, position: Point, color = metal, angle = 0) =>
    add(new CylinderGeometry(radius, radius, length, 14), position, color, angle);
  const stand = () => {
    box([1.35, 0.14, 0.86], [-0.4, -0.9, 0], dark);
    rod(0.05, 1.8, [-0.85, 0.05, 0], metal);
    rod(0.045, 1.2, [-0.3, 0.87, 0], metal, Math.PI / 2);
  };

  switch (model) {
    case 'inclined-plane':
      box([2.7, 0.16, 0.92], [0, -0.6, 0], wood);
      box([0.38, 0.58, 0.62], [-1.05, -0.23, 0], wood);
      box([2.7, 0.09, 0.6], [0, -0.06, 0], dark, -0.23);
      box([2.7, 0.12, 0.06], [0, 0, -0.3], metal, -0.23);
      rod(0.16, 0.23, [-0.56, 0.24, 0], gold, Math.PI / 2);
      break;

    case 'free-fall':
      // Pulley board (reference-4)
      box([1.45, 0.16, 0.85], [-0.15, -0.92, 0], dark);
      box([0.82, 1.85, 0.14], [-0.45, 0.04, -0.14], wood);
      box([0.75, 0.1, 0.1], [0.22, 0.66, -0.08], wood);
      box([0.12, 1.55, 0.08], [-0.58, 0.06, 0.02], dark, 0.07);
      rod(0.11, 0.08, [-0.62, 0.72, 0.06], gold, Math.PI / 2);
      rod(0.13, 0.09, [0.58, 0.66, 0.0], metal, Math.PI / 2);
      rod(0.11, 0.1, [-0.57, 0.05, 0.08], gold, Math.PI / 2);
      rod(0.015, 1.05, [0.06, 0.16, 0.02], white, -0.78);
      rod(0.015, 1.05, [0.64, 0.12, 0.0], white);
      box([0.24, 0.24, 0.22], [0.64, -0.45, 0], gold);
      break;

    case 'limiting-friction':
    case 'rolling-friction':
      // Table + legs + pulley + pan (reference-5)
      box([2.6, 0.14, 0.92], [-0.15, -0.22, 0], wood);
      box([0.14, 0.72, 0.14], [-1.25, -0.64, 0.3], wood);
      box([0.14, 0.72, 0.14], [-1.25, -0.64, -0.3], wood);
      box([0.14, 0.72, 0.14], [0.95, -0.64, 0.3], wood);
      box([0.14, 0.72, 0.14], [0.95, -0.64, -0.3], wood);
      if (model === 'limiting-friction') {
        box([0.62, 0.36, 0.52], [-0.55, 0.03, 0], dark);
        box([0.26, 0.16, 0.24], [-0.55, 0.29, 0], gold);
      } else {
        rod(0.24, 0.54, [-0.55, 0.09, 0], blue, Math.PI / 2);
      }
      rod(0.015, 1.38, [0.46, 0.05, 0], white, Math.PI / 2);
      rod(0.17, 0.1, [1.18, -0.14, 0], metal, Math.PI / 2);
      rod(0.015, 0.58, [1.3, -0.44, 0], white);
      rod(0.24, 0.06, [1.3, -0.75, 0], metal);
      box([0.16, 0.14, 0.16], [1.3, -0.65, 0], gold);
      break;

    case 'principle-of-moments':
      box([2.9, 0.12, 0.31], [0, 0.23, 0], wood);
      box([0.52, 0.52, 0.4], [0, -0.14, 0], dark, Math.PI / 4);
      for (const [x, length] of [
        [-0.93, 0.34],
        [0.62, 0.5],
      ]) {
        rod(0.018, length, [x, 0.16 - length / 2, 0], white);
        box([0.23, 0.25, 0.22], [x, 0.05 - length, 0], gold);
      }
      break;

    case 'force-table':
      rod(1.1, 0.13, [0, 0.15, 0], wood);
      rod(0.13, 0.85, [0, -0.34, 0], dark);
      for (const x of [-0.75, 0.75]) {
        rod(0.023, 0.87, [x / 2, 0.27, 0], red, Math.PI / 2);
        rod(0.16, 0.12, [x, 0.28, 0], metal);
        rod(0.1, 0.34, [x, -0.15, 0], gold);
      }
      box([0.19, 0.07, 0.85], [0, 0.25, 0.42], blue);
      break;

    case 'simple-pendulum':
      stand();
      rod(0.02, 1.2, [0.2, 0.26, 0], dark, 0.24);
      rod(0.19, 0.24, [0.34, -0.45, 0], gold);
      break;

    case 'helical-spring':
      stand();
      for (let i = 0; i < 72; i++) {
        const angle = (i * Math.PI) / 6;
        box(
          [0.09, 0.046, 0.07],
          [0.16 + 0.15 * Math.cos(angle), 0.78 - i * 0.013, 0.15 * Math.sin(angle)],
          blue
        );
      }
      rod(0.16, 0.23, [0.16, -0.31, 0], gold);
      box([0.18, 1.48, 0.075], [0.52, 0.04, -0.15], wood);
      break;

    case 'archimedes-principle':
      // Spring dial, submerged block, overflow beaker & catch cup (reference-10)
      rod(0.28, 0.12, [-0.2, 0.78, 0], metal, Math.PI / 2);
      rod(0.21, 0.14, [-0.2, 0.78, 0.02], white, Math.PI / 2);
      rod(0.025, 0.5, [-0.2, 0.28, 0], metal);
      box([0.24, 0.26, 0.24], [-0.2, -0.02, 0], gold);
      rod(0.46, 0.68, [-0.2, -0.58, 0], blue);
      rod(0.39, 0.44, [-0.2, -0.66, 0.02], water);
      rod(0.04, 0.3, [0.34, -0.45, 0], blue, -1.2);
      rod(0.24, 0.28, [0.72, -0.78, 0], blue);
      break;

    case 'syringe-density':
      // 5 mL syringe (reference-11)
      rod(0.28, 1.35, [0.05, 0.03, 0], blue, Math.PI / 2);
      rod(0.23, 0.85, [0.22, 0.03, 0.01], water, Math.PI / 2);
      rod(0.24, 0.14, [-0.25, 0.03, 0.01], dark, Math.PI / 2);
      rod(0.11, 0.9, [-0.75, 0.03, 0], white, Math.PI / 2);
      box([0.08, 0.72, 0.36], [-0.62, 0.03, 0], metal);
      box([0.08, 0.56, 0.3], [-1.22, 0.03, 0], metal);
      rod(0.07, 0.26, [0.85, 0.03, 0], white, Math.PI / 2);
      for (let i = 0; i < 9; i++) {
        box([0.018, 0.09, 0.03], [-0.4 + i * 0.12, 0.14, 0.26], dark);
      }
      break;

    case 'calorimeter':
      // Hypsometer + screen + calorimeter cup (reference-12)
      box([0.55, 0.08, 0.55], [-0.78, -0.82, 0], dark);
      rod(0.1, 0.16, [-0.78, -0.68, 0], gold);
      rod(0.36, 0.85, [-0.78, -0.18, 0], blue);
      rod(0.28, 0.25, [-0.78, -0.42, 0.02], water);
      rod(0.035, 0.9, [-0.78, 0.35, 0.05], red);
      box([0.1, 1.35, 0.9], [-0.15, -0.18, 0], wood);
      rod(0.42, 0.62, [0.58, -0.52, 0], metal);
      rod(0.35, 0.38, [0.58, -0.58, 0.02], water);
      rod(0.4, 0.06, [0.58, -0.19, 0], dark);
      rod(0.035, 0.82, [0.52, 0.05, 0.05], red);
      box([0.2, 0.18, 0.2], [0.68, -0.6, 0.04], gold);
      break;

    case 'heating-curve':
      // Beaker + ice + thermometer + burner (reference-13)
      box([1.3, 0.14, 1.0], [0, -0.78, 0], dark);
      rod(0.14, 0.18, [0, -0.6, 0], gold);
      rod(0.54, 0.78, [0, -0.14, 0], blue);
      rod(0.46, 0.55, [0, -0.22, 0.02], water);
      for (const x of [-0.22, 0.06]) {
        box([0.22, 0.2, 0.22], [x, 0.08, 0.06], white);
      }
      rod(0.045, 1.15, [0.24, 0.22, 0.06], red, 0.1);
      break;
  }

  return faces;
}

export const Class9ApparatusSvg = memo(function Class9ApparatusSvg({
  model,
  width = 290,
  height = 230,
  yaw = -0.4,
  pitch = 0.28,
}: {
  model: Class9ApparatusKey;
  width?: number;
  height?: number;
  yaw?: number;
  pitch?: number;
}) {
  const faces = useMemo(() => buildApparatusFaces(model), [model]);
  const axisY = new Vector3(0, 1, 0);
  const axisX = new Vector3(1, 0, 0);
  const light = new Vector3(-0.4, 0.6, 1).normalize();
  const yawRad = (yaw * Math.PI) / 180 - 0.4;
  const pitchRad = Math.max(-1.2, Math.min(1.2, (pitch * Math.PI) / 180 + 0.28));

  const projected = faces
    .map(({ vertices, color }) => {
      const points = vertices.map((vertex) =>
        vertex.clone().applyAxisAngle(axisY, yawRad).applyAxisAngle(axisX, pitchRad)
      );
      const normal = points[1]
        .clone()
        .sub(points[0])
        .cross(points[2].clone().sub(points[0]))
        .normalize();
      const shade = 0.52 + 0.48 * Math.max(0, normal.dot(light));
      return {
        points: points.map(({ x, y, z }) => {
          const scale = 280 / (4.6 - z);
          return [150 + x * scale, 115 - y * scale];
        }),
        depth: points.reduce((sum, point) => sum + point.z, 0),
        visible: normal.z > 0,
        color: 'rgb(' + color.map((value) => Math.round(value * shade)).join(',') + ')',
      };
    })
    .filter((face) => face.visible)
    .sort((a, b) => a.depth - b.depth);

  return (
    <Svg width={width} height={height} viewBox="0 0 300 220" pointerEvents="none">
      {projected.map((face, i) => (
        <Polygon
          key={i}
          points={face.points.map((point) => point.join(',')).join(' ')}
          fill={face.color}
          stroke={face.color}
          strokeWidth={0.6}
        />
      ))}
    </Svg>
  );
});
