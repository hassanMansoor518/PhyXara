# PhyXara targeted audit and implementation report — 2026-12-06

## Implemented in source

1. **3D models on web and Android:** all 12 Class 10 GLBs are in the previous release build's Android raw resources; experiment 02's packaged and source SHA-256 hashes match. The viewer now resolves Android resources to local file URIs. It also measures each GLB's bounds, centers its scene, and fits the perspective camera to the viewport on initial load and size changes. The former 2.5-second timeout could switch to a static fallback before loading completed. Vernier had a detailed interactive solid 3D SVG viewer but was excluded by a GLB-only availability check; it now renders through that existing viewer. These are code-level fixes, **pending a new APK and physical device verification**. No GLB was recreated.
2. **Onboarding:** Get Started width increased from 220 dp to a responsive maximum of 320 dp; horizontal padding reduced to 16 dp, label shrinks within the row and stays on one line. Button action and gradient remain unchanged.
3. **Class 10 practical UI:** aligned the root background to Class 9's `#F8FAFC`, reused its `AppHeader` and `BottomTabBar`, removed the Class 10-only bottom wave, and matched the content's top spacing and safe-area behavior. Class 10 journal images, readings, calculations, bookmark and AR actions remain in place.
4. **Scanner camera/torch lifecycle:** `ScanOverlay` is now an absolutely positioned sibling of `CameraView`, as required by the camera component. Torch can toggle only after `onCameraReady`; camera mount errors show a message; torch resets on blur. `enableTorch` remains the installed Expo Camera API. Actual hardware behavior is pending device testing.
5. **Wrong diagram/AR associations:** a generic `circuit` backend result is rejected as ambiguous instead of opening a Class 9 page for a possible Class 10 practical. Removed Class 9 rolling-friction AR mapping because target `_6` is absent from the exported Vuforia database; removed force-table mapping to the unrelated moments target `_7`. Missing targets still require Vuforia database work.
6. **Splash assets:** the Expo base and Android splash entries now point to the same locally bundled `native-splash.png` with white background, matching the generated Android resource. This removes the inconsistent default grid image in the base configuration. The current flow still contains both the mandatory native Android launch layer and a distinct animated React Native splash screen; their visual transition and perceived duplication require a real Android cold-launch test and a design decision if one must be removed. The existing animated screen was preserved.

## Audit findings not claimed fixed

- **Offline recognition:** `scannerService` still sends camera/gallery images to the Gemini-backed endpoint. `Mobile/ml` contains training scripts, but there is no trained TFLite model or independently captured, labelled test photos. An unvalidated filename or weak image matcher would risk wrong class/model selection. On-device accuracy and latency cannot be reported.
- **Offline auth:** Clerk's native token cache and resource cache are configured, but a previously authenticated offline cold launch has not been observed on a phone. The app must respect token expiry; no fake session was added.
- **Class 9 Explorer hero:** the banner is a local `ClassBannerAtomSvg`, and practical heroes use local SVG apparatus rather than remote image URLs. No invalid asset path was found in the inspected code. The reported missing visual was not reproduced without the Android screen/device.
- **3D model coverage:** Class 10 has 12 exact GLBs. The scanner's Class 9 diagram registry has one exact GLB, micrometer. Other Class 9 practicals use their procedural SVG apparatus; generic diagrams including Electrical Circuit have no verified GLB. A generic circuit GLB was not fabricated or mapped to unrelated apparatus.
- **AR coverage:** exported Unity Android assets include Class 9 and Class 10 Vuforia XML/DAT databases. Class 10 has 12 target names in XML. Class 9 target `_6` is in a Unity scene but absent from `ARmode.xml`, and force-table has no distinct verified target. Adding these requires a valid Vuforia target database and a new Unity Android export. No targets were fabricated.
- **Shared detail screen:** both scanned Class 10 IDs (`101`–`112`) and Class 9 diagram IDs use `DiagramDetailScreen.js`; Class 10 pulls its own practical metadata. Native rendering and navigation still need device testing.
- **Online features:** AI Tutor and remote scanner recognition still need internet. Local curriculum and bundled model assets are available without downloading; offline learning/progress and Clerk behavior have not been fully verified in airplane mode.

