# PhyXara master prompt for AR study tools and realistic lab models

## Task

Improve PhyXara's Class 9 and Class 10 AR experiments so a student can find the right part, take a closer look at a missed step, check their understanding, and handle a simulated instrument. Make the equipment look and behave as though it is sitting on the student's desk.

Work in the existing Unity and Vuforia project and test through the Android app that hosts it. Use the current experiment controller, book target mapping, and AR toolbar as starting points. Apply the shared improvements to both classes. Begin visual tuning with **Ohm's law** and begin hands-on practice with **Hooke's law**. Use the examples below to check that the design works with different kinds of models.

## 1. Show students where to look

Add a brief **Look here** highlight at each teaching moment that benefits from a visual cue. When the Vernier caliper's sliding jaw starts to open, outline that jaw. In Ohm's law, draw attention to the ammeter when its reading matters. In the prism experiment, indicate the exit ray just before it becomes difficult to follow. Use the same step timing as the visible demonstration.

- Highlight one part or path at a time. Use a thin outline, a short line, or a small pointer that stays attached to the part as the model moves. Make it visible against light and dark camera backgrounds. The shape or label should communicate the focus without relying on colour alone.
- Keep scale marks, meter needles, ray paths, and captions readable. On a rotating model, refer to the named part, such as “sliding jaw.” Avoid directions that depend on where the camera is.
- Fade the highlight after its moment. Clear it when the run stops, changes target, or loses tracking. On Replay, start the highlight sequence again. If a part cannot be found, keep the lesson usable without that highlight.

## 2. Let students review an individual step

Add **Review a step** inside **Details**. Show numbered steps for the selected experiment with a short title, a clear still from the relevant model pose, and one or two sentences explaining what happened. Open at the current or most recent step when there is one. Let the student tap another step to compare it.

For the heating curve, include separate views for **Ice warms**, **Ice melts**, **Water warms**, and **Water boils**. The melting card should show the relevant thermometer reading and explain why the temperature stays steady during that phase. Use the actual saved model or a capture from its demonstration for each image. Keep numbers and units consistent with the experiment.

- Use stills for the first version. They let students study a fast action without needing frame-by-frame controls for every model.
- Keep the experiment title visible and the review text usable when the student lowers the phone or loses the printed target. Use a readable backing for the text and a close control that is easy to reach.
- Opening a step card is a reading action. Use the existing playback controls for starting or ending a demonstration. Check that scrolling, pinch gestures, and taps on the panel cannot accidentally trigger the model underneath.

## 3. Add a quick understanding check

When **Replay** appears, make **Quick check** an optional action. Reuse the experiment's existing review question where it fits. Present one short multiple-choice question and explain the answer immediately. The learner should be able to retry or dismiss the card. Keep Replay available.

For Ohm's law, ask **“Which meter measures current through the resistor?”** Offer **Ammeter** and **Voltmeter**. After the student answers, say that the ammeter measures current because it is in the same circuit path as the resistor. When the model is ready, briefly outline the ammeter. If the target is lost, show the same feedback in text.

Write questions about observations a student can make in that experiment. For example, ask which parallel branch carries more current at the same voltage, or what the water temperature does while ice is melting. One observation and one explanation are enough.

## 4. Help when scanning stalls

Add a quiet framing guide in the camera view. While searching or after losing a target, show one helpful instruction at a time. Start with **“Keep the whole diagram in view.”** If recognition takes longer, suggest **“Hold the page flat and move away from glare.”** Use a delay before changing hints so they do not flicker during a brief tracking drop.

- Once an experiment is found, make the name and ready state clear and let the framing guide recede.
- After repeated scan difficulty, offer **View in 3D** where the existing preview flow supports the chosen experiment. Use its verified experiment ID. If no diagram has been identified, let the student choose from supported previews instead of guessing. The AR catalog and preview catalog may cover different experiments.
- Keep the scanner usable on a smaller phone, in low indoor light, and when a page fills only part of the camera. Avoid bright guides across the printed region the student needs to see.

## 5. Add a small hands-on activity

Start with **Try it yourself** for Hooke's law. Let the student add or remove one simulated weight at a time and read the resulting extension after the spring settles. Use the simulation's existing limits and measurements. Display the starting mark and current extension with units. Include **Reset** so the learner can repeat the comparison.

Example task: **“Add one weight. Let the spring settle. Add one more and compare how far the pointer moves.”** Distinguish the real quantity being measured from any enlarged display used to make it readable. Keep **Play** for the existing demonstration and **Try it yourself** for student input. Prevent conflicting inputs while switching between them. Expand the same interaction pattern to another model only after the Hooke's law activity is understandable without coaching.

## 6. Make the equipment belong on the desk

### Placement and contact shadows

Keep the short rise from the book. When the printed page is lying flat, let the model finish its reveal, touch the page at its feet or base, and stay still relative to the printed target. Remove the continuing hover and bob in this tabletop state. If the page is held upright, keep the existing upright presentation and show a desk shadow only when a valid tabletop surface is available.

