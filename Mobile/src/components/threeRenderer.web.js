// Browser renderer: Metro must not evaluate the React Native GL bindings here.
let Canvas = null;
let useFrame = () => {};
let useThree = () => ({});
let OrbitControls = null;
let useGLTF = null;
let Center = null;

try {
  const fiber = require('@react-three/fiber');
  const drei = require('@react-three/drei');
  Canvas = fiber.Canvas;
  useFrame = fiber.useFrame;
  useThree = fiber.useThree;
  OrbitControls = drei.OrbitControls;
  useGLTF = drei.useGLTF;
  Center = drei.Center;
} catch (error) {
  console.warn('[ThreeDViewer] Browser 3D renderer unavailable:', error?.message || error);
}

export { Canvas, useFrame, useThree, OrbitControls, useGLTF, Center };
