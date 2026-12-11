# PhyXara AR narration master prompt

## Task

Build an English narration feature for PhyXara's live book scanning AR experience. A Class 9 or Class 10 student should be able to point the phone at a supported diagram, play the model, and understand what is happening as they watch. Give them an immediate way to silence the voice, stop the demonstration, read about the experiment at their own pace, and replay from the start.

Use the current Unity and Vuforia project, the existing React Native Android host, and the saved scenes in this repository. Work from the model the student will actually see. Treat the scripts below as production copy drafts: check the physics, watch each complete animation, adjust wording to fit its visible actions, then record and verify the final lines.

## Scope and decisions

- **Coverage:** All 25 live AR experiments. Class 9 uses Unity reference IDs 01–13 and Class 10 uses IDs 101–112. The IDs identify scene models and can differ from printed experiment or page numbers.
- **Language:** English, suitable for students around ages 14–16. Use the same English narrator and terminology across both classes.
- **Playback:** The model runs continuously at its intended pace. An explanation accompanies each teaching step and never makes the animation wait. Voice begins only after a student starts an experiment.
- **Voice preference:** Show **Voice on** the first time. Save the student's choice locally and use it in both classes on later scans, AR visits, and app launches. Treat the preference and current clip as separate state.
- **Interaction defaults for this brief:** Bundle one English clip per teaching step for offline use. Turning voice off stops the active clip immediately. Turning it on during a run joins at the next cue, with no catch-up speech. **Stop** ends the run. **Details** opens experiment-specific text for slower study.
- **Boundary:** Put the new controls in live AR. Use audio output only, with local clips and a preference stored on the device. The existing scene and bridge provide the model and session lifecycle for this feature.

## What the student sees and does

1. **Scan.** Give a short visual prompt such as “Point at an experiment diagram.” Let the current model reveal finish. Scanning and the reveal are quiet. Keep the voice setting discoverable before first playback so a student can silence it in class.
2. **Start.** When the model is ready, show **Play** and keep the existing tap on the model as another way to start. Show the experiment's student-facing title near the controls. The first cue explains where to look as the demonstration starts.
3. **Follow.** Use one readable caption area with the current step number and its English line. A student should be able to look from the caption to the relevant part without reading a paragraph. Labels for apparatus parts are a separate control. Captions remain available with voice off, labels hidden, audio unavailable, or the phone volume down.
4. **Control sound.** Place a labeled **Voice on** or **Voice off** button where it is easy to find without opening a menu. Use the words as well as any speaker icon. Update the state visibly as soon as it changes. If the student turns voice on mid-step, the next scheduled cue is their first spoken line. The model and caption continue from the current point.
5. **Stop when needed.** Put **Stop** in the same primary control position as **Play** while the run is active. Tapping it cancels this run, cuts speech immediately, clears the running step caption, and puts the model into its normal stopped state. Use the existing stop behavior for each model and make the next Play start from that demonstration's authored opening state. Preserve the student's voice setting, viewing angle where supported, and access to Details. Use a brief state such as “Stopped” beside **Play** when it helps. Do not use an audio alert or a confirmation for a routine Stop.
6. **Read Details.** Make **Details** available once the model is ready, including while playing, after Stop, and after completion. Use a compact, scrollable panel with the experiment title, what to watch, why it happens, and how to read the result. Include one short check question with its answer. Keep the content pinned to that experiment so it stays usable if the camera moves off the page. Keep Close, Voice, and the active run's Stop reachable. Opening and closing Details neither starts a run nor interrupts an active run. The card is text, so it can be read with speech muted or after stopping.
7. **Finish and revisit.** Offer **Replay** after the last step. Keep the final takeaway readable and respect the current Voice choice on replay. If the trackable is lost, show how to get back to the diagram. When it returns, wait for the student's next Play. Do not restart aloud just because the camera reacquired the target.

### Control layout and accessibility

