// Native renderer: keep GL setup isolated from the browser bundle.
let Canvas = null;
let useFrame = () => {};
let OrbitControls = null;
let useGLTF = null;
let Center = null;

try {
  require('react-native-get-random-values');
  const fiber = require('@react-three/fiber/native');
  const drei = require('@react-three/drei/native');
  Canvas = fiber.Canvas;
  useFrame = fiber.useFrame;
  OrbitControls = drei.OrbitControls;
  useGLTF = drei.useGLTF;
  Center = drei.Center;
} catch (error) {
  console.warn('[ThreeDViewer] Native 3D renderer unavailable:', error?.message || error);
}

export { Canvas, useFrame, OrbitControls, useGLTF, Center };
