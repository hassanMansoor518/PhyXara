# PhyXara diagram coverage audit — 2026-12-06

This table distinguishes assets and mappings found in source from behavior observed on a phone. `Remote` means scanner recognition still calls the Railway Gemini endpoint. `GLB` means an exact bundled model source exists; `SVG` is the existing practical illustration, not a GLB. `XML` means a target name occurs in the Vuforia database bundled in the Unity Android export; this does not prove tracking works on a device. `Pending` means no physical Android test was possible (no ADB device connected).

| Class | Practical | Diagram ID / title | Recognition | 3D model | Animation | AR target | Verification status |
|---|---|---|---|---|---|---|---|
| 9 | — | `electric-motor` DC electric motor | Remote | None verified | None | None | Mapping only; phone pending |
| 9 | 3 | `micrometer` micrometer screw gauge | Remote | GLB | Registered | `referencematerial_2` via bridge | Asset/target configured; phone pending |
| 9 | — | `ac-motor` AC induction motor | Remote | None verified | None | None | Mapping only; phone pending |
| unresolved | — | `circuit` generic Ohm's law circuit | Remote result rejected as ambiguous | None verified | None | None | Rejection coded; phone pending |
| 9 | 1–2 | `vernier` Vernier caliper | Remote | Existing interactive solid 3D SVG viewer; no GLB | Registered | `referencematerial_1` via bridge | Viewer mapping connected; phone pending |
| 9 | — | `transformer` step-up transformer | Remote | None verified | None | None | Mapping only; phone pending |
| 9 | — | `generator` AC generator | Remote | None verified | None | None | Mapping only; phone pending |
| 9 | — | `mechanical-gear` gear transmission | Remote | None verified | None | None | Mapping only; phone pending |
| 9 | 4 | `inclined-plane` rolling ball | Remote | SVG practical view | None | `referencematerial_3` XML | Target configured; phone pending |
| 9 | 5 | `free-fall` free fall | Remote | SVG practical view | None | `referencematerial_4` XML | Target configured; phone pending |
| 9 | 6 | `limiting-friction` friction | Remote | SVG practical view | None | `referencematerial_5` XML | Target configured; phone pending |
| 9 | 7 | `rolling-friction` roller | Remote | SVG practical view | None | `referencematerial_6` **absent from database** | AR mapping disabled; new Vuforia target/export needed |
| 9 | 8, 10 | `principle-of-moments` meter rule | Remote | SVG practical view | None | `referencematerial_7` XML | Target configured; phone pending |
| 9 | 9 | `force-table` vector addition | Remote | SVG practical view | None | No matching target (`_7` was unrelated) | AR mapping disabled; target required |
| 9 | 11 | `simple-pendulum` pendulum | Remote | SVG practical view | None | `referencematerial_8` XML | Target configured; phone pending |
| 9 | 12 | `helical-spring` spring | Remote | SVG practical view | None | `referencematerial_9` XML | Target configured; phone pending |
| 9 | 13 | `archimedes-principle` buoyancy | Remote | SVG practical view | None | `referencematerial_10` XML | Target configured; phone pending |
| 9 | 14 | `syringe-density` syringe | Remote | SVG practical view | None | `referencematerial_11` XML | Target configured; phone pending |
| 9 | 15 | `calorimeter` specific heat | Remote | SVG practical view | None | `referencematerial_12` XML | Target configured; phone pending |
| 9 | 16 | `heating-curve` ice to steam | Remote | SVG practical view | None | `referencematerial_13` XML | Target configured; phone pending |
| 10 | 1 | `101` glass slab refraction | Remote | `experiment-01.glb` | 1 GLB clip; registry | `glass_slab_refraction_no_watermark` XML | Static model validation; phone pending |
| 10 | 2 | `102` concave mirror water index | Remote | `experiment-02.glb` | 1 GLB clip; registry | `referencematerial_14` XML | Static model validation; phone pending |
| 10 | 3 | `103` critical angle of glass | Remote | `experiment-03.glb` | 1 GLB clip; registry | `prism_total_reflection_no_watermark` XML | Static model validation; phone pending |
| 10 | 4 | `104` prism deviation | Remote | `experiment-04.glb` | 1 GLB clip; registry | `prism_diagram_enhanced` XML | Static model validation; phone pending |
| 10 | 5 | `105` convex lens focal length | Remote | `experiment-05.glb` | 1 GLB clip; registry | `referencematerial_16` XML | Static model validation; phone pending |
| 10 | 6 | `106` astronomical telescope | Remote | `experiment-06.glb` | 1 GLB clip; registry | `referencematerial_17` XML | Static model validation; phone pending |
| 10 | 7 | `107` compound microscope | Remote | `experiment-07.glb` | 1 GLB clip; registry | `referencematerial_18` XML | Static model validation; phone pending |
| 10 | 8 | `108` Ohm's law wire | Remote | `experiment-08.glb` | 1 GLB clip; registry | `referencematerial_19` XML | Static model validation; phone pending |
| 10 | 9 | `109` series resistors | Remote | `experiment-09.glb` | 1 GLB clip; registry | `referencematerial_20` XML | Static model validation; phone pending |
| 10 | 10 | `110` parallel resistors | Remote | `experiment-10.glb` | 1 GLB clip; registry | `parallel_circuit_no_watermark` XML | Static model validation; phone pending |
| 10 | 11 | `111` galvanometer resistance | Remote | `experiment-11.glb` | 1 GLB clip; registry | `referencematerial_22` XML | Static model validation; phone pending |
| 10 | 12 | `112` bar magnet field | Remote | `experiment-12.glb` | 1 GLB clip; registry | `referencematerial_24` XML | Static model validation; phone pending |

## Verification and blockers

- Automated: `validate-class10-models.mjs` found 12 valid GLBs, each with one animation clip, 1.98 MiB total. `verify-diagram-mapping.mjs` passed all 12 Class 10 ID/model/animation mappings. The previous Android release build contains all 12 GLBs; experiment 02's packaged SHA-256 equals the source file's hash.
- Viewport fitting: `verify-model-framing.mjs` checks all 13 bundled GLBs at five viewport sizes (65 camera fits) using their GLB geometry bounds. It is a static projection check; physical rendering remains pending.
- Configuration: Unity export contains both `ARmode` and `AR_class_10` XML/DAT databases. Class 10 has 12 XML targets. The Class 9 `referencematerial_6` scene entry has no matching XML target. The force-table had been pointed at an unrelated moments target.
- Device: no Android device is attached. Torch, native GLB load, cold launch, offline Clerk restoration, and Vuforia tracking remain unverified. The current APK does not include this round's native GLB loading fix.
- Offline recognition: no trained TFLite model or independent labeled camera-photo validation set is present. Measured on-device recognition accuracy is unavailable; scanner recognition remains online-only. See [training prerequisites](../Mobile/ml/README.md) and [previous Class 10 recognition measurements](class-10/recognition-verification.md).
- The deployed Railway recognition service was previously observed returning legacy generic or Class 9 IDs for some Class 10 images. Its deployment needs its own verification. A generic `circuit` result now fails safely rather than opening a false Class 9 detail screen.
