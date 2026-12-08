# AR narration coverage

Source of truth: `AR mode class 9/Assets/Scripts/NarrationCatalog.cs`. Times are seconds from Play (after the reveal).
"Window end" is when the spoken line must have finished; a clip is skipped if `clip.length + 0.15 s` does not fit the
time left in its window. Clip names: `ar_en_{id:00}_{step:00}` in `Assets/Resources/Narration/`.
Run `PhyXara > Validate Narration` once clips exist; it checks every clip against its window and both scenes.

Driver key: **baked** = legacy Animation clip baked at 30 fps from the generator (12 s unless noted);
**event** = the cue also waits for a driver state.

## Class 9

| ID | Title | Driver | Cue 1 | Cue 2 | Cue 3 | Cue 4 |
|---|---|---|---|---|---|---|
| 01 | Vernier caliper | VernierCaliperController; cue 3 waits for `Clamped` | 0-1.6 The jaw opens. (1.37 s clip) | 1.6-3.3 Now it closes. (1.22 s clip) | 3.3-6.5 Contact fixes the measured diameter. *(event: clamped)* (2.23 s clip) | 6.5-12 Combine the main and Vernier readings. (2.53 s clip) |
| 02 | Micrometer screw gauge | MicrometerController (continuous 90 deg/s; reset on Play) | 0-3 The wire sits between anvil and spindle. (2.45 s clip) | 3-6 The thimble turns the screw. (1.78 s clip) | 6-9 The screw moves the spindle. (1.79 s clip) | 9-12 Read the sleeve and thimble scales. (2.26 s clip) |
| 03 | Ball on an inclined plane | InclinedPlaneController; cue 2 waits for `State.Finished` | 0-2.3 The ball speeds up. (1.67 s clip) | 2.3-5.5 It reaches the end stop. *(event: finished)* (1.84 s clip) | 5.5-8.5 Measure from the release mark. (1.82 s clip) | 8.5-12 Compare distance with time squared. (2.09 s clip) |
| 04 | Falling bob on the vertical pulley board | baked | 0-3 The thread holds the bob. (1.52 s clip) | 3-6 Watch the bar swing. (1.48 s clip) | 6-7.6 The bob falls. (1.41 s clip) | 7.6-12 The marks show its drop. (1.88 s clip) |
| 05 | Sliding friction | baked | 0-4 The cord links pan and block. (2.12 s clip) | 4-6 The pan pulls the cord. (1.61 s clip) | 6-9 Watch the block slide. (1.54 s clip) | 9-12 Use the pull at first slip. (1.82 s clip) |
| 06 | Rolling friction | baked | 0-4 A cord links pan and roller. (1.97 s clip) | 4-6 The pan moves down. (1.52 s clip) | 6-9 The roller turns as it moves. (1.90 s clip) | 9-12 Note the pull that starts rolling. (1.89 s clip) |
| 07 | Principle of moments | MomentsAnimation (half speed) | 0-1.75 Find the central pivot. (1.34 s clip) | 1.75-4 One weight tips it. (1.14 s clip) | 4-6 The other weight pulls back. (1.50 s clip) | 6-12 Changing distance restores balance. (2.04 s clip) |
| 08 | Simple pendulum | baked, 20 s | 0-2.1 Measure to the bob's centre. (1.66 s clip) | 2.1-4 Release from a small angle. (1.61 s clip) | 4-18 Count ten full oscillations. (1.98 s clip) | 18-20 Divide the time by ten. (1.52 s clip) |
| 09 | Hooke's law | baked | 0-3.4 Note the starting pointer position. (1.84 s clip) | 3.4-5.55 Load stretches the spring. (1.86 s clip) | 5.55-7.4 Read the extension. (1.62 s clip) | 7.4-10.5 The spring returns as load decreases. (2.66 s clip) |
| 10 | Buoyancy and density of a solid | baked | 0-3.8 First, read weight in air. (1.71 s clip) | 3.8-6.1 The solid lowers into water. (2.12 s clip) | 6.1-9 The scale reading drops. (1.55 s clip) | 9-12 The difference shows buoyancy. (1.66 s clip) |
| 11 | Density of water with a syringe | baked | 0-4 Start with the empty syringe. (1.81 s clip) | 4-8 Water fills the barrel. (1.60 s clip) | 8-10 Read the water volume. (1.52 s clip) | 10-12 Use the gain in mass. (1.60 s clip) |
| 12 | Specific heat capacity by calorimetry | baked | 0-3 The solid heats up. (1.27 s clip) | 3-7 The sample moves to the cup. (1.89 s clip) | 7-8.5 It drops in. (1.01 s clip) | 8.5-12 Heat passes to the water. (1.60 s clip) |
| 13 | Heating curve of ice and water | baked | 0-3 Ice warms toward zero degrees. (2.42 s clip) | 3-6 Melting ice stays at zero. (2.10 s clip) | 6-10 Liquid water now warms. (1.66 s clip) | 10.2-12 The water boils. (1.31 s clip) |

