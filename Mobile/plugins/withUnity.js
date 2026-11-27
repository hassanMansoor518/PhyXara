// Local Expo config plugin: Android wiring for the exported Unity library that
// @azesmway/react-native-unity does not cover (it handles settings.gradle, flatDir, strings, gradle.properties).
const { withAndroidManifest, withAppBuildGradle, withGradleProperties, withDangerousMod, withProjectBuildGradle, AndroidConfig } = require('@expo/config-plugins');
const fs = require('fs');
const path = require('path');

const MIN_SDK = '29'; // Vuforia 11.4.4 requires Android 10 or newer.

// @reactvision/react-viro (xRMode "AR") already adds CAMERA, camera.ar and the ARCore meta-data;
// duplicates of the same <meta-data> break the manifest merge, so only add them when Viro is absent.
const hasViro = (config) => (config.plugins || []).some((p) => (Array.isArray(p) ? p[0] : p) === '@reactvision/react-viro');

const withArManifest = (config) =>
  hasViro(config) ? config : withAndroidManifest(config, (mod) => {
    const manifest = mod.modResults;
    AndroidConfig.Permissions.ensurePermissions(manifest, ['android.permission.CAMERA', 'android.permission.HIGH_SAMPLING_RATE_SENSORS']);

    const root = manifest.manifest;
    root['uses-feature'] = root['uses-feature'] || [];
    if (!root['uses-feature'].some((f) => f.$['android:name'] === 'android.hardware.camera.ar')) {
      root['uses-feature'].push({ $: { 'android:name': 'android.hardware.camera.ar', 'android:required': 'false' } });
    }

    const app = AndroidConfig.Manifest.getMainApplicationOrThrow(manifest);
    app['meta-data'] = app['meta-data'] || [];
    if (!app['meta-data'].some((m) => m.$['android:name'] === 'com.google.ar.core')) {
      app['meta-data'].push({ $: { 'android:name': 'com.google.ar.core', 'android:value': 'optional' } });
    }
    return mod;
  });

// unityLibrary (and the ARCore aars it bundles) declare allowBackup=false and ARCore "required". The app keeps
// allowBackup=true and ARCore optional, so the app manifest has to override both. This mod must run after Viro's,
// so withUnity is listed before @reactvision/react-viro in app.json (mods run in reverse registration order).
const withManifestConflictFix = (config) =>
  withAndroidManifest(config, (mod) => {
    const manifest = mod.modResults;
    manifest.manifest.$['xmlns:tools'] = 'http://schemas.android.com/tools';

    const app = AndroidConfig.Manifest.getMainApplicationOrThrow(manifest);
    const replace = new Set((app.$['tools:replace'] || '').split(',').filter(Boolean));
    replace.add('android:allowBackup');
    replace.add('android:enableOnBackInvokedCallback');
    app.$['tools:replace'] = [...replace].join(',');

    for (const meta of app['meta-data'] || []) {
      if (meta.$['android:name'] === 'com.google.ar.core') meta.$['tools:replace'] = 'android:value';
    }

    const root = manifest.manifest;
    root['uses-feature'] = root['uses-feature'] || [];
    for (const feat of root['uses-feature']) {
      if (feat.$['android:name'] === 'android.hardware.camera.ar' || feat.$['android:name'] === 'com.google.ar.core.depth') {
        feat.$['android:required'] = 'false';
        feat.$['tools:replace'] = 'android:required';
      }
    }
    return mod;
  });

const withMinSdk = (config) =>
  withGradleProperties(config, (mod) => {
    mod.modResults = mod.modResults.filter((p) => !(p.type === 'property' && p.key === 'android.minSdkVersion'));
    mod.modResults.push({ type: 'property', key: 'android.minSdkVersion', value: MIN_SDK });
    return mod;
  });