- Extend the existing Unity UI beside **Show labels** and **Reset view**. Give Play, Stop, and Replay one consistent location. Keep Voice easy to reach and give Details a secondary position. On a narrow screen, wrap controls or use a second compact row before narrowing the touch areas. Account for the camera view, system inset, and the host app's back button.
- Use short lines, a steady caption position, and a solid or sufficiently opaque backing. Check that normal text reaches a contrast ratio of at least 4.5:1 against that backing. Check labels and measured touch areas on a real phone, including the Android recommendation of at least 48 × 48 dp for interactive controls. [WCAG contrast guidance](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum) · [Android accessibility guidance](https://developer.android.com/guide/topics/ui/accessibility/apps)
- Give every control a meaningful accessible name, an action, and an announced state where applicable. The name and state should distinguish “Voice, on” from “Voice, off.” Provide a focusable Play control so a learner does not have to hit a small 3D object. Test caption legibility at larger text sizes and focus order in the embedded Android Unity view. Use the existing accessibility path if one exists. Unity's mobile accessibility API is available if the current Canvas has no screen reader exposure. Verify TalkBack on device before claiming support. [Unity mobile accessibility](https://docs.unity3d.com/6000.0/Documentation/Manual/mobile-accessibility.html)
- Keep announcements predictable. Announce a change the learner makes, such as the Voice state or entering Details. Do not announce every timed caption through TalkBack over the prerecorded line. Make captions and the full Details text available at the student's request.
- Keep touches on UI in the UI. Tapping a control, scrolling Details, dragging the model, or pinching to zoom should not turn into an unintended Play or Replay. Try it one-handed in portrait with the camera moving.

### Behavior when something interrupts the lesson

| Situation | Animation and visual feedback | Narration |
| --- | --- | --- |
| First launch, scan, or reveal | Show the current scan or ready state. Set Voice to on when no saved value exists. | Silence until a deliberate Play or model tap. |
| Start with Voice on | Begin at the authored start. Show the first caption as its cue begins. | Start the first matching clip. |
| Start with Voice off | Use the same motion, timing, captions, and controls. | Stay silent throughout the run unless Voice is enabled later. |
| Turn Voice off while someone is speaking | Keep the same step and playback position. Show **Voice off** and save it. | Cut the current clip. Do not queue it for later. |
| Turn Voice on halfway through a step | Show **Voice on** and save it. Keep the same step and playback position. | Wait for the next eligible step. If this is the last step, the next narration is on Replay. |
| Turn Voice off and on rapidly | The button and saved setting reflect the final action. | No clip may restart within the same step. Each cue gets at most one playback attempt per run. |
| Tap Stop during a sentence | End the run and show **Play**. Keep a visible Details card open for the selected experiment. An ordinary stopped pose may differ by driver. | Stop now. Discard pending cues. Do not speak the word “stopped” or finish the sentence. |
| Open or close Details while playing | Keep the animation running at its current pace. The student can tap Stop if they prefer to read without motion. | Follow the animation and current Voice setting. Details never queues another voice. |
| Read Details after Stop or completion | Show the selected experiment and its worked idea. Keep Play or Replay available when its model is ready. | Stay silent until a new run starts. |
| Replay or deliberately restart the same model | Start visual time at the authored beginning and reset the step counter. | Stop any previous clip first. Start a fresh first cue if Voice is on. |
| See two supported diagrams | Maintain the current playback target. A second target merely coming into view should not steal the controls. | At most one narration source can speak. |
| Deliberately start a different ready model | Validate the new target, finish stopping the old run, and switch the title, controls, and caption together. Close Details for the old model on this transfer. | Cancel all work associated with the old run before starting the new one. |
| Camera loses the current target | Cancel playback using the existing model lifecycle. A brief guidance message can avoid display flicker during small tracking changes. If Details is open, keep its title and text pinned. Disable its Play or Replay while its target is unavailable. | Stop on loss, even during a brief dropout. The reveal's visual grace period is separate. |
| Target is found again | Restore controls when the model is ready. The learner starts a fresh run. | Stay silent until that run starts. |
| Navigate back, close AR, disable the target, or unload the scene | End any run and clear its AR UI state. Unity may remain in memory. | Stop immediately. A stale timer, callback, or scene reference must never speak after exit. |
| App goes to background, loses audio focus, or audio output is interrupted | On background or session pause, end the run and return to a ready state after tracking resumes. If only audio is interrupted and the animation continues, leave captions live. | Stop at interruption. With audio restored mid-run, rejoin at the next valid cue if Voice is on. Never resume an old sentence. |
| Clip cannot load or is absent | Keep animating, caption the step, and allow Details. Record the asset failure where developers can find it. | Skip the clip. If the data arrives late, never start the old line over a newer scene or step. |
| Clip is too long or a frame crosses several cue boundaries | Display the current step for the actually displayed state. Rework long lines in authoring before release. | Never play a backlog. If a cue cannot finish in the remaining usable window, keep it silent and proceed to the next eligible cue. |
| Last step, then end | End once, leave the useful result visible in the normal completion pose, and show **Replay**. | Finish the last line within the run. Cancel any overrun so there is no speech after completion. |

**Scenario to walk through with a student.** They scan Ohm's law and tap Play. The voice directs their eyes to the meters, the switch closes, and both needles start moving. They tap Stop halfway through an explanation. It goes quiet at once. They open **Details** and read why the voltage divided by the current stays constant in this example. They turn Voice off and replay while a classmate is speaking nearby. The captions still guide them. They turn Voice on during a later step and hear only the next matching line. The next day, the app remembers the last setting they chose.

**Scenario for a fast experiment.** A student watches the inclined-plane ball reach the physical end stop. The model enters its result hold, giving the voice a moment to point out the start mark and what to compare. If the student taps the **Stop** button, that action cancels the run and its remaining lines. They can still open **Details** to read why distance scales with time squared, lower the phone from the diagram while reading, then point it back and start fresh.

## English voice direction

### Narrator and delivery

- **Role:** A patient physics teacher beside the student, speaking to one learner. Use natural adult speech and clear English understood by a multilingual classroom. Choose a narrator for intelligibility and consistency. A familiar local English accent is welcome when articulation is clear. Use a recorded voice with permission for in-app distribution, or an appropriately licensed synthetic voice rendered to files during production.
- **Tone:** Calm, curious, precise, and warm. Speak with the interest of someone watching the result with the student. Avoid a sales voice, theatrical excitement, jokes at the student's expense, baby talk, or a flat recital of every label.
- **Performance by moment:** Begin with a calm point of attention. Use modest emphasis on the action word when something starts moving. At the result, slow slightly on the word that explains the change. Leave brief natural spaces for the student to watch. Use a steady level across experiments so switching targets never surprises the listener.
- **Pace:** Use roughly 120–145 words per minute as a starting audition range. In a three-second window, aim for one short clause of roughly five to seven short words. Use fewer words for technical terms or windows under two seconds. Trust the measured length of the actual take, including pauses, over a word count. Shorten the script before speeding up the narrator.
- **Point to the model:** Put the visible object or action early in each line. Prefer “The pan pulls the cord” over a generic instruction such as “Observe what happens now.” Avoid fixed screen directions such as “the part on your left” since the model may be rotated. Give the student's eye one object or relationship at a time.
- **Use a repeatable sequence:** Orient the student, point out the change, then give the useful conclusion. A cue can describe a result during the visual hold at the end. A cue before a fast event can direct attention using “Watch the exit ray.” An observation such as “The bob falls” should coincide with the fall.
- **Give formulas room:** Speak “voltage divided by current,” “time squared,” and “five millilitres” naturally. Put the mathematical form and variable definitions in Details. For a value the student should compare, verify that the displayed reading and spoken value agree. Say the unit as part of the same phrase. Use “millimetres” for lengths and “newtons” for forces.
- **Agree on technical pronunciation:** Audition *Vernier*, *micrometer*, *fulcrum*, *calorimeter*, *parallax*, *rheostat*, *ammeter*, *galvanometer*, and *refraction* in complete lines. Choose a consistent classroom pronunciation before recording the full set. For example, use “my-KROM-ih-ter” for the instrument and say “micrometres” clearly if referring to the unit. For named letters, say “R one” or “O C” when a letter must be spoken. Keep reading metrics, cue numbers, and delivery directions out of the clip.
- **Describe what is actually visible:** Some book tasks are represented by a fixed demonstration. Say “Compare the readings” when the model shows only one example. Never say the student has repeated a trial, turned a real control, or obtained a measured value unless the app depicts it. Keep educational examples and the conditions for each formula in Details.

### How the voice should sound in specific moments

| Moment | Performance direction | Example |
| --- | --- | --- |
| Orient the learner | Use a steady, inviting first phrase. Put slight emphasis on the object the learner should locate. | “Find the central **pivot**.” |
| Fast motion | Enter promptly when the action is visible. Use a short phrase and a clean final consonant. Give the model a moment of silence after it. | “The bob **falls**.” |
| A scale settles | Let the voice settle too. Emphasize the quantity the learner can compare. | “Contact fixes the measured **diameter**.” |
| Rays change direction | Speak clearly and evenly. Let the starting point of the cue direct the eyes to the bend. | “It bends toward the **normal**.” |
| Two readings change together | Give balanced stress to the relationship. Let the technical explanation sit in Details. | “Their **ratio** stays constant.” |
| Stop, mute, or movement away from the page | End the current voice immediately. Leave the explanation accessible in Details and let the visible control confirm the action. | Quiet after the tap. The button changes to **Play** after Stop. |

### Clip and caption production

1. Pick a reference voice from these three audition moments: a fast **“The bob falls”** in the pulley board, a calm **“The eyepiece magnifies the view”** in the telescope, and a result **“Their ratio stays constant”** in Ohm's law. Check them over actual animation and on a phone speaker at a moderate device volume.
2. Record each approved line as its own clean mono asset. Keep the same recording chain, short unobtrusive leading and trailing silence, similar perceived loudness, and no clipping. Use a lossless source suitable for re-editing, then choose Unity mobile import settings based on measured build size, first-play latency, sound quality, and memory. Keep music and sound cues out of narration clips. [Unity Audio Clip import reference](https://docs.unity3d.com/6000.0/Documentation/Manual/class-AudioClip.html)
3. Name files by the unique Unity reference and step, for example `ar_en_108_03.wav`. Record the actual transcript, clip duration, cue trigger, and end of its usable window together. Keep the displayed caption faithful to the voice. Unit symbols or numerals may make the caption easier to scan while preserving the spoken meaning.
4. Set a small timing margin for each clip, such as 150–250 ms where possible. Check onset and the last audible word on the imported clip, not just in the recording project. Rewrite a rushed or crowded line and move the explanation into Details. Preserve the visual runtime.
5. Review the set in sequence as well as individually. Listen for cut-off consonants, sibilance, volume jumps, repetitive phrasing, and stress on the wrong words. Playback must be clear on the phone speaker as well as headphones. Test with airplane mode so offline coverage is demonstrated.

## Technical implementation

### Inspect current code before editing

| Area | Starting point | What to verify |
| --- | --- | --- |
| Model tap, reveal, playback, captions, and tracking loss | `AR mode class 9/Assets/Scripts/ExperimentTapAnimation.cs` | The shared controller already starts, stops, and tracks elapsed playback. Captions currently divide model duration evenly. Replace the equal-division rule for authored cues while keeping a safe caption fallback for older data. |
| AR controls | `AR mode class 9/Assets/Scripts/ExperimentLabelButton.cs` | The toolbar uses uGUI and a safe area. The current lookup selects a model that can toggle labels. Select the playback model by ready or playing state independently of label availability. Preserve the existing rules for Labels and Reset view. |
| Class 9 data and visuals | `Assets/Editor/ExperimentProcedureSetup.cs`, `Assets/Scripts/ReferenceExperimentModel.cs`, `Assets/Editor/BakeReferenceExperiments.cs` under the Unity project | Match IDs 01–13. Inspect the saved scene or clip as well as the generator. Read the Vernier, micrometer, inclined plane, and moments drivers for events or watchable phases. Most demos are authored for 12 seconds. The pendulum is 20 seconds. |
| Class 10 data and visuals | `Assets/Scripts/Class10Book.cs`, `Assets/Editor/Class10Setup.cs`, `Assets/Scripts/Class10OpticsModels.cs`, `Assets/Scripts/Class10ElectricalModels.cs` under the Unity project | Match IDs 101–112. The setup uses 12-second runs. Use named ray or apparatus changes from the actual timeline and preserve the verified book mapping. |
| Standalone and mobile scenes | `Assets/Scenes/SampleScene.unity`, `Assets/Scenes/PhyXaraMobile.unity`, `Assets/Editor/MobileARSetup.cs` under the Unity project | Wire data through the authoring/setup path that survives scene regeneration and Android export. Both scenes must resolve the same content by reference ID. Keep scene changes narrow if there is unrelated work in progress. |
| Android host and lifecycle | `Assets/Scripts/Bridge/RNBridge.cs`, `Assets/Scripts/Bridge/VuforiaMobileSession.cs` under the Unity project, and `Mobile/src/unity/UnityHostScreen.tsx` | Verify every live AR entry and exit. Some bridge play and stop messages call lower-level controllers directly. Route live AR commands that are actually used through the same model playback path as a tap. Preserve preview and practical controls. Session `stop` is distinct from the in-AR demonstration **Stop** button. |

### Data and synchronization

- Use one editable source of narration data keyed by the stable reference ID. Each record needs the student-facing title, Details text, and ordered cues. Each cue needs an explicit playback position in seconds or a supported driver event, its transcript and caption, and the bundled clip reference. Include the expected end of the usable cue window in authoring data or verification evidence. The scene installer can assign the same data record to both instances of a reference.
- Use a single authoritative playback position or phase for the visuals, captions, and audio. For baked clips, align the authored timestamps to the visual clip or to the shared clock verified against it. For variable motion, use a reliable existing event such as a clamp or roll completion, or a small check against live driver state. Avoid a second clock that can keep ticking while the visual driver has stopped. Use a fixed-time teaching cue only where the visibility of the referenced result is known.
- Validate exactly when student-facing movement becomes readable, not just the first keyframe. Capture a replay showing the moment each marker becomes visible. In some models the steps are about different aspects of the same continuous event. A brief instruction can point ahead to an upcoming action. The action and the explanation must still make sense together in the recorded run.
- Use one session-level, non-spatial narration AudioSource with looping and automatic playback disabled. Use an explicitly assigned clip and a playback method that can be cancelled immediately. Reuse the scene's existing working audio listener. Check both scenes and the embedded player for audible output and duplicate listeners. Route through an existing dialogue channel if the project has one. [Unity 6.0 AudioSource](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AudioSource.html)
- The current ready or playing model owns the UI for that run. Choose the current playing target first, then the last selected ready model, then a deterministic ready target. One deliberate switch transfers ownership. A pinned Details card retains its experiment label and text through tracking loss and cannot control the wrong model.
- Read Voice once per app session and store its most recent value with the existing preferences mechanism, or Unity `PlayerPrefs` for this Unity-only setting. Save on user action so an immediate back, app pause, or cold relaunch does not lose it. Do not touch settings for unrelated features. [Unity 6.0 PlayerPrefs](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html)
- Keep one active run and use its identity when accepting steps or audio callbacks. Starting, stopping, completing, losing tracking, going to background, switching targets, and closing AR must invalidate the old run. Apply Stop and Voice off before accepting any competing cue for that run. A lossy frame can advance directly to the currently visible step. If the step has already been consumed, its window has passed, or there is too little time to finish, leave that cue silent. Never rewind the visuals or stack speech to compensate.
- Present the current caption even if the audio does not start. Prepare the active experiment's short clips in time for Play without stalling camera input. Don't introduce blocking work on a cue boundary or re-scan the Unity scene every frame to find a speaker. A missing clip is safe at runtime and still fails release coverage validation.
- Treat Stop and completion as different exits. A cancelled run leaves the normal stopped state and a fresh Play. A completed run keeps the normal final pose, takeaway, and Replay. If a custom driver retains its pose on Stop, verify that its next AR demonstration starts at the authored opening state. Use a small demo-specific reset if necessary. Do not call a practical-mode reset to prepare an AR replay. Use the session host and Unity app lifecycle for cleanup in addition to per-target loss. [Unity 6.0 OnApplicationPause](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnApplicationPause.html)

### Work in this order

1. Map every live target to the saved model, reference ID, runtime driver, and visible demonstration. Use the actual device flow as the baseline. List differences between the visual animation and the journal before finalizing language.
2. Build the shared controls, cue handling, persistence, and interruption behavior. Exercise one driver-based example such as the Vernier or inclined plane and one baked example such as Ohm's law. Use these to check the timing method and audition voice without narrowing release coverage.
3. Review and record all 25 experiments. Bind each reference's captions, Details, and clips at authoring time. Run the existing scene setup and verify the generated mobile scene can still resolve all content. Keep speaker settings and lifecycle handling shared.
4. Validate the full catalog, then test the real Android build. Fix mismatched visual anchors, late audio, missing content, difficult pronunciation, and controls that crowd the camera. Only claim the device behavior verified by a real device pass.

## Experiment scripts and Details

Each experiment below has four short draft lines. The bold lead for each line defines the intended visible cue or teaching beat. Keep all four teaching steps or document an equivalent sequence when the saved animation differs. Read the **Details** copy silently in the panel. Expand it only where the student needs context to interpret the result. The **Check** is a short reflection with an answer, not a scoring task.

Use `t = 0` for the start of the experiment after reveal. Where an authoring landmark includes seconds, it comes from an animation generator or known driver behavior and is a starting point for rehearsal. Measure the version saved in both scenes before setting production cue times. Figures shown in these demonstrations are examples unless an actual reading is exposed and confirmed.

### Class 9 / 01 — Vernier caliper

1. **Sliding jaw starts to open.** “Watch the sliding jaw open.”
2. **The jaws approach the cylinder.** “The outer jaws enclose the cylinder.”
3. **The driver reaches its clamped state.** “Contact fixes the measured diameter.”
4. **The jaws hold while scales can be read.** “Combine the main and Vernier readings.”

**Details.** The cylinder's outside diameter is the gap between the outer jaws when they just touch it. Take the main-scale reading immediately before the Vernier zero. Add the number of the aligned Vernier division multiplied by the instrument's least count. A real reading also needs correction for any signed zero error. On replay, watch how the sliding jaw sets the gap before you look at either scale.

**Check.** Which jaws measure this cylinder's outside diameter? The larger outer measuring jaws.

**Timing check.** Use the actual clamped state or the existing jaw event for contact. The jaw gap and clamp timing can differ from a quarter of the full demo. Let the final two cues use that held view.

### Class 9 / 02 — Micrometer screw gauge

1. **The wire and fixed anvil are visible.** “The wire sits beside the anvil.”
2. **The thimble's rotation becomes visible.** “The thimble turns the screw.”
3. **The spindle's axial movement is clear.** “The screw moves the spindle.”
4. **The sleeve and thimble graduations can be compared.** “Read the sleeve and thimble scales.”

**Details.** One complete turn moves the spindle by one screw pitch. The circular divisions let you read a fraction of that turn. For a real measurement, add the sleeve reading to the aligned thimble division multiplied by the least count, then correct for zero error. The ratchet helps apply a repeatable measuring force when the faces meet the wire.

**Check.** Why can a small rotation measure a small distance? Only a fraction of the screw pitch moves the spindle.

**Timing check.** The current driver turns the thimble and moves the spindle together. Use successive points of attention in that continuous motion. Describe contact only if an animation actually demonstrates it. Replaying should give students the same initial view of the scales.

### Class 9 / 03 — Ball on an inclined plane

1. **Ball releases from the marker.** “The ball speeds up.”
2. **The driver reaches its finished state at the end stop.** “It reaches the end stop.”
3. **The ball rests where the distance scale is visible.** “Measure from the release mark.”
4. **Use the held result for the takeaway.** “Compare distance with time squared.”

**Details.** The ball gains speed as it rolls down a fixed incline. If it starts from rest and its acceleration is constant, distance from the release point is proportional to elapsed time squared, written as `s ∝ t²`. Measure distance from the start marker to the end point. The demonstration may play in slow motion, so use the simulation's physical time or an explicitly labeled illustrative example for calculations.

**Check.** With the same constant acceleration from rest, what happens to distance when time doubles? It becomes four times as large.

**Timing check.** The brief rolling action can finish well before the procedure caption sequence. Bind the stop cue to the actual driver result and use the held scene for observation and interpretation. Do not time the ball from the caption transitions.

### Class 9 / 04 — Falling bob on the vertical pulley board

1. **Vertical board and suspended bob are visible.** “The thread holds the bob.”
2. **The bar begins its illustrative oscillations.** “Watch the bar swing.”
3. **The bob releases and drops.** “The bob falls.”
4. **The bob reaches the lower mark.** “The marks show its drop.”

**Details.** The bar's oscillations provide a time reference in this practical. The two marks identify the upper and lower positions used to read the vertical drop. The journal relates the timing and the fall height to an estimate of gravitational acceleration, `g`. The animation shows the order of events and the reference points. Its playback seconds are illustrative.

**Check.** Which distance describes the fall? The vertical gap between the bob's start and end marks.

**Timing check.** Look near 3 seconds for the bar motion and near 6 seconds for release in the generator. The falling phase is short. Keep that cue to one clear phrase and use the final hold for the measurement explanation.

### Class 9 / 05 — Sliding friction

1. **Block, cord, and hanging pan are present.** “The cord links pan and block.”
2. **Pan begins to move down.** “The pan pulls the cord.”
3. **The block visibly slides across the table.** “Watch the block slide.”
4. **The demonstration holds the moved block.** “Use the pull at first slip.”

**Details.** At first, static friction balances the pull on the block. Once the pull reaches the largest static friction the surface can provide, the block starts to slide. The practical estimates that threshold from the total hanging load needed to start motion. Adding load to the block can raise the threshold by pressing it more firmly against the table.

**Check.** Which reading estimates limiting static friction? The pull at the point where the block just starts moving.

**Timing check.** The pan and block move together in the baked demonstration. The second and third cues direct attention to different parts of that motion. Use Details to explain the real lab's incremental weights.

### Class 9 / 06 — Rolling friction

1. **Roller, pan, and connecting cord are visible.** “A cord pulls the roller.”
2. **The hanging pan descends.** “The pan moves down.”
3. **The roller's rim clearly turns while its centre moves.** “The roller turns as it moves.”
4. **Hold the final position for interpretation.** “Note the pull that starts rolling.”

**Details.** The roller both turns and travels along the table. The practical finds the smallest pull that sets it rolling on this surface. A block in the sliding-friction demonstration moves without rolling. Compare the two types of motion while keeping in mind that the measured pull depends on the surfaces and loading.

**Check.** What tells you the roller is rolling? Its centre moves while the rim turns.

### Class 9 / 07 — Principle of moments

1. **The pivot marker is identifiable.** “Find the central pivot.”
2. **The first weight visibly tips the rod.** “One weight tips it.”
3. **The opposite weight appears.** “The other weight pulls back.”
4. **The second weight moves and the rod levels.** “Changing distance restores balance.”

**Details.** A moment is the turning effect about a pivot. Its size is force multiplied by the perpendicular distance from the pivot to the force's line of action. A balanced rod has equal total clockwise and anticlockwise moments. For two vertical hanging weights, compare each weight multiplied by its horizontal distance from the pivot.

**Check.** Can a smaller weight balance a larger one? Yes, if its distance from the pivot is large enough to produce the same turning effect.

**Timing check.** The moments driver moves through its internal timeline at half speed. Verify the visible timings rather than copying the internal phase numbers directly into the narration data.

### Class 9 / 08 — Simple pendulum

1. **Thread and bob are visible while the bob moves to a small angle.** “Measure to the bob's centre.”
2. **The bob starts the first full oscillation.** “Release from a small angle.”
3. **The bob continues through repeated swings.** “Count ten complete swings.”
4. **The tenth oscillation ends.** “Divide by ten.”

**Details.** The length of the pendulum is the distance from its pivot to the centre of the bob. One full oscillation takes the bob away from a reference position and back through that position in the same direction. Dividing the time for ten complete oscillations by ten gives the period. With a small swing, a longer pendulum generally has a longer period.

**Check.** If ten complete oscillations take 15 seconds on a timer, what is the period? 1.5 seconds per oscillation.

**Timing check.** This model uses a longer run. The generator displaces the bob for about 3 seconds, then illustrates ten oscillations across about 15 seconds. Save the calculation cue for the final hold and keep the spoken line short.

### Class 9 / 09 — Hooke's law

1. **Pointer rests at its starting mark.** “Note the starting pointer position.”
2. **More load appears and the coil stretches.** “Added load stretches the spring.”
3. **Pointer displacement is easy to see.** “The pointer shows extension.”
4. **The spring shortens as load decreases.** “The spring returns as load decreases.”

**Details.** Extension is the increase in length from the original reading. Within the spring's proportional range, added force and extension are proportional, written as `F = kx`. Here `k` is the spring constant and `x` is extension. On a graph of force against extension, the slope is `k`. The pointer helps you compare the same reference before and after adding a load.

**Check.** If the force doubles within the proportional range, what happens to the extension? It doubles.

**Timing check.** For the baked version, look for loading from about 3–6 seconds and unloading from about 6–9 seconds. Check the pointer cue has room before switching to the return.

### Class 9 / 10 — Buoyancy and density of a solid

1. **The air reading is visible.** “First, read weight in air.”
2. **The second suspended sample lowers toward the water.** “The solid lowers into water.”
3. **The needle changes as immersion becomes visible.** “The scale reading drops.”
4. **Air and immersed readings can be compared.** “The difference shows buoyancy.”

**Details.** Water exerts an upward force on an immersed solid. Subtract the immersed scale reading from the weight in air to estimate the buoyant force. For a fully submerged solid hanging freely, the displaced water occupies the solid's volume. In this model, compare the two force readings without confusing the immersed apparent weight with the solid's mass.

**Check.** If a solid reads 50 newtons in air and 30 newtons when immersed, what is the buoyant force in that example? 20 newtons.

### Class 9 / 11 — Density of water with a syringe

1. **The empty barrel is visible.** “Start with the empty syringe.”
2. **The plunger moves and the water fills the barrel.** “Water fills the barrel.”
3. **The final level can be compared with the scale.** “Read the water volume.”
4. **Hold the volume view and explain the quantity to use.** “Use the gain in mass.”

**Details.** The empty syringe's mass includes the barrel and plunger. Subtract that mass from the mass of the same filled syringe to get the water's mass. Divide by the volume of water read on the barrel. If the practical example contains five millilitres, divide by five millilitres and express mass per millilitre. The AR fill demonstrates volume; it does not supply a scale reading unless the model includes one.

**Check.** Why subtract the empty syringe mass? It removes the mass of the apparatus and leaves only the mass of the water.

### Class 9 / 12 — Specific heat capacity by calorimetry

1. **The solid's temperature increases in the heater.** “The solid heats up.”
2. **The sample moves toward the calorimeter cup.** “The sample moves to the cup.”
3. **The solid enters the water.** “The solid enters.”
4. **Stirring and the increasing water temperature are visible.** “Heat passes to the water.”

**Details.** The warmer solid transfers energy to the cooler water and cup. Their temperatures approach a common value. The starting temperatures, final temperature, and masses are used to estimate the solid's specific heat capacity, which is energy needed per kilogram for each degree of temperature rise. A realistic calculation includes the cup's heat capacity and considers energy lost to the surroundings.

**Check.** What direction does the energy transfer take? From the hotter solid to the cooler water and cup.

**Timing check.** The generator heats the solid during the opening seconds, animates the drop near 7.3 seconds, and warms the water after about 8.3 seconds. Use an especially short drop cue and tune it against the actual transfer. Keep the explanation about the simulation visible in Details.

### Class 9 / 13 — Heating curve of ice and water

1. **The ice thermometer rises toward the melting point.** “Ice warms toward zero degrees.”
2. **Ice visibly melts while its reading stays steady.** “Melting ice stays at zero.”
3. **The liquid water's temperature rises.** “Liquid water now warms.”
4. **Steam appears in the boiling phase.** “The water boils.”

**Details.** Near standard atmospheric pressure, pure ice melts at 0 °C and pure water boils near 100 °C. The flat sections of the ideal heating curve occur during a change of state. Energy is still going into the material while its temperature stays nearly steady. Between those changes, added energy raises the temperature.

**Check.** Why can ice keep melting without a rise in temperature? Energy goes into changing the ice to liquid water.

**Timing check.** The authored landmark windows are approximately 0–3 seconds for ice warming, 3–6 for melting, 6–10 for liquid warming, and 10–12 for boiling. The last line has about two seconds. Put the boiling-point condition in Details instead of saying a longer line over the end.

### Class 10 / 101 — Refraction through a glass slab

1. **Glass slab, first pins, and normal are visible.** “Two pins line up the ray.”
2. **The incident ray is drawn toward the slab.** “Follow the ray to the glass.”
3. **The ray inside the slab begins to show.** “It bends toward the normal.”
4. **The ray leaves and its sideways shift becomes clear.** “It leaves parallel and offset.”

**Details.** The normal is the line perpendicular to the slab face. Look for the ray bending toward that line as it enters glass from air and away from it as it returns to air. With parallel faces and air on both sides, the emerging ray runs parallel to the incoming direction with a sideways shift. The ratio `sin(i) / sin(r)` gives the glass's refractive index relative to air, using the incident and refracted angles from the normal.

**Check.** Can the exiting ray be parallel to the incoming ray and still follow a different line? Yes. The sideways shift changes its position.

### Class 10 / 102 — Refractive index of water with a concave mirror

1. **The needle stands at the dry reference position.** “The needle marks the dry position.”
2. **The water layer appears over the mirror.** “A thin water layer appears.”
3. **The needle moves to the apparent centre.** “The needle position shifts down.”
4. **The model shows the radius comparison.** “Compare the two measured distances.”

**Details.** With the dry mirror, the needle and its reflected image can be aligned without parallax. They appear to stay aligned when viewed from slightly different positions. After adding water, refraction shifts the apparent matching point. Compare the distance from mirror pole to dry point, `OC`, with the distance to wet apparent point, `OA`. The practical estimates the refractive index as `OC / OA`. The mirror itself keeps the same shape. [Concave mirror method](https://ncert.gov.in/division/dek/pdf/Manual_Secondary_Stage_Physics_Laboratory_Kit-11%2612_EN.pdf#page=178)

**Check.** What changes when water is added? The apparent matching position changes because the light crosses the water surface.

### Class 10 / 103 — Critical angle of glass

1. **The glass-to-air face and its normal are identifiable.** “Find the glass surface normal.”
2. **The first ray enters the prism.** “Light enters the glass.”
3. **The internal ray approaches the boundary and the exit ray appears briefly.** “Watch the exit ray.”
4. **The reflected ray inside the glass becomes clear.** “Beyond that angle, light reflects inside.”

**Details.** Measure the angle inside the glass from the normal to the glass–air boundary. At the critical angle, the refracted ray would run along the surface. At a larger angle, there is total internal reflection at that boundary. For the model's illustrative index of about 1.50 in air, the critical angle is about 42 degrees. Other glass indices give different values.

**Check.** Is the critical angle measured from the surface or from the normal? From the normal.

**Timing check.** The exit ray changes fast. Cue the student to look just before it is clear instead of fitting a long sentence into the moment it disappears. Describe total internal reflection only once the inside reflection is visible.

### Class 10 / 104 — Deviation of light through a prism

1. **Triangular prism and tracing setup appear.** “Find the triangular glass prism.”
2. **Incident ray reaches the first face.** “This ray enters the prism.”
3. **The internal path becomes visible.** “The first face bends the ray.”
4. **Emergent ray and deviation arc are visible.** “The angle shows total deviation.”

**Details.** Refraction at the two faces changes the ray's overall direction. Deviation is the angle between the outgoing direction and the direction the incoming ray would have continued. The model shows a particular ray path. In the practical, you compare different incident angles to find the smallest deviation. For the minimum-deviation path in the same surrounding medium, the incident and emergent angles match.

**Check.** Which two directions define the deviation angle? The original direction and the outgoing direction.

### Class 10 / 105 — Focal length of a convex lens by parallax

1. **The object pin and lens are visible on the scale.** “The pin stands beside the lens.”
2. **The search pin slides toward the image location.** “The search pin moves into place.”
3. **The rays meet and the inverted image is visible.** “The rays meet at the image.”
4. **The aligned pins and distances are available to compare.** “Use both distances.”

**Details.** A convex lens forms a real, inverted image here because the object is beyond its focal length. The search pin identifies the image location when the pin and the image appear to stay aligned as the viewpoint shifts. If `p` and `q` are the positive object and image distances from the centre of the lens in this setup, calculate `f = pq / (p + q)`.

**Check.** From where do you measure both distances? The centre of the lens.

### Class 10 / 106 — Astronomical telescope

1. **Objective, eyepiece, and shared axis are visible.** “Two lenses share an axis.”
2. **The eyepiece moves toward its adjusted position.** “The eyepiece moves into focus.”
3. **The intermediate image is visible between the lenses.** “The objective forms an image.”
4. **Outgoing rays and the focused arrangement are visible.** “The eyepiece magnifies the view.”

**Details.** The long focal length objective forms a real, inverted image of a distant object. In the model's normal adjustment, that image lies at the eyepiece's focal plane. The shorter focal length eyepiece increases the apparent angular size. The magnitude of angular magnification is the objective focal length divided by the eyepiece focal length in this setup.

**Check.** Which lens has the longer focal length in the demonstration? The objective.

### Class 10 / 107 — Compound microscope

1. **Stage and specimen are visible.** “The stage holds the specimen.”
2. **The focus knob moves the objective.** “The objective adjusts.”
3. **The real intermediate image appears.** “The objective forms an image.”
4. **The enlarged virtual image is visible.** “The eyepiece magnifies that image.”

**Details.** The objective close to the specimen creates a real, enlarged, inverted image inside the microscope. The eyepiece acts like a magnifier for that intermediate image. The viewer sees a larger virtual image. The solid and dashed rays help distinguish where the light travels from where the final image appears to be.

**Check.** What does the eyepiece magnify? The image formed by the objective.

**Timing check.** The final image appears when the simulation puts the intermediate image inside the eyepiece's focal length. Time the line to that actual event, which may occur after the nominal start of the virtual-image animation window.

### Class 10 / 108 — Ohm's law

1. **Both meters are visible before the main change.** “Find the two meters.”
2. **The switch visibly closes.** “The key closes.”
3. **The rheostat moves and both readings rise.** “Watch both readings rise.”
4. **The demonstration holds the useful final readings.** “Their ratio stays constant.”

**Details.** The ammeter measures current through the test resistor. The voltmeter measures the voltage across it. The rheostat varies the current in this circuit model. For the same resistor at a steady temperature, voltage and current change in proportion. Resistance is voltage divided by current, `R = V / I`, which remains constant in this demonstration.

**Check.** What happens to the voltage across the resistor if its current doubles and its resistance stays constant? The voltage doubles.

### Class 10 / 109 — Resistors in series

1. **The two resistors are visible in one path.** “Both resistors share one path.”
2. **The main key completes the loop.** “The key completes the circuit.”
3. **Current markers travel through both resistors.** “The same current flows through both.”
4. **Use the final meter view to compare total resistance.** “The two resistances add.”

**Details.** A single path carries the same current through both resistors. The individual voltage drops add to the total voltage across them. Divide that total by the measured current to get the equivalent resistance, `R_total = R₁ + R₂`. With two ohms and four ohms in the model example, the equivalent resistance is six ohms.

**Check.** Which quantity has the same value through both components? Current.

### Class 10 / 110 — Resistors in parallel

1. **The shared junctions and branches are visible.** “The branches share two junctions.”
2. **The voltage across the branches appears.** “Each branch has the same voltage.”
3. **Flow markers make the split visible.** “Current splits at the junction.”
4. **Current readings can be interpreted together.** “The branch currents add.”

**Details.** Because every branch connects to the same two nodes, it has the same voltage across it. Each branch's current depends on its resistance, and the branch currents add to the total. The equivalent resistance obeys `1 / R_total = 1 / R₁ + 1 / R₂ + 1 / R₃`. For positive branch resistances, the equivalent is smaller than the smallest branch resistance.

**Check.** At equal branch voltage, which carries more current, the branch with lower or higher resistance? The one with lower resistance.

### Class 10 / 111 — Galvanometer resistance by half deflection

1. **The galvanometer and series path are visible.** “Find the galvanometer needle.”
2. **The first needle position is clear.** “Note the first deflection.”
3. **The shunt key closes and the parallel path becomes visible.** “The shunt adds a path.”
4. **The needle approaches half the original deflection from zero.** “The deflection is halved.”

**Details.** Deflection is the needle's movement from its zero position. The shunt gives some current a path parallel to the galvanometer, so less current goes through the instrument and its needle deflects less. In the ideal half-deflection method, `G = RS / (R − S)`. Here `R` is the series resistance, `S` is the shunt resistance at half deflection, and `G` is the galvanometer resistance. When `R` is much larger than `S`, `G` is approximately `S`. [Half-deflection method](https://ncert.nic.in/pdf/publication/sciencelaboratorymanuals/classXII/physics/lelm306.pdf#page=3)

**Check.** Why does the needle deflect less after the shunt is introduced? Some current takes the parallel path.

### Class 10 / 112 — Magnetic field of a bar magnet

1. **The labeled poles are visible.** “Find the magnet's north pole.”
2. **The plotting compass moves and its needle changes direction.** “Watch the compass needle turn.”
3. **Plotting marks appear at successive compass positions.** “Each dot marks a position.”
4. **The traced direction toward the south pole is clear.** “Follow the line toward south.”

**Details.** The north-seeking end of the plotting compass points along the local magnetic field. Follow the compass orientations at several positions to trace a field line. Outside a bar magnet, field lines point from its north pole toward its south pole. The arrows are a representation of the field; the compass does not create those lines.

**Check.** What does a compass show at one position? The local direction of the magnetic field.

## Worked timing example for Class 10 / 108

Use these as audition positions for the current 12-second Ohm's law model. Its generator closes the key during about 1–3 seconds and moves the rheostat during about 3–9 seconds. Confirm where the action is readable in the current saved clip. Adjust the candidate times using the imported voice take.

| Candidate start | Visible focus | Caption and voice | Check |
| --- | --- | --- | --- |
| 0.0 s | Two open-circuit meters are visible | “Find the two meters.” | Ends before the click or visible closure is called out. |
| Around 2.6 s | The key is nearly closed | “The key closes.” | Starts while the change is still visible. |
| Around 4.8 s | Both needles move as the slider changes | “Watch both readings rise.” | The moving needles, rather than the slider alone, support the spoken line. |
| Around 9.0 s | The two readings settle in their final comparison | “Their ratio stays constant.” | The take finishes before 12 seconds. Details explains the ratio. |

Run a deliberate interruption at roughly 6 seconds. Turning **Voice off** will stop the current clip and leave the caption and needles moving. Turning **Voice on** at roughly 7 seconds will leave the current step silent and play the result cue near 9 seconds. If **Stop** is tapped at 8 seconds instead, the result cue never plays. Opening **Details** after Stop still shows Ohm's law. A fresh Play starts the cue sequence at zero with the current saved preference.

## Acceptance checks and handoff

### Coverage and editorial checks

- **All 25 IDs resolve.** Confirm 13 Class 9 and 12 Class 10 content records with no duplicate IDs. With four authored cues per model, the baseline has 100 recorded lines. If a revised model needs a different number, document the lesson sequence and verify every meaningfully distinct teaching step has a cue. Every record has accurate Details and a readable caption for each audio cue.
- **Bindings survive setup and export.** Check the saved standalone and mobile scenes resolve the same 25 records. When both scenes contain all models, that is 50 model instances to check for data binding. Verify the live book scanner's target lookup still selects the expected reference. Do not change the target crops, real-world scale, or unrelated model settings to fit narration.
- **Physics is correct.** Cross-check the saved animation and source catalog. In the Class 10 mapping, use the corrected `R = V / I`, longer-focus telescope objective, and physically consistent microscope optics. Keep fixed simulation figures separate from real experimental readings. Review the conditions for formulas, which scale is read, and where to look at each step.
- **Every take fits its window.** For each cue, record its visual trigger, playback start, end of the usable window, and imported clip length. A reasonable initial device target is to hear the line begin within about 200 ms of its approved audible cue point on a phone speaker. A “watch now” line may intentionally cue attention just before a fast action. Confirm the end of the line lands before the next relevant cue or completion, even on the shorter animations.
- **Speech and text agree.** Compare each shipped clip and caption against the transcript. Review terms, units, and stress on technical words. Catch late starts, clipped words, inconsistent loudness, stale captions, and cases where the current image contradicts the line.

### Playback and real-device checks

| Check | Pass condition |
| --- | --- |
| Preference on a clean install, then cold relaunch | Voice is initially on. Turn it off, leave AR, close the app and relaunch, then scan either class. Voice remains off. Turn it on and check persistence in the other direction. |
| Full catalog in live AR | With Voice on and offline, all 25 models show the right title, captions, clip sequence, and Details. The model's runtime matches the same run with Voice off. Play/Replay works and the student can mute immediately. |
| Representative stop, replay, and rapid toggle sequences | Test the fast falling-bob cue and the longer pendulum run. Stop in the middle of a clip. No trailing speech or later clip plays. Replay starts from its own first cue. Re-enabling voice mid-step never restarts the current sentence. |
| Target dropouts and two targets | Test short and long loss while speech is playing. Verify silence on loss and no automatic speech on reacquisition. Track two diagrams and start the second. Only the selected model owns the run and can speak. |
| Scene and session exits | Test software back, Android back, home/background, return, disable, and reopen while a clip is playing. No stale audio or UI state reappears. Check that an open Details card remains useful after target loss during the same AR session. |
| Audio and frame interruptions | Try device mute and an audio interruption, plus a long frame or simulated late asset in development. The caption advances correctly and no delayed clip speaks out of order. Voice preference survives. |
| Small screen and accessible controls | Read the caption over dark and bright camera scenes. Scroll Details, rotate where supported, pinch, switch Voice, and tap Stop with one hand. No clipping, overlapping controls, accidental runs, or inconsistent focus. Verify all exposed runtime controls with TalkBack on Android. |
| Comprehension | Have a reviewer complete the Ohm's law stop-and-read scenario and a Class 9 scenario without coaching. With the captions alone, they should be able to identify the key visible change and answer the matching Details check. |

Use the existing model lifecycle and class validation checks where possible. Add focused automated or assert-based checks for gaps that matter here: catalog completeness and cue fit, crossing a cue boundary exactly once, stale runs never playing again, and the Voice default and saved value. Real audio startup, loss of tracking with a camera, and reading the controls in the embedded Android view need device verification.

Deliver the shared Unity controls and playback behavior, the authored English copy and bundled assets for every in-scope model, and a coverage and verification report. Include the reference IDs validated, a few measured cue timings, the build size impact of the voice assets, and any device cases you could not verify. Follow the Android export and sync procedure in [the mobile Unity integration guide](../Mobile/src/unity/README.md). Use the [Class 10 catalog and validation notes](class-10/README.md) and the [Class 9 model findings](model-validation/class9-opening-findings.md) to check the saved models and known differences between the journal and the animation.