## Modified files

| File | Change |
|---|---|
| `Mobile/src/components/ThreeDViewer.js` | Resolve bundled GLBs to native local URIs; center and fit models; show the existing Vernier 3D renderer; retain prior performance changes. |
| `Mobile/src/components/viewer/modelFraming.js`, `Mobile/scripts/verify-model-framing.mjs` | Shared perspective camera fitting and 65 static viewport checks. |
| `Mobile/src/components/threeRenderer.native.js`, `Mobile/src/components/threeRenderer.web.js` | Expose renderer camera and viewport hook on both platforms. |
| `Mobile/src/data/diagramModelRegistry.js`, `Mobile/src/services/scannerService.ts`, `Mobile/src/screens/DiagramDetailScreen.js` | Count the verified procedural Vernier renderer as available. |
| `Mobile/package.json`, `Mobile/package-lock.json` | Declare the already installed Expo Asset version used directly by the viewer. |
| `Mobile/src/screens/OnboardingScreen.tsx` | Responsive Get Started button width and one-line label. |
| `Mobile/app/practical-10.tsx` | Match Class 9 background, header, bottom navigation, safe area and content spacing. |
| `Mobile/src/screens/ScannerScreen.tsx`, `Mobile/src/components/ScanOverlay.tsx` | Camera overlay placement, readiness and torch lifecycle. |
| `Mobile/src/services/scannerService.ts` | Reject ambiguous generic circuit recognition. |
| `Mobile/src/data/class9Labs.ts`, `Mobile/src/screens/DiagramDetailScreen.js` | Remove two invalid Class 9 AR target associations. |
| `Mobile/app.json` | Use one locally bundled native splash image and white background in Expo configuration. |
| `docs/phyxara-coverage-2026-12-06.md`, this report | Source coverage and verification evidence. |

## Verification

| Check | Result | Scope |
|---|---|---|
| TypeScript `npx tsc --noEmit --pretty false` | Pass | Automated source check |
| ESLint on changed TypeScript files | Pass, zero errors | Automated source check |
| Babel parsing of changed viewer/detail JS | Pass | Automated syntax check |
| `validate-class10-models.mjs` | 12/12 GLBs valid; one clip each; 1.98 MiB total | Automated asset check |
| `verify-diagram-mapping.mjs` | 12/12 Class 10 ID/model/animation mappings pass | Automated mapping check |
| `verify-model-framing.mjs` | 65/65 static fits pass for 13 GLBs across five viewport sizes | Automated projection check |
| Expo public config | Base and Android splash use local `native-splash.png`, white background | Configuration check |
| Previous Android release raw resources | 12/12 Class 10 GLBs present; experiment 02 hash matched | Artifact inspection |
| Physical Android device | No device attached to ADB | **Not tested** |
| Offline scanner accuracy | No validated on-device recognition model | **Not tested / unavailable** |

The full per-diagram coverage table is in [phyxara-coverage-2026-12-06.md](phyxara-coverage-2026-12-06.md).

## Delivery and builds

No APK was built during this fix. A **new APK is required** for the GLB URI, onboarding, scanner, and splash configuration changes to reach a phone. The Class 10 GLB change does **not** itself require a Unity re-export. Missing Vuforia targets do require a validated target database, scene registration, Unity Android re-export, and then an APK build.

When the code and external AR prerequisites are ready, from PowerShell:

```powershell
cd "E:\hassan\hassan uni work\semester 8\PhyXara\Mobile"
npm ci
# Run only after Unity project changes: npm run unity:sync
.\android\gradlew.bat -p android assembleRelease
```

Output: `Mobile\android\app\build\outputs\apk\release\app-release.apk`. The current Gradle release configuration uses the debug keystore; this produces an installable test APK, not a production Play Store signing setup. Install on a physical Android device and check Class 10 practicals 1, 2, 8, 9, 10, and 12, model rotation/zoom, animation, cold launch, scanner torch, and airplane mode before marking delivery complete.