const withAbiAndPackaging = (config) =>
  withAppBuildGradle(config, (mod) => {
    let src = mod.modResults.contents;
    if (!src.includes('// unity: abiFilters')) {
      src = src.replace(
        /defaultConfig\s*\{/,
        `defaultConfig {\n        // unity: abiFilters (Unity export is ARM64 only)\n        ndk { abiFilters "arm64-v8a" }`
      );
    }
    if (!src.includes('// unity: packaging')) {
      src = src.replace(
        /android\s*\{/,
        `android {\n    // unity: packaging (Unity and Viro both ship ARCore/C++ runtime libs)\n    packagingOptions {\n        pickFirst '**/libc++_shared.so'\n        pickFirst '**/libarcore_sdk_c.so'\n        jniLibs { useLegacyPackaging = false }\n    }`
      );
    }
    // Unity 6000.0 requires NDK r27c; use the same NDK for the app so only one is needed.
    src = src.replace(/ndkVersion\s+rootProject\.ext\.ndkVersion/, 'ndkVersion "27.2.12479018"');
    // Vuforia's merged Unity manifest requires API 29; the Expo default is API 26.
    src = src.replace(/minSdkVersion\s+rootProject\.ext\.minSdkVersion/, `minSdkVersion ${MIN_SDK}`);
    mod.modResults.contents = src;
    return mod;
  });

// @azesmway/react-native-unity 1.1.1 still calls jcenter(), which Gradle 9 removed. Drop it on every prebuild.
const withLibraryGradle9Fix = (config) =>
  withDangerousMod(config, [
    'android',
    (mod) => {
      const file = path.join(mod.modRequest.projectRoot, 'node_modules', '@azesmway', 'react-native-unity', 'android', 'build.gradle');
      if (fs.existsSync(file)) {
        const src = fs.readFileSync(file, 'utf8');
        const fixed = src.replace(/^\s*jcenter\(\)\s*$/gm, '');
        if (fixed !== src) fs.writeFileSync(file, fixed);
      }
      const proguard = path.join(mod.modRequest.platformProjectRoot, 'app', 'proguard-rules.pro');
      const bridgeRule = '-keep class com.azesmwayreactnativeunity.ReactNativeUnityViewManager { public static void sendMessageToMobileApp(java.lang.String); }';
      if (fs.existsSync(proguard) && !fs.readFileSync(proguard, 'utf8').includes(bridgeRule)) {
        fs.appendFileSync(proguard, `\n# Called from Unity through AndroidJavaClass.\n${bridgeRule}\n`);
      }
      return mod;
    },
  ]);

// Expo's root plugin only sets ext.ndkVersion when it is absent, so every module (worklets, expo-modules, ...) uses r27c too.
const withRootNdk = (config) =>
  withProjectBuildGradle(config, (mod) => {
    let src = mod.modResults.contents;
    if (!src.includes('// unity: ndk')) {
      src = src.replace(
        'apply plugin: "expo-root-project"',
        '// unity: ndk\next.ndkVersion = "27.2.12479018"\napply plugin: "expo-root-project"'
      );
    }
    // Unity's ReflectionHelper scans ReactActivity's parent methods. Activity 1.13.0
    // adds a method with PictureInPictureUiState (API 31), which crashes that scan
    // on our supported Android 10 devices before Vuforia can initialize.
    if (!src.includes('// unity: AndroidX Activity compatibility')) {
      src += `\n// unity: AndroidX Activity compatibility (API 29-30)\nallprojects {\n  configurations.configureEach {\n    resolutionStrategy.force 'androidx.activity:activity:1.12.4', 'androidx.activity:activity-ktx:1.12.4', 'androidx.activity:activity-compose:1.12.4'\n  }\n}\n`;
    }
    mod.modResults.contents = src;
    return mod;
  });

// unityLibrary's build.gradle reads unity.* properties (NDK/SDK paths, abi, versions) that Unity writes into the
// export's gradle.properties. Copy them at prebuild so they always match the latest export on this machine.
// Also keep Gradle light: the IL2CPP + CMake steps are memory hungry and parallel runs exhaust the Windows paging file.
const withUnityGradleProperties = (config) =>
  withGradleProperties(config, (mod) => {
    const candidates = [
      path.join(mod.modRequest.projectRoot, 'unity', 'builds', 'android', 'gradle.properties'),
      path.join(mod.modRequest.projectRoot, '..', 'AR_MODE', 'Builds', 'android', 'gradle.properties'),
    ];
    const exported = candidates.find((p) => fs.existsSync(p));
    const wanted = new Map();
    if (exported) {
      for (const line of fs.readFileSync(exported, 'utf8').split('\n')) {
        const m = line.trim().match(/^(unity[A-Za-z.]*)=(.*)$/);
        if (m) wanted.set(m[1], m[2]);
      }
    } else {
      console.warn('[withUnity] unity/builds/android/gradle.properties not found: export Unity and run npm run unity:sync first');
    }
    const streaming = (wanted.get('unityStreamingAssets') || '').split(',').map((value) => value.trim()).filter(Boolean);
    wanted.set('unityStreamingAssets', [...new Set(['.unity3d', ...streaming])].join(', '));
    wanted.set('org.gradle.parallel', 'false');
    wanted.set('org.gradle.workers.max', '2');
    wanted.set('org.gradle.jvmargs', '-Xmx3g -XX:MaxMetaspaceSize=512m');
    wanted.set('reactNativeArchitectures', 'arm64-v8a');
    wanted.set('android.enableMinifyInReleaseBuilds', 'true');
    wanted.set('android.enableShrinkResourcesInReleaseBuilds', 'true');
    mod.modResults = mod.modResults.filter((p) => !(p.type === 'property' && wanted.has(p.key)));
    for (const [key, value] of wanted) mod.modResults.push({ type: 'property', key, value });
    return mod;
  });

// Mods run in reverse registration order: withArManifest (outermost) adds the ARCore entries first,
// then withManifestConflictFix (registered earlier) annotates them.
module.exports = (config) =>
  withArManifest(withUnityGradleProperties(withRootNdk(withLibraryGradle9Fix(withAbiAndPackaging(withMinSdk(withManifestConflictFix(config)))))));