## Class 10

| ID | Title | Driver | Cue 1 | Cue 2 | Cue 3 | Cue 4 |
|---|---|---|---|---|---|---|
| 101 | Refraction through a glass slab | baked | 0-3 Two pins line up the ray. (1.91 s clip) | 3-5.3 Follow the ray to the glass. (1.69 s clip) | 5.3-8.5 It bends toward the normal. (1.74 s clip) | 8.5-12 It leaves parallel, shifted sideways. (2.64 s clip) |
| 102 | Refractive index of water with a concave mirror | baked | 0-3 The needle marks the dry position. (2.20 s clip) | 3-6 A thin water layer appears. (1.69 s clip) | 6-9 The needle position shifts down. (1.61 s clip) | 9-12 Compare the two measured distances. (1.92 s clip) |
| 103 | Critical angle of glass | baked | 0-2.45 Find the glass surface normal. (2.27 s clip) | 2.45-4.3 Light enters the glass. (1.69 s clip) | 4.3-5.8 Watch it exit. (1.02 s clip) | 7-12 Past the critical angle, it reflects inside. (3.08 s clip) |
| 104 | Deviation of light through a prism | baked | 0-3 Find the triangular glass prism. (2.12 s clip) | 3-5.2 This ray enters the prism. (1.83 s clip) | 5.2-9.3 The first face bends the ray. (2.19 s clip) | 9.3-12 The angle shows total deviation. (1.98 s clip) |
| 105 | Focal length of a convex lens by parallax | baked | 0-3 The object pin faces the lens. (2.16 s clip) | 3-6.5 The search pin moves into place. (1.91 s clip) | 6.5-9 The rays meet at the image. (1.64 s clip) | 9-12 Use both distances. (1.62 s clip) |
| 106 | Astronomical telescope | baked | 0-3 Two lenses share an axis. (2.11 s clip) | 3-6.3 The eyepiece moves into focus. (2.09 s clip) | 6.3-8.3 A real image forms. (1.51 s clip) | 8.3-12 The eyepiece magnifies the view. (2.08 s clip) |
| 107 | Compound microscope | baked | 0-3 The stage holds the specimen. (1.84 s clip) | 3-5.2 The objective adjusts. (1.69 s clip) | 5.2-7.6 The objective forms an image. (2.00 s clip) | 7.6-12 The eyepiece magnifies that image. (2.04 s clip) |
| 108 | Ohm's law | baked | 0-2.2 Find the two meters. (1.71 s clip) | 2.2-4.8 The key closes. (1.34 s clip) | 4.8-9 Watch both readings rise. (1.85 s clip) | 9-12 Their ratio stays constant. (1.98 s clip) |
| 109 | Resistors in series | baked | 0-2.3 Both resistors share one path. (2.08 s clip) | 2.3-4.5 The key completes the circuit. (1.89 s clip) | 4.5-9 The same current flows through both. (2.18 s clip) | 9-12 The two resistances add. (1.70 s clip) |
| 110 | Resistors in parallel | baked | 0-2.2 Find the two junctions. (1.64 s clip) | 2.2-4.7 Each branch has the same voltage. (2.28 s clip) | 4.7-9 Current splits at the junction. (2.00 s clip) | 9-12 The branch currents add. (1.36 s clip) |
| 111 | Galvanometer resistance by half deflection | baked | 0-2.2 Find the galvanometer needle. (1.53 s clip) | 2.2-5 Note the first deflection. (1.50 s clip) | 5-7.5 The shunt adds a path. (1.73 s clip) | 7.5-12 The deflection is halved. (1.70 s clip) |
| 112 | Magnetic field of a bar magnet | baked | 0-3 Find the magnet's north pole. (1.82 s clip) | 3-5 Watch the compass needle turn. (1.68 s clip) | 5-8 Each dot marks a position. (1.83 s clip) | 8-12 Follow the line toward south. (1.70 s clip) |

## Differences between the brief and the animation

