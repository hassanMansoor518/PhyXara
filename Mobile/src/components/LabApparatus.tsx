import { memo, useMemo, useRef, useState } from 'react';
import { PanResponder, Pressable, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Defs, Line, LinearGradient, Polygon, Rect, Stop } from 'react-native-svg';
import { VernierViewerSvg } from './illustrations/VernierViewerSvg';
import { Box3, BoxGeometry, CylinderGeometry, Vector3 } from 'three';
import { toByteArray } from 'base64-js';
import { class9ApparatusMeshes } from '../data/class9ApparatusMeshes';

type Point = [number, number, number];
type Face = { vertices: Vector3[]; color: number[] }; // color: [r, g, b, alpha?]

// Unity Class 9 models, baked by scripts/build-class9-models.mjs.
function unityApparatus(model: string): Face[] | null {
  const mesh = class9ApparatusMeshes[model];
  if (!mesh) return null;
  const bytes = toByteArray(mesh.data);
  const values = new Int16Array(bytes.buffer, bytes.byteOffset, bytes.byteLength / 2);
  const faces: Face[] = [];
  for (let i = 0; i < values.length; i += 10) faces.push({
    color: mesh.colors[values[i + 9]],
    vertices: [0, 3, 6].map(offset => new Vector3(values[i + offset], values[i + offset + 1], values[i + offset + 2]).divideScalar(32767)),
  });
  return faces;
}

// Force table has no Unity model yet, so it stays built from primitives.
function forceTable(): Face[] {
  const faces: Face[] = [];
  const metal = [169, 192, 206], blue = [55, 164, 217], dark = [69, 87, 111];
  const wood = [179, 116, 67], gold = [242, 181, 60], red = [232, 88, 75];
  function add(geometry: BoxGeometry | CylinderGeometry, position: Point, color: number[], angle = 0) {
    geometry.rotateZ(angle).translate(...position);
    const vertices = geometry.getAttribute('position');
    const index = geometry.getIndex()!;
    for (let i = 0; i < index.count; i += 3) {
      faces.push({ color, vertices: [0, 1, 2].map(offset =>
        new Vector3().fromBufferAttribute(vertices, index.getX(i + offset))) });
    }
    geometry.dispose();
  }
  const rod = (radius: number, length: number, position: Point, color = metal, angle = 0) =>
    add(new CylinderGeometry(radius, radius, length, 20), position, color, angle);
  rod(1.1, .13, [0, .15, 0], wood);
  rod(.13, .85, [0, -.34, 0], dark);
  for (const x of [-.75, .75]) {
    rod(.023, .87, [x / 2, .27, 0], red, Math.PI / 2);
    rod(.16, .12, [x, .28, 0], metal);
    rod(.1, .34, [x, -.15, 0], gold);
  }
  add(new BoxGeometry(.19, .07, .85), [0, .25, .42], blue);
  return faces;
}

function apparatus(model: string): Face[] {
  const faces = unityApparatus(model) ?? (model === 'force-table' ? forceTable() : []);
  if (!faces.length) return faces;
  // Centre on the bounding box so drag-rotation pivots around the apparatus instead of swinging it out of frame.
  const bounds = new Box3().setFromPoints(faces.flatMap(face => face.vertices));
  const center = bounds.getCenter(new Vector3());
  const fit = 1.6 / Math.max(bounds.getSize(new Vector3()).length() / 2, .001);
  for (const face of faces) for (const vertex of face.vertices) vertex.sub(center).multiplyScalar(fit);
  return faces;
}

