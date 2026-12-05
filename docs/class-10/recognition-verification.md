# Class 10 recognition and model mapping verification

Generated from the curriculum, backend catalog, animation registry, and bundled GLB references. The displayed model on an Android device has **not** been observed.

| Class | Practical Name | Expected Diagram ID | Recognized Diagram ID | Confidence | Expected Model | Displayed Model | Test Result |
|---|---|---|---|---:|---|---|---|
| 10 | 1. Refraction through a glass slab | 101 | 101 | 0.98 | experiment-01.glb | Device pending; experiment-01.glb configured | Mapping pass; render pass |
| 10 | 2. Refractive index of water using a concave mirror | 102 | 102 | 0.98 | experiment-02.glb | Device pending; experiment-02.glb configured | Mapping pass; render pass |
| 10 | 3. Critical angle of glass | 103 | 103 | 0.95 | experiment-03.glb | Device pending; experiment-03.glb configured | Mapping pass; render pass |
| 10 | 4. Ray path and angle of deviation through a prism | 104 | 104 | 0.98 | experiment-04.glb | Device pending; experiment-04.glb configured | Mapping pass; render pass |
| 10 | 5. Convex lens focal length by parallax | 105 | 105 | 1 | experiment-05.glb | Device pending; experiment-05.glb configured | Mapping pass; render pass |
| 10 | 6. Astronomical telescope | 106 | 106 | 0.95 | experiment-06.glb | Device pending; experiment-06.glb configured | Mapping pass; render pass |
| 10 | 7. Compound microscope | 107 | 107 | 0.95 | experiment-07.glb | Device pending; experiment-07.glb configured | Mapping pass; render pass |
| 10 | 8. Ohm's law using a wire conductor | 108 | 108 | 0.98 | experiment-08.glb | Device pending; experiment-08.glb configured | Mapping pass; render pass |
| 10 | 9. Resistors in series | 109 | 109 | 0.95 | experiment-09.glb | Device pending; experiment-09.glb configured | Mapping pass; render pass |
| 10 | 10. Resistors in parallel | 110 | 110 | 1 | experiment-10.glb | Device pending; experiment-10.glb configured | Mapping pass; render pass |
| 10 | 11. Galvanometer resistance by half deflection | 111 | 111 | 0.95 | experiment-11.glb | Device pending; experiment-11.glb configured | Mapping pass; render pass |
| 10 | 12. Magnetic field of a bar magnet | 112 | 112 | 1 | experiment-12.glb | Device pending; experiment-12.glb configured | Mapping pass; render pass |

## Textbook page recognition

| Practical | Expected ID | Recognized ID | Confidence | Result |
|---:|---|---|---:|---|
| 1 | 101 | 101 | 1 | pass |
| 2 | 102 | 102 | 1 | pass |
| 3 | 103 | 103 | 0.95 | pass |
| 4 | 104 | 104 | 1 | pass |
| 5 | 105 | 105 | 1 | pass |
| 6 | 106 | 106 | 1 | pass |
| 7 | 107 | 107 | 1 | pass |
| 8 | 108 | — | — | fail |
| 9 | 109 | 109 | 0.95 | pass |
| 10 | 110 | 110 | 0.95 | pass |
| 11 | 111 | 111 | 1 | pass |
| 12 | 112 | 112 | 1 | pass |

## Results and limits

- **Deployed backend mismatch reproduced (2026-12-06):** the configured Railway `/api/recognize-diagram` endpoint returned `Unable to recognize this diagram.` for `docs/class-10/models/experiment-01.png`, explaining that glass-block refraction was outside its supported IDs. It returned Class 9 `simple-pendulum` for `experiment-02.png` and generic `circuit` for `experiment-08.png` and `experiment-10.png`. The same HTTP request to the local updated backend returned exact IDs `101` and `102` for experiments 1 and 2. This confirms the deployed backend still runs an older Class 9-only recognition catalog. The installed release APK also predates the updated Class 10 client catalog/model bundle; backend deployment alone cannot display the new models in that APK.
- Static ID, GLB and animation mapping: **12/12 pass**.
- Gemini on rendered references: **12/12 pass**, 0 fail; mean latency 3.83 seconds (range 1.83–6.32 seconds) on this run.
- Gemini on full textbook diagram pages: **11/12 pass**, 1 fail; mean latency 3.75 seconds (range 1.93–7.56 seconds). Practical 8 was rejected by the conservative confidence/ambiguity gate; it was not sent to a wrong model.
- Class 9: 20 catalog IDs; 1 exact GLB advertised. 12/12 available Unity target thumbnails classified correctly; target 6 thumbnail is missing from the repository. The seven other Class 9 catalog categories without these thumbnails were checked for ID/model registry consistency only.
- Offline MobileNetV3/LiteRT model: **not present**. Training scripts and 12 textbook crop bounds exist, but no independent camera-photo dataset or held-out validation set exists in this workspace. The dataset preparation script now includes textbook diagram crops as training references; the crop bounds were checked against page dimensions, but Python/Pillow execution was unavailable here. No model was retrained or installed; offline recognition accuracy is unmeasured.
- The files named electric_motor.glb and micrometer_screw_gauge_v2.glb have identical SHA-256 hashes and contain Anvil, Spindle and ThimbleScale meshes. Only micrometer is mapped to this asset; electric motor has no verified GLB and correctly shows an unavailable state.
- Camera captures, gallery captures, different angles/lighting, unsupported photos, repeated device scans, and Android 3D rendering remain untested. Mock backend tests cover uncertain results and missing model mappings, not real device accuracy.
- The deployed backend is confirmed to contain older recognition behavior. Deploying the updated backend is required for Class 10 IDs `101`–`112`; the installed release APK must later be replaced with a build containing the updated client catalog and bundled models. No APK was built.
