# AR study tools: notes

Covers spec sections 1–5 and "Placement and contact shadows" in `docs/ar-ux-and-lab-realism-prompt.md`, plus the
narration tester fixes from round 1. Project: `AR mode class 9` (Unity 6000.0.84, Vuforia, URP, uGUI).

## What shipped

| Tool | Where | Behaviour |
|---|---|---|
| Look here | `StudyTools/LookHereOverlay.cs`, `LookHereSchedule` in `StudyTools/StudyLogic.cs`, catalog `Cue.Look(path, label)` | One thin outline (dark halo, yellow core, dark halo) around a compact part, or a small arrow above a slender one (a ray, a rod), plus a name tag. Recomputed from the part's renderers every frame, so it follows the model, the spin and the animation. Fades in 0.25 s, holds until the next cue (1.2–3 s), fades out 0.4 s. Belongs to one run: Stop, loss, completion, a new run or an owner change clear it; Replay shows it again. Hidden during short dropouts. A missing part shows nothing. Drawn under the caption, cards and toolbar; the tag moves below the mark when it would reach the caption. |
| Review a step | Details card in `ExperimentLabelButton.cs`; text in `Cue.Review(title, text, stillAt)` | Numbered chips (1 to 4) with short titles, then the step's still and one or two sentences, then the existing What to watch / Why / Reading / Check sections. Opens at the step on screen, else the last step that model showed, else step 1. Readable with the page lost (the card stays pinned). |
| Step stills | Tool only, **not captured** (user decision). Output would be `Assets/Resources/StepStills/<id>_<step>.png` (512x384, sprite, compressed, no mipmaps; `StepStillsImporter` sets this) from `StudyToolsCaptures.StepStills` (menu: PhyXara > Study Tools > Capture Step Stills) | Plays each saved model and grabs it at each cue's teaching moment (mid-step, or `stillAt`, never before the step is on screen) on a neutral grey backdrop. Until it is run, Review a step shows the chips and text only; a missing still is simply not shown. |
| Quick check | Study card; `Record.Quiz` in the catalog, `QuickCheckState` | "Quick check" appears above Replay once a run completes. One question, 2 or 3 options, an immediate explanation, Try again and Close. After an answer the relevant part is outlined for 2.5 s if the model is in view; text only if it is lost. Any new run closes it; Replay stays available. All 25 experiments have one. The correct option's position varies between experiments. |
| Scan help | `ScanHelp` + caption + corner-bracket frame | Lost only after 0.6 s, found after 0.4 s. One hint at a time in the caption: "Keep the whole diagram in view.", then after 8 s "Hold the page flat and move away from glare.". The bracket frame fades in while searching and recedes when a diagram is found. After 20 s searching, or 3 losses within a minute, "View in 3D" appears in the toolbar. |
| View in 3D | `RNBridge.Previews / HasPreview / OpenPreview` | Opens the last identified diagram's preview if it has one, else a short chooser of the models that do. Unity switches itself through RNBridge's own `HandleOpen("preview", id)` (the same path as RN's `open` message) and then sends `{"type":"state","name":"preview_opened"}` so RN can track it. Chosen over an RN round trip because the RN host (`UnityHostScreen`) is only a full-screen Unity view with a back button and has no mode UI; its back button still sends `stop`. |
| Tabletop placement | `ExperimentTapAnimation.ApplyPose / PlaceContactShadow` | On a flat page (upright 0) the model has no hover or bob after the reveal; rise, finger spin and upright presentation are unchanged. A soft procedural contact shadow (alpha 0.42 at contact, superellipse fall-off) lies on the page under the model's footprint, follows placement and spin, fades with the rise and the upright blend, is hidden with the model on loss and is absent on an upright page. |
| Try it yourself (Hooke's law) | `StudyTools/HookePracticeRig.cs`, `HookePractice` | Button only for ref 09. Add weight / Remove weight one at a time up to the model's own five slotted weights; the load bounces and settles (damped spring); the readout "Start mark: X cm   Extension: Y cm" appears only once settled. Task line as specified, Reset, Exit. Play, Details and model taps are off while practising; the button is off while the demo runs. |

### Hooke's law bridge
Ref 09 is the baked reference model, not `HookesLawController`: its load, stretch and pointer come from one clip
("Reference 09 Loop"). The rig samples that clip once, finds its loading run (unloaded reading down to the lowest
reading), notes the pointer reading at which each slotted weight appears, and poses the clip at the reading for the
chosen load (`clip.SampleAnimation`), so the practice spring is exactly the demo's spring. Readings come off the
model's own ruler ("Ruler graduations" = 0 cm, 1 model unit = 1 mm): start mark 4.19 cm, 0.33 cm per weight.
The note under the readout says the spring and scale are drawn at real size (ref 09's model is 0.001 scale on a
metre-unit page, enlargement 1.0); it would say "N times larger" if that changed. Exit stops the model, which samples
the clip at 0 and restores the demo pose.

### Narration tester fixes (round 1)
1. Ownership: a card's model keeps the controls while it is ready or nothing else is; if it is lost and another model is ready, the ready one takes over and the old card closes.
2. Panels (caption, Details, study card) are fully opaque `#0F1C26` (Linear colour space blends UI alpha in linear light); Details is capped at 58% of the safe height (and 980 units).
3. Disabled buttons keep a solid darker fill with grey `#8C97A1` text (about 5.5:1), not a translucent ghost.
4. Clips are preloaded for every model in view, not only the owner.
5. A dropout shorter than the grace never replays the cut cue; only later cues speak (`NarrationScheduleTests.SubGraceDropoutNeverReplaysTheInterruptedCue`).
6. Toolbar: three buttons per row (width shrinks on narrow canvases, labels auto-size 26–42), so Play / Voice / Details sit in one row and Show labels + Reset view share the row above: two rows instead of three. Every target stays at least 48 dp.
7. Caption and Details copy changes as sent (cue times from the main session kept).

## Look here targets per experiment

Part paths are found at runtime by name (each `/` segment = shallowest descendant with that name).

| Ref | Experiment | Cue 1 | Cue 2 | Cue 3 | Cue 4 | Quick check outlines |
|---|---|---|---|---|---|---|
| 1 | Vernier caliper | Sliding jaw (`Body/Slider/SlidingLowerJaw`) | - | Cylinder (`Body/Workpiece`) | Vernier scale (`Body/Slider/VernierScale`) | Outer jaws (`Body/Slider/SlidingLowerJaw`) |
| 2 | Micrometer screw gauge | Anvil (`Anvil`) | Thimble (`SpindleAssembly/Rotor/ThimbleBarrel`) | Spindle (`SpindleAssembly/Rotor/Spindle`) | Sleeve scale (`Sleeve`) | Thimble (`SpindleAssembly/Rotor/ThimbleBarrel`) |
| 3 | Ball on an inclined plane | Iron ball (`Ramp/Iron_Ball`) | End stop (`Ramp/End_Stop`) | Release mark (`Ramp/Initial_Position_Marker`) | - | Iron ball (`Ramp/Iron_Ball`) |
| 4 | Falling bob on the vertical pulley board | Bob (`Falling bob`) | Swinging bar (`Pivoted bar`) | Bob (`Falling bob`) | Drop height (`Fall height`) | Bob (`Falling bob`) |
| 5 | Sliding friction | Cord (`Table cord`) | Pan (`Hanging pan`) | Block (`Friction block`) | - | Block (`Friction block`) |
| 6 | Rolling friction | Cord (`Table cord`) | Pan (`Hanging pan`) | Roller (`Roller`) | - | Roller (`Roller`) |
| 7 | Principle of moments | Pivot (`Wedge`) | Weight W1 (`RodPivot/W1/W1_Mass`) | Weight W2 (`RodPivot/W2/W2_Mass`) | Weight W2 (`RodPivot/W2/W2_Mass`) | Weight W2 (`RodPivot/W2/W2_Mass`) |
| 8 | Simple pendulum | Bob (`Pendulum pivot/Bob`) | - | Bob (`Pendulum pivot/Bob`) | - | Bob (`Pendulum pivot/Bob`) |
| 9 | Hooke's law | Pointer (`Hanging masses/Pointer`) | Spring (`Spring coil`) | Pointer (`Hanging masses/Pointer`) | - | Pointer (`Hanging masses/Pointer`) |
| 10 | Buoyancy and density of a solid | Weight in air (`Weight in air`) | Solid (`Apparent weight/Suspended mass`) | Scale reading (`Apparent weight/Dial face`) | Displaced water (`Displaced water`) | Scale reading (`Apparent weight/Dial face`) |
| 11 | Density of water with a syringe | Barrel (`Syringe/Syringe barrel`) | Plunger (`Syringe/Plunger`) | Water level (`Syringe/Syringe water`) | - | Barrel scale (`Syringe/Syringe barrel`) |
| 12 | Specific heat capacity by calorimetry | Thermometer B (`Copper tube/Thermometer B`) | Copper tube (`Copper tube`) | Calorimeter cup (`Calorimeter`) | Thermometer A (`Thermometer A`) | Thermometer A (`Thermometer A`) |
| 13 | Heating curve of ice and water | Ice thermometer (`Thermometer`) | Thermometer: 0 °C (`Thermometer 3`) | Water thermometer (`Thermometer 5`) | Steam (`Steam`) | Thermometer: 0 °C (`Thermometer 3`) |
| 101 | Refraction through a glass slab | Pins P1 and P2 (`Incident alignment pins`) | Incident ray (`Incident ray`) | Ray in glass (`Refracted ray`) | Emergent ray (`Emergent ray`) | Ray in glass (`Refracted ray`) |
| 102 | Refractive index of water with a concave mirror | Needle (`Adjustable parallax needle`) | Water layer (`Thin water film`) | Needle (`Adjustable parallax needle`) | - | Needle (`Adjustable parallax needle`) |
| 103 | Critical angle of glass | Normal (`Glass-air surface normal`) | Incoming ray (`Ray entering glass`) | Exit ray (`Refracted ray in air`) | Reflected ray (`Totally reflected ray`) | Reflected ray (`Totally reflected ray`) |
| 104 | Deviation of light through a prism | Prism (`Equilateral glass prism`) | Incident ray (`Prism incident ray`) | Ray in glass (`Prism refracted ray`) | Deviation angle (`Deviation angle arc`) | Deviation angle (`Deviation angle arc`) |
| 105 | Focal length of a convex lens by parallax | Object pin (`Object pin O`) | Search pin (`Search pin I`) | Image (`Real inverted image`) | - | Search pin (`Search pin I`) |
| 106 | Astronomical telescope | Objective (`Telescope objective`) | Eyepiece (`Telescope eyepiece`) | Real image (`Intermediate inverted image`) | - | Objective (`Telescope objective`) |
| 107 | Compound microscope | Stage (`Specimen stage`) | Objective (`Microscope objective`) | Real image (`Real intermediate image`) | Eyepiece (`Microscope eyepiece`) | Real image (`Real intermediate image`) |
| 108 | Ohm's law | - | Key (`Main key`) | Ammeter (`Ammeter`) | - | Ammeter (`Ammeter`) |
| 109 | Resistors in series | - | Key (`Main key`) | Ammeter (`Ammeter`) | - | Ammeter (`Ammeter`) |
| 110 | Resistors in parallel | - | Voltmeter (`Common-voltage voltmeter`) | - | Total current (`Total-current ammeter`) | R1: 2 ohm (`R1`) |
| 111 | Galvanometer resistance by half deflection | Galvanometer (`Galvanometer G`) | - | Shunt key (`Shunt key K2`) | Galvanometer (`Galvanometer G`) | Galvanometer (`Galvanometer G`) |
| 112 | Magnetic field of a bar magnet | North pole (`Bar magnet/North pole`) | Compass (`Tracing compass`) | Marked points (`Traced field points`) | South pole (`Bar magnet/South pole`) | Compass (`Tracing compass`) |

## 3D preview support

Only two experiments have a preview model in `Assets/Experiments/ExperimentRegistry.asset`:
`exp_vernier_caliper` (ref 01, page `referencematerial_1`) and `exp3_micrometer` (ref 02, page `referencematerial_2`).
For every other diagram "View in 3D" opens the chooser with those two.

## Vuforia target widths (recorded, not changed)

Class 9 (`ARmode.xml`, metres): every page target is 0.18 m wide (`referencematerial_1`–`13`; heights 0.071–0.335 m).
`referencematerial_6` has a target in the scene but no entry in the XML. Printed diagram widths for Class 9 are not in
the repo data, so whether 0.18 m matches the print is unchecked.

Class 10 (`AR_class_10.xml` is in cm; `Class10Book.cs` uses metres). Diagram widths from `docs/class-10/book-mapping.json` at 100% print:

| Ref | Target | Target width | Printed diagram width (approx.) |
|---|---|---|---|
| 101 | glass_slab_refraction_no_watermark | 0.10 m | 138 mm |
| 102 | referencematerial_14 | 0.18 m | 73 mm |
| 103 | prism_total_reflection_no_watermark | 0.10 m | 97 mm |
| 104 | prism_diagram_enhanced | 0.18 m | 131 mm |
| 105 | referencematerial_16 | 0.18 m | 121 mm |
| 106 | referencematerial_17 | 0.18 m | 166 mm |
| 107 | referencematerial_18 | 0.18 m | 136 mm |
| 108 | referencematerial_19 | 0.18 m | 100 mm |
| 109 | referencematerial_20 | 0.18 m | 146 mm |
| 110 | parallel_circuit_no_watermark | 0.15 m | 98 mm |
| 111 | referencematerial_22 | 0.18 m | 90 mm |
| 112 | referencematerial_24 | 0.18 m | 93 mm |

Pages are about 204–216 x 271–279 mm. A target width larger than the printed diagram makes Vuforia place the model
farther away and larger than the page (102, 108, 110, 111, 112 most of all); 101 is the reverse. Not changed here.

## Verification

All runs are Unity 6000.0.84f1 batchmode, one instance at a time. Log paths are relative to `AR mode class 9/`.

| Check | Result | Evidence |
|---|---|---|
| Compile | Clean: 0 `error CS` in every run below, after the last code change | `Logs/study-validate.log`, `Logs/catalog-check.log`, `Logs/study-logic3.log`, `Logs/narration-tests2.log` |
| `StudyToolsAuthoring.Validate` | PASS: `STUDY_TOOLS_OK 25 experiments`. Every Look here and Quick check part path resolves on the saved models in both `SampleScene` and `PhyXaraMobile` (including `R1` for 110), every cue has Review text, every quiz is well formed. Lists 100 missing stills (expected, see below) | `Logs/study-validate.log` |
| `NarrationCatalogCheck.Run` | PASS: `NARRATION_VALIDATION_OK` 25 records, 100 cues and clips, both scenes resolve every ID, every clip fits its window | `Logs/catalog-check.log` |
| `StudyToolsLogicTests` (EditMode) | 8 / 8 passed: scan hint hysteresis and escalation, three losses in a minute, Look here per-run scheduling and fades, Quick check answer/explain/retry, catalog completeness, Hooke practice state machine, `TimeAt` inversion, FocusPath matching | `Logs/study-logic3.xml` |
| `NarrationScheduleTests` (EditMode) | 5 / 5 passed (includes the new sub-grace dropout test) | `Logs/narration-tests2.xml` |
| `NarrationUXTests` (play-mode walkthrough) | 1 / 1 passed (`-testFilter Narration`: 6 / 6 in total). Includes tester item 1 ("the pendulum now in view can be started with Play while the old Details card is open") and the new toolbar checks: two rows of 120 dp (1080x2400), 105 dp (720x1600), 102 dp (720x1280); every button at least 48 dp (48.0 dp on 720x1280). Caption panel contrast 17.3:1 over white, black and paper | `Logs/narration-tests2.xml`, `Logs/NarrationUX/timeline.txt`, `Logs/NarrationUX/metrics.txt`, phone PNGs in `Logs/NarrationUX/` |

The first walkthrough run (`Logs/narration-tests.xml`) failed only the new 48 dp check on 720x1280, where the
buttons are exactly 48 dp and float rounding read 47.99; the check now allows 0.1 dp.

Rendered evidence from the walkthrough: `Logs/NarrationUX/02_ohm_playing_step2_1080x2400.png` shows the Look here
outline and "Key" tag on the main key during step 2. `05_ohm_completed_replay_1080x2400.png` shows Quick check
directly above Replay in the two-row toolbar.

**Step stills were not captured, by user decision.** `Assets/Resources/StepStills/` is empty, so Review a step shows
the step chips and text only. Run `PhyXara > Study Tools > Capture Step Stills` (or
`-runTests -testPlatform EditMode -testFilter StudyToolsCaptures.StepStills`) to make them; the importer settings
apply automatically. That run was stopped before it entered play mode and wrote nothing.

**Not run:** the 1080x2400 study-tool screenshots (`StudyToolsCaptures.PhoneCaptures` is written but was not run,
because the Review a step capture needs the stills), so `docs/study-tools-captures/` has no images. Its in-run
checks (ammeter outline at 5.6 s, the Quick check explanation, the 0 °C melting card, the Hooke readout after two
settled weights, View in 3D after 20 s) are unverified.

## Needs a real phone

- Contact shadow look on real paper and lighting; the gravity-based upright blend that switches hover and shadow.
- Scan hints and the View in 3D offer against real tracking loss, glare and a tilted page.
- The preview switch with the RN host: `preview_opened` arrives, the back button returns cleanly.
- TalkBack: new nodes (chips, card buttons, card text) and their frames.
- Look here outline thickness and tag size at arm's length; that it never hides a needle or a ray on device.
- Hooke practice readings against the printed page's own ruler.