export const LabApparatus = memo(function LabApparatus({ model, compact = false, expanded = false, scene = false, compactHeight = 112 }: { model: string; compact?: boolean; expanded?: boolean; scene?: boolean; compactHeight?: number }) {
  const { width } = useWindowDimensions();
  const faces = useMemo(() => apparatus(model), [model]);
  const [angle, setAngle] = useState({ yaw: -.4, pitch: .28 });
  const start = useRef(angle);
  const [zoom, setZoom] = useState(1);
  const pan = PanResponder.create({
    onStartShouldSetPanResponder: () => true,
    onPanResponderGrant: () => { start.current = angle; },
    onPanResponderMove: (_, { dx, dy }) => setAngle({
      yaw: start.current.yaw + dx / 80,
      pitch: Math.max(-1.4, Math.min(1.4, start.current.pitch + dy / 100)),
    }),
  });
  const axisY = new Vector3(0, 1, 0), axisX = new Vector3(1, 0, 0);
  const light = new Vector3(-.4, .6, 1).normalize();
  const camera = new Vector3(0, 0, 4.6);
  const halfway = light.clone().add(new Vector3(0, 0, 1)).normalize();
  const projected = faces.map(({ vertices, color }) => {
    const points = vertices.map(vertex => vertex.clone().applyAxisAngle(axisY, angle.yaw).applyAxisAngle(axisX, angle.pitch));
    const normal = points[1].clone().sub(points[0]).cross(points[2].clone().sub(points[0])).normalize();
    const shade = .4 + .6 * Math.max(0, normal.dot(light));
    const highlight = 90 * Math.max(0, normal.dot(halfway)) ** 24;
    return {
      points: points.map(({ x, y, z }) => {
        const scale = 300 * zoom / (4.6 - z);
        return [150 + x * scale, 110 - y * scale];
      }),
      depth: points.reduce((sum, point) => sum + point.z, 0),
      // Perspective-correct back-face test; normal.z alone drops faces near the silhouette.
      visible: normal.dot(camera.clone().sub(points[0])) > 0,
      color: 'rgb(' + color.slice(0, 3).map(value => Math.min(255, Math.round(value * shade + highlight))).join(',') + ')',
      opacity: color[3] ?? 1,
    };
  }).filter(face => face.visible).sort((a, b) => a.depth - b.depth);
  let viewBox = '0 0 300 220';
  if (compact && projected.length) {
    const points = projected.flatMap(face => face.points);
    const xs = points.map(([x]) => x), ys = points.map(([, y]) => y);
    const left = Math.min(...xs), top = Math.min(...ys);
    const padding = 8;
    viewBox = [left - padding, top - padding, Math.max(...xs) - left + 2 * padding,
      Math.max(...ys) - top + 2 * padding].join(' ');
  }

  return (
    <View className={compact ? 'overflow-hidden' : 'rounded-2xl bg-[#0D2444] overflow-hidden'}>
      {scene && <Svg width="100%" height="100%" viewBox="0 0 360 282" preserveAspectRatio="none" pointerEvents="none" style={{ position: 'absolute', inset: 0 }}>
        <Defs><LinearGradient id="scene" x1="0%" y1="0%" x2="0%" y2="100%">
          <Stop offset="0%" stopColor="#222632" /><Stop offset="45%" stopColor="#373F54" /><Stop offset="100%" stopColor="#101F40" />
        </LinearGradient></Defs>
        <Rect width={360} height={282} fill="url(#scene)" />
        <Rect x={35} y={8} width={70} height={110} fill="#537394" opacity={.18} />
        <Rect x={193} y={8} width={114} height={110} fill="#577A9D" opacity={.18} />
        {Array.from({ length: 11 }, (_, index) => <Line key={index} x1={180} y1={102} x2={index * 66 - 150} y2={282} stroke="#4079BE" opacity={.48} />)}
        {[145, 163, 186, 218, 254, 280].map(y => <Line key={y} x1={0} y1={y} x2={360} y2={y} stroke="#4079BE" opacity={.48} />)}
      </Svg>}
      {scene && model === 'caliper' ? <View style={{ height: 282, justifyContent: 'center', transform: [{ rotate: '15deg' }] }}>
        <VernierViewerSvg width={Math.min(width, 430) - 32} height={236} baseYaw={-10} basePitch={11} interactive showLabels={false} />
      </View> : <View {...(compact ? {} : pan.panHandlers)} style={compact ? undefined : { touchAction: 'none' }}>
        <Svg width="100%" height={scene ? 282 : compact ? compactHeight : expanded ? 350 : 240} viewBox={viewBox} pointerEvents="none">
          {projected.map((face, i) => <Polygon key={i} points={face.points.map(point => point.join(',')).join(' ')} fill={face.color} fillOpacity={face.opacity} stroke={face.color} strokeOpacity={face.opacity} strokeWidth={.6} />)}
        </Svg>
      </View>}
      {!compact && !scene && <View className="gap-2 px-3 pb-3">
        <Text className="text-xs text-white">Drag to rotate the apparatus</Text>
        <View className="flex-row flex-wrap gap-x-4 gap-y-2">
        <Pressable accessibilityRole="button" accessibilityLabel="Zoom out" onPress={() => setZoom(value => Math.max(.6, value - .2))}>
          <Text className="font-bold text-white">− Zoom</Text>
        </Pressable>
        <Pressable accessibilityRole="button" accessibilityLabel="Zoom in" onPress={() => setZoom(value => Math.min(1.8, value + .2))}>
          <Text className="font-bold text-white">+ Zoom</Text>
        </Pressable>
        <Pressable accessibilityRole="button" onPress={() => { setAngle({ yaw: -.4, pitch: .28 }); setZoom(1); }}>
          <Text className="font-bold text-white">Reset</Text>
        </Pressable>
        <Pressable accessibilityRole="button" onPress={() => setAngle(value => ({ ...value, yaw: value.yaw + Math.PI / 4 }))}>
          <Text className="text-sm font-bold text-white">Rotate 45°</Text>
        </Pressable>
        </View>
      </View>}
    </View>
  );
});
