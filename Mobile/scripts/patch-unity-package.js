const fs = require('fs');
const path = require('path');

const unityGradle = path.join(__dirname, '..', 'node_modules', '@azesmway', 'react-native-unity', 'android', 'build.gradle');

if (fs.existsSync(unityGradle)) {
  let content = fs.readFileSync(unityGradle, 'utf8');
  if (content.includes('jcenter()')) {
    content = content.replace(/jcenter\(\)/g, '// jcenter() removed for Gradle 9 compatibility');
    fs.writeFileSync(unityGradle, content, 'utf8');
    console.log('[patch-unity-package] Successfully removed jcenter() from @azesmway/react-native-unity/android/build.gradle');
  } else {
    console.log('[patch-unity-package] jcenter() already absent from @azesmway/react-native-unity/android/build.gradle');
  }
} else {
  console.log('[patch-unity-package] @azesmway/react-native-unity build.gradle not found, skipping');
}

// On Windows the default .cxx path inside expo/node_modules/expo-modules-core
// makes a generated Prefab input reach MAX_PATH, so Ninja repeatedly regenerates
// build.ninja. AGP supports a shorter persistent native build staging directory.
const expoCoreGradleCandidates = [
  path.join(__dirname, '..', 'node_modules', 'expo', 'node_modules', 'expo-modules-core', 'android', 'build.gradle'),
  path.join(__dirname, '..', 'node_modules', 'expo-modules-core', 'android', 'build.gradle'),
];
const expoCoreGradle = expoCoreGradleCandidates.find((candidate) => fs.existsSync(candidate));
if (expoCoreGradle) {
  const content = fs.readFileSync(expoCoreGradle, 'utf8');
  const marker = '// phyxara: short native build staging path';
  if (!content.includes(marker)) {
    const anchor = '      path "CMakeLists.txt"';
    if (!content.includes(anchor)) throw new Error('Could not find Expo Modules Core CMake configuration');
    const patched = content.replace(anchor, `${anchor}\n      ${marker}\n      buildStagingDirectory "${'${rootProject.projectDir}'}/../.native-build/expo-modules-core"`);
    fs.writeFileSync(expoCoreGradle, patched, 'utf8');
    console.log('[patch-unity-package] Set a short CMake staging path for expo-modules-core');
  }
}
