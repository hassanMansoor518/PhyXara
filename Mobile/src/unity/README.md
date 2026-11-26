# Unity Vuforia integration

RN hosts the Unity player via `@azesmway/react-native-unity`. Android only.

The AR tab opens the Vuforia scene `Assets/Scenes/PhyXaraMobile.unity` from the sibling `AR mode class 9` project. This scene contains 25 book targets and their models: 13 for Class 9 and 12 for Class 10. `RNBridge` activates only the target corresponding to the selected diagram and pauses Vuforia when the app closes AR or enters the background. At present, the detail-screen catalog maps `micrometer` to `referencematerial_2` and `vernier` to `referencematerial_1`. Other catalog entries need an actual target/model association before their AR tab can launch; Unity reports `no_image_target` for them.

`PhyXara > Prepare Mobile AR Scene` regenerates this scene from the saved `SampleScene`. The Android exporter also runs this step. Preview mode keeps the existing prefab registry.

`PhyXara > Build Class 10 Book Experiments` adds or rebuilds the Class 10 apparatus in both scenes, preserving Class 9. Each new model has a tap-to-start procedure, the floating reveal, and the shared Label button. Book/page mappings and calibration notes are in `docs/class-10/README.md` at the workspace root.

```
Scanner capture/gallery -> detection -> diagram detail -> AR tab -> UnityBridge.open('ar', exp) -> /unity (UnityHostScreen) -> Vuforia image tracking
back / hardware back -> {"type":"stop"} -> router.back()
```

Files: `UnityBridge.ts` (singleton wrapper), `useUnityBridge.ts`, `UnityHostScreen.tsx`, `DiagramMatcher.ts`, `config.ts`, `types.ts`.
Route: `app/unity.tsx`. Hooked in `src/screens/ScannerScreen.tsx`.

## Config (env, no secrets in the app)

| Var | Default | |
|---|---|---|
| `EXPO_PUBLIC_UNITY_ENABLED` | `true` | `false` restores the old scanner behaviour |
| `EXPO_PUBLIC_UNITY_DEFAULT_EXPERIMENT` | `exp3_micrometer` | experiment opened by the scan action |
| `EXPO_PUBLIC_DIAGRAM_MATCHER` | `mock` in dev, `remote` otherwise | `mock` is ignored in release builds |
| `EXPO_PUBLIC_DIAGRAM_MATCH_URL` | – | endpoint for `RemoteMatcher` |
| `EXPO_PUBLIC_DIAGRAM_MIN_CONFIDENCE` | `0.6` | below this the upload is "not recognized" |

## Matching backend contract (you provide it)

```
POST $EXPO_PUBLIC_DIAGRAM_MATCH_URL
Content-Type: multipart/form-data
  image: <jpeg file>

200 application/json
{ "experimentId": "exp3_micrometer", "confidence": 0.93 }
```

Anything else (non-200, malformed body, confidence below the threshold) is treated as "not recognized".
Authentication, if any, must be handled by your backend/proxy (or a short-lived token you add to `RemoteMatcher`); the app ships no API key.
The AR scanner recognizes all 25 configured book images locally with Vuforia. Gallery uploads use the separate matcher contract above; the new Class 10 apparatus are registered for live book scanning.

## Message contract (v1)

RN -> Unity: `open {mode: ar|preview, experimentId}`, `playAnimation`, `stopAnimation`, `startPractical`, `resetPractical`, `setLanguage {lang: en|ur}`, `stop`.
Unity -> RN: `ready`, `tracking {state: found|lost, experimentId}`, `state {name: initializing|scanning|...}`, `readout {msr, csr, totalMm}`, `error {code, message}`.
All carry `"v":1`. `UnityBridge.send()` adds `v`. Vuforia error codes include `no_image_target`, `vuforia_configuration`, `vuforia_license`, `vuforia_initialization`, `vuforia_device_unsupported`, `camera_denied`, and `camera_unavailable`.

## Rebuild after a Unity change

1. Unity: `PhyXara > Export Android (release)` (Editor open) or batch mode, Editor closed:
   ```
   "<Unity Editor>\Unity.exe" -batchmode -quit -projectPath "<repo>\AR mode class 9" -executeMethod ExportAndroid.Export -logFile export.log
   ```
   (add `-dev` for a development build). Output: `AR mode class 9/Builds/android`.
2. `cd Mobile && npm run unity:sync`
3. `npx expo prebuild --platform android --clean` (regenerates `android/`, applies the Unity config plugins)
4. `cd android && gradlew assembleDebug` (or `npx expo run:android`)

Needs a dev build; Expo Go cannot host Unity.

For a connected Android phone, run `npm run android -- --device` after exporting and syncing. Configure your Vuforia App License Key locally in Unity before exporting. The checked-in `Assets/Resources/VuforiaConfiguration.asset` has an empty key; obtain one in the Vuforia Developer Portal and enter it in Unity's Vuforia Configuration. Do not commit the key.

## Unity requirements on this machine

Use Unity 6000.0.84f1 with Android Build Support, JDK 17, Android SDK platform 36 and NDK r27c (27.2.12479018). The export uses ARM64, OpenGL ES 3 and Android API 29 or newer. Vuforia image tracking does not require an ARCore-certified phone. The ARCore package remains in this project for legacy ARFoundation content and is kept optional in the Android manifest. The Expo plugin reads the Unity export's Gradle properties from the copied library after `npm run unity:sync`.
