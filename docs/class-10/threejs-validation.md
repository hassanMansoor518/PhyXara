# Class 10 Three.js model review

The 12 `docs/class-10/models/experiment-XX.png` files are rendered Unity apparatus references, one per practical. `Mobile/scripts/build-class10-models.mjs` creates separate, genuine 3D GLB apparatus from Three.js geometry, curves and materials. The app bundles them under `Mobile/assets/class10/three`; no network fetch is needed for the model. The existing Unity/Vuforia assets were not changed.

| Practical | Reference | Three.js apparatus | Physics animation | Visual review |
|---:|---|---|---|---|
| 1 | Glass slab with pins | Slab, paper board, pins and ruler | Ray follows incident, refracted and emergent segments | Matching components; glass thickness and ray angle are illustrative |
| 2 | Water mirror and needle | Stand, water dish, needle and ruler | Needle moves for parallax alignment | Matching layout; dish surface does not model exact concave curvature |
| 3 | Critical angle glass | Prism, ray source, normal and angle arc | Ray follows incident/internal path | Main components visible; critical angle is qualitative |
| 4 | Prism deviation | Glass prism, pins and ray paths | Ray bends through both faces | Main components visible; exact angles are not measured from the journal |
| 5 | Convex lens parallax | Optical rail, lens and two needles | Ray follows object/lens/image path | Matching positions; no numeric focal length is encoded |
| 6 | Telescope | Two lenses on rail | Parallel light converges then emerges | Lens and ray layout comparable; simplified optical tubes |
| 7 | Microscope | Objective, eyepiece, stage, column and light path | Light travels through objectives | Matching main silhouette; stage and focus knobs are simplified |
| 8 | Ohm's law | Supply, switch, rheostat, ammeter, voltmeter and resistor | Meter needle deflects | Apparatus and circuit visible; electrical values are not simulated |
| 9 | Resistors in series | Two resistors and meter circuit | Meter needle deflects | Two resistors wired in sequence; positions differ from reference |
| 10 | Resistors in parallel | Two branch resistors and meter circuit | Meter needle deflects | Parallel branches visible; positions differ from reference |
| 11 | Half deflection | Galvanometer, shunt and circuit | Full then half needle deflection | Shunt wiring and meter visible; resistance calculation is in practical data |
| 12 | Bar magnet | Red/blue magnet, compass and field curves | Compass aligns with field | Field curves are qualitative; exact flux density is not represented |

Visual comparison was performed in `Mobile/scripts/class10-preview.html`, viewing each Unity reference beside the rendered GLB from a similar perspective. The screenshot review found and corrected an opaque slab top, missing microscope parts, meter faces, and disconnected circuit paths. These are educational apparatus models, not dimensionally calibrated metrology or photorealistic replicas. Hidden surfaces and exact measurements cannot be inferred from the supplied renders.

`node scripts/validate-class10-models.mjs` loads every GLB with `GLTFLoader`, checks finite bounds, geometry and an animation track. The current collection is 1.98 MiB, with 13–72 meshes per model. TypeScript and targeted lint checks passed. `npx expo export --platform android` also succeeded and included all 12 GLBs in the Android asset bundle. Android release rendering, interaction, memory and FPS remain **untested** because no Android device/build was used. The mobile viewer shows the existing bundled reference image with an explicit 3D-unavailable message if WebGL cannot load.

Class 10 practicals route to Diagram Detail through their existing `101`–`112` IDs. The scanner and backend recognition catalogs now include these IDs and their bundled model paths. Live Gemini tests against the updated local backend recognized all 12 rendered references correctly; 11 of 12 full textbook pages were accepted and the Ohm's Law page was rejected as ambiguous. Detailed mapping and latency results are in `recognition-verification.md`. The updated backend must be deployed and the mobile app must be rebuilt before scanning Class 10 images can use this path in a release APK. Android end-to-end scanning remains unverified.