- **01 Vernier**: The driver opens the jaw from 25.46 to 70 mm at 28 mm/s, which ends at 1.59 s. It then closes to 23.46 mm and clamps at about 3.25 s. The two motion windows are only 1.6 s each, so lines 1 and 2 are cut to 4-5 words. Line 3 also waits for `Clamped`, so on a slow frame rate it never runs ahead of contact. After the clamp, `ExperimentTapAnimation` holds the model until 12 s.
- **02 Micrometer**: The motion is one continuous turn with no discrete events. The cues move the eye from wire to thimble to spindle to scales. Play now resets the thimble (`MicrometerController.ResetDemo`), so every run starts from the same pose.
- **03 Inclined plane**: The ball covers 100 to 300 mm at 1.13 m/s², which takes 0.594 s of physics. Played at 0.25x, that is 2.38 s, after which `State.Finished` fires. The roll is therefore only about 2.4 s of the 12 s run. Lines 3 and 4 talk over a ball that is already at rest.
- **04 Pulley board**: Checked against the baked clip: the bob is at y=84 at 6.0 s and lands at y=23 at 7.5 s.
- **05 / 06**: These use the generic 3-9 s double-ease move. The load travels less than 1 mm before 4 s, so "pulls" starts at 4 s rather than 3 s.
- **07 Moments**: `MomentsAnimation` plays its internal 0-6 timeline at half speed, so all real times are double the script values.
- **08 Pendulum**: The run is 20 s, not 12. Line 2 starts at 1.8 s, before release at 3 s, so release happens during the line. Line 3 starts at 4 s, inside the first of the ten 1.5 s swings.
- **09 Hooke's law**: Load is applied 3-6 s; the first added weight appears at about 4.05 s. Unloading runs 6-9 s. The spring is still 80% stretched at 7.2 s, where line 4 starts.
- **10 Buoyancy**: The generator turns the scale needle across the whole lowering, so the reading starts falling at about 4 s, before the solid touches water. The solid enters at about 6.1 s and is fully under by about 7.1 s. This is an animation issue: the narration is correct, but students may notice the early fall. Fix it in the generator if wanted.
- **12 Calorimetry**: The brief's "The solid enters." became "The solid drops in." The trap door opens at 7.1 s and the pieces fall 7.3-7.8 s.
- **13 Heating curve**: Line 4 starts at 10.2 s so that steam is visible first.
- **103 Critical angle**: The internal angle sweeps from 35 to 50 degrees over 3-9 s. The exit ray is visible only from about 5.2 s until the critical angle (41.8 degrees) at about 5.81 s. The reflected ray grows from 6 s, so line 4 starts at 7.0 s and nothing is spoken from 5.8 to 7.0 s.
- **107 Microscope**: The virtual image starts growing at 6 s and is readable by about 7.5 s. Line 4 starts at 7.6 s.
- **108 Ohm's law**: The brief put the key line at 2.6 s, but by then the blade is 90% closed with only about 4 degrees of travel left. It moved to 2.2 s, when the blade is 65% closed.
- **All narrated models**: The 3D procedure label is hidden, because the screen caption replaces it.

## Tight windows

Every clip fits its window with the 0.15 s margin. The eight smallest spare times (window minus clip minus margin):
103.2 (0.01 s), 103.1 (0.03 s), 10.2 (0.03 s), 04.3 (0.04 s), 110.2 (0.07 s), 109.1 (0.07 s), 09.3 (0.08 s), 01.1 (0.08 s).
If a clip is ever re-recorded longer, the caption still shows and that cue is silent; nothing breaks.


## Voice clips (ElevenLabs)

- Voice "Sarang" (ElevenLabs library voice, South Asian English accent), model `eleven_multilingual_v2`, generated 2026-12-08 in seven takes and cut per line by silence detection.
- Mastering (scratchpad `master.py`): internal pauses over 90 ms shortened to 60 ms; tempo raised only where needed (up to x1.10 for slow lines, at most x1.15 where a line had to fit its window; only 103-1 and 103-2 exceed x1.10); light compression and a limiter; every clip mastered to -18 LUFS (measured -18.6 to -17.8), peaks at or below -1.3 dBFS; 30 ms lead-in and 50 ms tail of silence so no word is clipped.
- Files: 100 mono 16-bit 44.1 kHz WAVs in `Assets/Resources/Narration/`. `Assets/Editor/NarrationAudioImport.cs` imports them as mono Vorbis (quality 0.6, 22.05 kHz, decompress on load, Normalize off so the loudness matching is kept).
- Lines re-voiced to fit or to read better after measuring: 01-1, 01-2, 02-1, 06-1, 08-3, 08-4, 09-2, 09-3, 12-3, 101-4, 103-3, 103-4, 105-1, 106-3, 109-1, 110-1, 110-2, 112-2. The catalog captions match the spoken words.
- Licence: generated on the ElevenLabs free tier, which does not include a commercial licence. Re-generate on a paid plan (same file names) before a commercial release.
- To replace the voice: keep the file names, re-run PhyXara > Validate Narration.
