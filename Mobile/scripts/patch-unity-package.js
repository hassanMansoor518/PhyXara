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

const workletsCMakeLists = path.join(__dirname, '..', 'node_modules', 'react-native-worklets', 'android', 'CMakeLists.txt');
if (fs.existsSync(workletsCMakeLists)) {
  let content = fs.readFileSync(workletsCMakeLists, 'utf8');
  const oldLink = 'target_link_libraries(worklets android log ReactAndroid::reactnative';
  const newLink = 'target_link_libraries(worklets android log c++_shared ReactAndroid::reactnative';
  if (content.includes(oldLink)) {
    content = content.replace(oldLink, newLink);
    fs.writeFileSync(workletsCMakeLists, content, 'utf8');
    console.log('[patch-unity-package] Linked the Android C++ shared runtime for react-native-worklets');
  } else {
    console.log('[patch-unity-package] react-native-worklets C++ shared runtime link already present');
  }
} else {
  console.log('[patch-unity-package] react-native-worklets CMakeLists.txt not found, skipping');
}

const reanimatedCMakeLists = path.join(__dirname, '..', 'node_modules', 'react-native-reanimated', 'android', 'CMakeLists.txt');
if (fs.existsSync(reanimatedCMakeLists)) {
  let content = fs.readFileSync(reanimatedCMakeLists, 'utf8');
  const oldLink = 'target_link_libraries(\n  reanimated\n  log';
  const newLink = 'target_link_libraries(\n  reanimated\n  log\n  c++_shared';
  if (content.includes(oldLink)) {
    content = content.replace(oldLink, newLink);
    fs.writeFileSync(reanimatedCMakeLists, content, 'utf8');
    console.log('[patch-unity-package] Linked the Android C++ shared runtime for react-native-reanimated');
  } else {
    console.log('[patch-unity-package] react-native-reanimated C++ shared runtime link already present');
  }
} else {
  console.log('[patch-unity-package] react-native-reanimated CMakeLists.txt not found, skipping');
}

const expoModulesCoreMainCMakeCandidates = [
  path.join(__dirname, '..', 'node_modules', 'expo', 'node_modules', 'expo-modules-core', 'android', 'cmake', 'main.cmake'),
  path.join(__dirname, '..', 'node_modules', 'expo-modules-core', 'android', 'cmake', 'main.cmake'),
];
const expoModulesCoreMainCMake = expoModulesCoreMainCMakeCandidates.find((candidate) => fs.existsSync(candidate));
if (expoModulesCoreMainCMake) {
  let content = fs.readFileSync(expoModulesCoreMainCMake, 'utf8');
  const oldLink = '  ${LOG_LIB}\n  android';
  const newLink = '  ${LOG_LIB}\n  android\n  c++_shared';
  if (content.includes(oldLink)) {
    content = content.replace(oldLink, newLink);
    fs.writeFileSync(expoModulesCoreMainCMake, content, 'utf8');
    console.log('[patch-unity-package] Linked the Android C++ shared runtime for expo-modules-core');
  } else {
    console.log('[patch-unity-package] expo-modules-core C++ shared runtime link already present');
  }
} else {
  console.log('[patch-unity-package] expo-modules-core main.cmake not found, skipping');
}

const reactNativeApplicationCMake = path.join(__dirname, '..', 'node_modules', 'react-native', 'ReactAndroid', 'cmake-utils', 'ReactNative-application.cmake');
if (fs.existsSync(reactNativeApplicationCMake)) {
  let content = fs.readFileSync(reactNativeApplicationCMake, 'utf8');
  const oldAppLink = '        reactnative                         # prefab ready';
  const newAppLink = '        reactnative                         # prefab ready\n        c++_shared                         # Android C++ runtime';
  const oldCommonFlags = 'target_compile_options(common_flags INTERFACE ${folly_FLAGS})';
  const newCommonFlags = 'target_compile_options(common_flags INTERFACE ${folly_FLAGS})\ntarget_link_libraries(common_flags INTERFACE c++_shared)';
  let changed = false;
  if (content.includes(oldAppLink) && !content.includes('c++_shared                         # Android C++ runtime')) {
    content = content.replace(oldAppLink, newAppLink);
    changed = true;
  }
  if (content.includes(oldCommonFlags) && !content.includes('target_link_libraries(common_flags INTERFACE c++_shared')) {
    content = content.replace(oldCommonFlags, newCommonFlags);
    changed = true;
  }
  if (changed) {
    fs.writeFileSync(reactNativeApplicationCMake, content, 'utf8');
    console.log('[patch-unity-package] Linked the Android C++ shared runtime for app and codegen targets');
  } else {
    console.log('[patch-unity-package] app native C++ shared runtime link already present');
  }
} else {
  console.log('[patch-unity-package] ReactNative-application.cmake not found, skipping');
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