Add a lightweight, soft contact shadow under the board, instrument feet, or supporting base. Make it darkest immediately below the contact point and let it fade toward the edge. Start with a small transparent shadow projected onto the known page plane. Check it from the front and at an angle. The shadow should follow the placement while the apparatus stays planted. Fade it out with the model when the target is lost. [AR realism guide](https://developers.google.com/ar/design/content/realism)

Measure the actual width of the trained diagram on the intended printed page and check it against the Vuforia target size. Use real reference dimensions for the relative sizes of jaws, meters, stands, and containers. If larger apparatus are presented as a scaled tabletop model, keep their proportions and measured quantities consistent. Test a flat printed journal at its intended size. [Vuforia device databases and target dimensions](https://developer.vuforia.com/library/vuforia-engine/images-and-objects/image-targets/device-databases/device-databases/)

### Geometry and material finishes

Compare each first-pass model with real lab equipment from the front and at an angle. Choose details that remain visible on a phone and show how the apparatus fits together.

| Experiment | What to refine |
| --- | --- |
| **Ohm's law, Class 10 / 108** | Give the leads gentle curves as they enter the plugs. Show the joint between each plug and terminal. Add small contact shadows under the meter feet. Keep both dials legible and all electrical connections in the correct places. |
| **Vernier caliper, Class 9 / 01** | Soften the heavy brushed streaks and bevel the outside edges slightly so they catch light. Keep measuring faces flat, jaws aligned, and scale markings crisp throughout their motion. |
| **Calorimeter, Class 9 / 12** | Give the water a readable level surface, a light tint, and a subtle edge where it meets the cup. Refine the glass reflections and let the teaching cutaway keep the sample and thermometer visible. |

Reuse the shared materials as a starting point. Steel should show a broad highlight and fine brushing in the direction it was machined. Rubber feet should have a matte finish. Wood grain should run along the board, and printed scales should remain readable when the instrument tilts. Use texture detail for fine marks and bevel geometry where the silhouette or an edge highlight matters. Test the appearance in the mobile AR scene before applying the same finish to other models. [Unity URP Lit materials](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/lit-shader.html)

### Lighting and reflections

Use one shared lighting setup. Begin with a broad, softly angled main light, enough fill to read the shadowed side, and a simple indoor reflection for steel and glass. Match the general tint and brightness of a classroom. Check that meter faces stay readable and polished parts retain their shape near a bright window and under warm indoor lighting. Prefer a fixed indoor reflection to per-model real-time reflections for the first pass. [Unity reflection probes](https://docs.unity3d.com/6000.0/Documentation/Manual/ReflectionProbes.html)

### Motion and physical feedback

- **Ohm's law:** Show the key closing, then show the meter needles moving and settling to the correct readings. Keep the readings consistent with the circuit and time the visual highlight to the meter the student should inspect. A short, quiet mechanical click at switch contact is optional and should respect device mute.
- **Calorimeter:** Add a small ripple at the exact point where the sample enters the water. Let it fade quickly. Keep the sample inside the cup and the temperature indication easy to see.
- **Vernier:** Make the moving jaw travel along the beam and come to rest as it contacts the sample. Keep the gap and scales consistent with the displayed measurement.

## Implementation order

1. **Establish an Android baseline.** Capture Ohm's law on the real printed page from the front and at an angle. Use the same phone, page, distance, and lighting for the comparison. Check whether the board looks grounded and whether the meters can be read.
2. **Polish one complete experiment.** Do Ohm's law first with stable tabletop placement, contact shadows, better leads, realistic dial motion, a part highlight, a review still, and a quick check. Reuse what works for the shared scene and toolbar.
3. **Exercise other model types.** Check the Vernier's moving jaw, the calorimeter's transparent water and sample transfer, and the heating curve's fast phase changes. Use these checks before applying shared styles across the two books.
4. **Add scan recovery and the Hooke's law activity.** Verify which experiments already open in the 3D preview. Use the existing load and readout behavior for the Hooke's law practice. Extend shared study controls across both classes and validate the experiments that receive them.

Start with `Assets/Scripts/ExperimentTapAnimation.cs` for placement and playback, `Assets/Scripts/ExperimentLabelButton.cs` for existing AR controls, and `Assets/Scripts/HookesLaw/HookesLawController.cs` for practice. Check the current code and scene wiring before changing them. Keep shared changes in the Unity authoring path so they persist when the Android AR scene is regenerated. Follow the project's [Unity and Android integration guide](../Mobile/src/unity/README.md) and [Class 10 target calibration notes](class-10/README.md).

## Acceptance checks

| Check | Expected result |
| --- | --- |
| **Student follows the right part** | The highlight finds the correct moving part or ray and leaves the reading visible. Stop, Replay, target changes, and tracking loss clear or restart the cue correctly. |
| **Student can study a missed moment** | Numbered stills match their steps. Details stays readable when the camera moves off the page. Panel taps and scrolls do not change the model playback. |
| **Student gets useful feedback** | The optional check explains why the answer is correct and can be closed. Replay remains available with no quiz requirement. |
| **Student recovers from a bad scan** | The hints appear briefly and give a clear next action. Supported previews open the correct model. There is no dead end for an unsupported preview. |
| **Student can run a trial** | Adding and removing weights changes the simulated spring measurably. The readout updates after settling and Reset restores a repeatable starting state. |
| **Apparatus looks present** | On a flat printed target, the base looks planted from different angles and the shadow stays with its support. Check wood, steel, glass, readable scales, and the correct model motion under indoor light and daylight. |
| **Android remains responsive** | On the same phone used for the baseline, scan, rotate, play, open Details, and replay smoothly. Compare tracking and frame rate with the baseline after the lighting and materials changes. |

Include before-and-after phone captures of Ohm's law, the practical-mode result for Hooke's law, and the experiment IDs tested. Distinguish a saved Unity preview from a phone test using the real printed page.
