# PhyXara

PhyXara is a physics learning app for Class 9 and Class 10 students studying the Sindh Textbook Board curriculum. It connects textbook diagrams and practical exercises with interactive 3D apparatus, camera-based augmented reality (AR), and guided practice.

## What students can do

- **Scan a textbook diagram** with the camera or select a saved image. A recognized diagram opens its detail page, where students can read the explanation and explore a model where one is available.
- **Explore practicals** in a library covering 16 Class 9 and 12 Class 10 experiments. Practical pages bring together apparatus, procedures, formulas, observations, and practice questions.
- **Inspect and animate 3D models.** The Class 10 models cover topics such as light refraction, telescopes, and resistors in parallel. Android uses lower-detail geometry for those models to reduce rendering work on phones.
- **Open AR View** from a supported diagram on Android. The camera opens in Unity and Vuforia places the apparatus over the matching printed reference image.
- **Get study help** with the AI tutor and track progress, bookmarks, and quiz attempts under a Clerk account. Some learning activity is queued locally when the server is unavailable.

## How the project fits together

```mermaid
flowchart LR
    A[Expo app] -->|Camera or gallery image| B[Node.js recognition API]
    B -->|Diagram ID| C[Diagram detail and 3D viewer]
    C -->|AR View on Android| D[Unity and Vuforia]
    A -->|Sign-in| E[Clerk]
    A -->|Tutor and learning activity| F[Node.js learning API]
    B --> G[Gemini]
    F -->|Tutor responses| G
    F -->|Learning data| H[SQLite or PostgreSQL]
```

The scanner uses the recognition service to identify a photo and choose the detail page. Unity runs a separate live tracking session after the student taps **AR View**. The student points the camera at the same diagram again so Vuforia can lock onto the trained image target.

| Location | What lives there |
| --- | --- |
| [`Mobile/app/`](Mobile/app/) | Expo Router screens and navigation |
| [`Mobile/src/`](Mobile/src/) | Scanner, viewer, learning features, and the React Native bridge to Unity |
| [`Mobile/assets/`](Mobile/assets/) | App artwork, textbook references, and bundled 3D assets |
| [`Mobile/server/`](Mobile/server/) | Diagram recognition, AI tutor, and learning APIs |
| [`AR mode class 9/`](AR%20mode%20class%209/) | Unity project for both classes, including Vuforia targets and AR scenes |
| [`docs/`](docs/) | Architecture, curriculum mappings, and validation notes |

## Run locally on web

Prerequisites: **Node.js 24 or later**, npm, Git, and a Clerk publishable key. The app uses Expo SDK 57 with React Native and Expo Router.

```powershell
git clone https://github.com/hassanMansoor518/PhyXara.git
cd PhyXara\Mobile
npm ci
Copy-Item .env.example .env
```

Edit `Mobile/.env` and set the following values. Keep server credentials local and use only client-safe configuration in variables prefixed with `EXPO_PUBLIC_`.

| Variable | Purpose |
| --- | --- |
| `EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY` | Clerk publishable key for app sign-in. |
| `EXPO_PUBLIC_DIAGRAM_MATCH_URL` | Full recognition URL, for example `http://localhost:5001/api/recognize-diagram`. |
| `EXPO_PUBLIC_LEARNING_API_URL` | Learning API origin, for example `http://localhost:5001`. Omit `/api/v1` because the app appends it. |
| `GEMINI_API_KEY` | Server-only key for live diagram recognition and AI tutoring. |
| `CLERK_ISSUER` | Optional server setting. Use the issuer of the same Clerk instance as the app when configuring it explicitly. |
| `DATABASE_URL` | Optional PostgreSQL connection string. The local server uses SQLite when this is unset. |

From `Mobile`, run these commands in separate terminals:

```powershell
npm run server
```

```powershell
npm run web
```

Open [the web app](http://localhost:8081). The API runs on port `5001` by default. Check [recognition health](http://localhost:5001/api/health) and [learning storage health](http://localhost:5001/api/v1/health). For a physical phone, use a backend address reachable from the phone. For a distributed APK, configure the hosted HTTPS API before building.

## Build an Android APK with Unity AR

The Android build targets **ARM64** and **Android 10 (API 29) or later**. Install Android Studio and the Android toolchain, including JDK 17, Android SDK platform 36, and NDK r27c (`27.2.12479018`). Use Unity **6000.0.84f1** with Android Build Support and Vuforia Engine **11.4.4**.

1. Before opening Unity, place `com.ptc.vuforia.engine-11.4.4.tgz` in `AR mode class 9/Packages/`. Configure your own Vuforia license locally. See the [Unity setup](AR%20mode%20class%209/README.md) for the SDK download and webcam testing steps.
2. In Unity, run **PhyXara → Export Android (release)**. The export goes to `AR mode class 9/Builds/android/`.
3. From `Mobile`, sync the Unity export and generate the Android project if `android/` does not exist.

   ```powershell
   npm run unity:sync
   npx expo prebuild --platform android --no-install
   ```

4. From `Mobile`, build the standalone APK.

   ```powershell
   cd android
   $env:NODE_ENV = 'production'
   .\gradlew.bat :app:assembleRelease -PreactNativeArchitectures=arm64-v8a
   ```

The APK is written to `Mobile/android/app/build/outputs/apk/release/app-release.apk`. It bundles the app code and can launch without Metro. Use the Unity-enabled build on a physical phone to test the camera and tracking. Expo Go cannot load the embedded Unity player. The browser supports the learning UI and 3D viewer, while Vuforia AR runs in the Android build.

The repository also has an [EAS `preview` profile](Mobile/eas.json) that targets APK output. Before queuing a cloud build, inspect the EAS upload archive and confirm it includes the synced `unityLibrary`, `shared` directory, and required ARM64 Unity binaries. A local Unity export is generated separately from the app source.

## Verify changes

From `Mobile`:

```powershell
npm run lint
npx tsc --noEmit
node --test server/learning.test.js server/localStore.test.js server/geminiService.test.js
node scripts/validate-class10-models.mjs
node scripts/verify-diagram-mapping.mjs
```

For a phone smoke test, sign in, scan a supported reference image such as the **Vernier caliper**, and open its detail page. Check **3D Model**, then tap **AR View** and show the same diagram to the Unity camera. Also scan **Resistors in parallel** to check Class 10 model rotation and animation. Build checks and model validation complement this physical device test.

## Contributing

Work on a feature branch in the root repository. Run the checks relevant to your change, then push the branch and open a pull request for review. Keep `node_modules`, `.env`, Unity license keys, SDK archives, and generated builds out of commits.

## Further reading

- [Architecture and design](docs/ARCHITECTURE.md)
- [Class 10 textbook and target mapping](docs/class-10/README.md)
- [Diagram and model coverage audit](docs/phyxara-coverage-2026-12-06.md)
- [Recognition and learning backend](Mobile/server/README.md)
- [Unity bridge and Android export](Mobile/src/unity/README.md)
