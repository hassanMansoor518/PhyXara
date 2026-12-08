using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// Student-eye walkthrough of live-AR narration without Vuforia. Real saved models are copied out of the mobile scene
/// (no image target, so each counts as revealed and tracked) next to the real runtime controls, and every action goes
/// through the controls' own buttons in play mode. Writes timeline.txt, metrics.txt and phone-size PNGs to
/// $NARRATION_UX_OUT (default Temp/NarrationUX). Run: -runTests -testPlatform EditMode -testFilter NarrationUXTests
public sealed class NarrationUXTests
{
    const string SourceScene = "Assets/Scenes/PhyXaraMobile.unity";
    static readonly int[] Refs = { 108, 1, 3, 8 };
    // Portrait phones with their Android density (px per dp): 1080p 20:9, budget 720p 20:9, older 720p 16:9.
    static readonly (int w, int h, float density)[] Phones = { (1080, 2400, 2.625f), (720, 1600, 2f), (720, 1280, 2f) };
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    readonly List<string> failures = new List<string>();
    readonly StringBuilder log = new StringBuilder(), metrics = new StringBuilder();
    readonly Dictionary<int, ExperimentTapAnimation> models = new Dictionary<int, ExperimentTapAnimation>();
    readonly List<(string clip, int run)> spoken = new List<(string, int)>();
    string outDir, scenario = "setup", lastKey, lastClip;
    bool lastPlaying, audioWorks = true;
    float lastClipTime;
    Camera cam;
    RenderTexture screen;
    GameObject controls;
    ExperimentLabelButton ui;
    AudioSource source;
    ExperimentTapAnimation model;
    Button primary, voice, details, labels, reset, answer, close;
    TextMeshProUGUI primaryText, voiceText, captionText, detailsText;
    RectTransform captionPanel, detailsPanel, toolbar, safeArea;
    ScrollRect scroll;
    Canvas canvas;

    [UnityTest, Timeout(900000)]
    public IEnumerator StudentWalkthrough()
    {
        LogAssert.ignoreFailingMessages = true; // Vuforia and scene noise is recorded, not fatal
        if (!Application.isPlaying) BuildScene(); // the runner may replay this line after the play-mode domain reload
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived += OnLog;
        outDir = Environment.GetEnvironmentVariable("NARRATION_UX_OUT");
        if (string.IsNullOrEmpty(outDir)) outDir = Path.GetFullPath("Temp/NarrationUX");
        Directory.CreateDirectory(outDir);
        int savedVoice = PlayerPrefs.GetInt(NarrationPlayer.VoiceKey, -1);
        try
        {
            yield return Setup();
            yield return OhmWorkedExample();
            yield return OhmStopAt8();
            yield return RapidToggle();
            yield return VoiceOffRun();
            yield return TrackingLoss();
            yield return AppPause();
            yield return SecondTarget();
            yield return InclinedPlane();
            yield return DetailsOpenThenNextPage();
            yield return Pendulum();
            yield return Vernier();
            yield return AccidentalInput();
            yield return Persistence();
        }
        finally
        {
            if (savedVoice < 0) PlayerPrefs.DeleteKey(NarrationPlayer.VoiceKey); else PlayerPrefs.SetInt(NarrationPlayer.VoiceKey, savedVoice);
            ResetVoiceCache();
            Application.logMessageReceived -= OnLog;
            File.WriteAllText(Path.Combine(outDir, "timeline.txt"), log.ToString());
            File.WriteAllText(Path.Combine(outDir, "metrics.txt"), metrics.ToString());
            File.WriteAllText(Path.Combine(outDir, "failures.txt"), string.Join("\n", failures));
        }
        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    // ------------------------------------------------------------------ scene

    static void BuildScene()
    {
        var harness = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var source = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
        foreach (var tap in source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true)))
        {
            if (!Refs.Contains(tap.referenceNumber)) continue;
            var copy = UnityEngine.Object.Instantiate(tap.gameObject);
            copy.name = "Model " + tap.referenceNumber;
            copy.SetActive(false);
            SceneManager.MoveGameObjectToScene(copy, harness);
        }
        EditorSceneManager.CloseScene(source, true);
    }

    IEnumerator Setup()
    {
        Application.targetFrameRate = 60;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name.StartsWith("Model ")) models[int.Parse(root.name.Substring(6))] = root.GetComponent<ExperimentTapAnimation>();
        foreach (int id in Refs) Check(models.ContainsKey(id), $"model {id} copied from {SourceScene}");

        screen = new RenderTexture(Phones[0].w, Phones[0].h, 24, RenderTextureFormat.ARGB32);
        cam = new GameObject("Phone Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(236, 232, 220, 255); // a lit book page behind the model
        cam.fieldOfView = 60;
        cam.targetTexture = screen;
        var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        PlayerPrefs.DeleteKey(NarrationPlayer.VoiceKey); // clean install
        ResetVoiceCache();
        yield return CreateControls();
        Check(NarrationPlayer.Voice && Flat(voiceText.text).Contains("Voice on"), "clean install shows Voice on");
        Check(Flat(captionText.text).Contains("Point at an experiment diagram"), "no model: scan prompt shown");
        Check(!primary.interactable, "no model: Play disabled");
        yield return Shot("00_scan_no_model");
        Metrics();
    }

    IEnumerator CreateControls()
    {
        controls = new GameObject("AR Controls");
        ui = controls.AddComponent<ExperimentLabelButton>();
        source = controls.GetComponent<AudioSource>();
        primary = Get<Button>("primary"); voice = Get<Button>("voice"); details = Get<Button>("details");
        labels = Get<Button>("button"); reset = Get<Button>("reset"); answer = Get<Button>("answer"); close = Get<Button>("close");
        primaryText = Get<TextMeshProUGUI>("primaryText"); voiceText = Get<TextMeshProUGUI>("voiceText");
        captionText = Get<TextMeshProUGUI>("captionText"); detailsText = Get<TextMeshProUGUI>("detailsText");
        captionPanel = Get<RectTransform>("captionPanel"); detailsPanel = Get<RectTransform>("detailsPanel");
        toolbar = Get<RectTransform>("toolbar"); safeArea = Get<RectTransform>("safeAreaRoot");
        scroll = Get<ScrollRect>("scroll"); canvas = Get<Canvas>("canvas");
        Get<List<GameObject>>("pages").Add(new GameObject("Scanning Page")); // the AR session is scanning
        canvas.renderMode = RenderMode.ScreenSpaceCamera; // overlay canvases cannot be captured in batchmode
        canvas.worldCamera = cam;
        foreach (var part in canvas.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 5; // UI layer, drawn on its own
        yield return null;
        yield return null;
        safeArea.anchorMin = Vector2.zero; // full-screen phone without cut-out; batchmode has no real safe area
        safeArea.anchorMax = Vector2.one;
        Set("layoutDirty", true);
        yield return null;
    }

    IEnumerator Show(int id)
    {
        foreach (var pair in models) if (pair.Key != id && pair.Value) { pair.Value.StopAnimation(); pair.Value.gameObject.SetActive(false); }
        model = models[id];
        model.gameObject.SetActive(true);
        Frame();
        yield return Frames(3); // controls pick the ready model, clips start loading
    }

    // ------------------------------------------------------------------ scenarios

    IEnumerator OhmWorkedExample()
    {
        scenario = "108 worked example";
        yield return Show(108);
        Check(Flat(captionText.text).Contains("Ohm's law") && Flat(captionText.text).Contains("Tap Play"), "ready: title and Play hint");
        Check(!source.isPlaying, "scan and reveal are quiet");
        yield return Shot("01_ohm_ready");
        Tap(primary, "Play");
        yield return Frames(2);
        audioWorks = source.isPlaying;
        if (!audioWorks) Line("NOTE: AudioSource never reports playing in this editor; audio checks use the assigned clip only");
        Check(source.clip && source.clip.name == "ar_en_108_01", "Play speaks cue 1 immediately");
        yield return UntilElapsed(3.0f);
        yield return Shot("02_ohm_playing_step2");
        yield return UntilElapsed(6.0f);
        bool wasSpeaking = source.isPlaying;
        string clip = source.clip ? source.clip.name : "-";
        Tap(voice, "Voice off");
        Check(!source.isPlaying, $"Voice off at 6 s cuts {clip} at once (was speaking: {wasSpeaking})");
        Check(PlayerPrefs.GetInt(NarrationPlayer.VoiceKey, 1) == 0, "Voice off saved at once");
        yield return Frames(1);
        Check(Flat(voiceText.text).Contains("Voice off"), "Voice off shown on the next frame");
        yield return Frames(2);
        Check(model.IsPlaying && model.Step == 2, "caption and needles continue after Voice off");
        yield return UntilElapsed(7.0f);
        Tap(voice, "Voice on");
        int spokenBefore = spoken.Count;
        yield return UntilElapsed(8.95f);
        Check(spoken.Count == spokenBefore && !source.isPlaying, "Voice on mid-step stays silent for the rest of step 3");
        yield return UntilElapsed(9.2f);
        Check(source.clip && source.clip.name == "ar_en_108_04" && (source.isPlaying || !audioWorks), "the 9 s result cue speaks after Voice on");
        float before = model.Elapsed;
        Tap(details, "Details");
        Check(model.IsPlaying && model.Run == RunOf(108), "opening Details does not pause or restart the run");
        yield return Frames(2);
        yield return Shot("03_ohm_details_open_playing");
        scroll.verticalNormalizedPosition = 0;
        Tap(answer, "Show answer");
        yield return Frames(2);
        yield return Shot("04_ohm_details_scrolled_answer");
        Tap(close, "Close");
        Check(model.IsPlaying && model.Elapsed > before, "animation kept running through Details");
        yield return Until(() => !model.IsPlaying, 6);
        Check(!source.isPlaying, "completion cuts any overrun at once");
        yield return Frames(1);
        Check(model.Completed && Flat(primaryText.text) == "Replay", "completion shows Replay");
        Check(!source.isPlaying, "no speech after completion");
        Check(Flat(captionText.text).Contains("Their ratio stays constant"), "final takeaway stays readable");
        yield return Shot("05_ohm_completed_replay");
        yield return Seconds(1.5f);
        Check(!source.isPlaying, "still silent after completion");
    }

    IEnumerator OhmStopAt8()
    {
        scenario = "108 stop at 8 s";
        Tap(primary, "Replay");
        yield return Frames(2);
        Check(model.IsPlaying && model.Step == 0 && source.clip && source.clip.name == "ar_en_108_01", "Replay starts at cue 1");
        yield return UntilElapsed(5.2f);
        bool speaking = source.isPlaying;
        Tap(primary, "Stop (mid-sentence, 5.2 s)");
        Check(!source.isPlaying, $"Stop mid-sentence is silent at once (was speaking: {speaking})");
        Check(!model.IsPlaying && !model.Completed && model.Step == -1, "Stop ends the run and clears the step");
        yield return Frames(2);
        Check(Flat(primaryText.text).StartsWith("Play") && Flat(primaryText.text).Contains("Stopped"), "Stop shows Play with Stopped");
        Tap(primary, "Play");
        yield return UntilElapsed(8.0f);
        Tap(primary, "Stop (8 s)");
        int count = spoken.Count;
        yield return Seconds(4.5f);
        Check(spoken.Count == count && !source.isPlaying, "result cue never plays after Stop at 8 s");
        Tap(details, "Details");
        yield return Frames(2);
        Check(Flat(detailsText.text).StartsWith("Ohm's law"), "Details after Stop still shows Ohm's law");
        Check(!model.IsPlaying, "Details does not start a run");
        yield return Shot("06_ohm_stopped_details");
        Tap(close, "Close");
        yield return Frames(2);
        yield return Shot("07_ohm_stopped");
        Tap(primary, "Play");
        yield return Frames(2);
        Check(model.Step == 0 && source.clip && source.clip.name == "ar_en_108_01" && NarrationPlayer.Voice, "fresh Play: cue 1 with the saved preference");
        model.StopAnimation();
        yield return Frames(2);
    }

    IEnumerator RapidToggle()
    {
        scenario = "108 rapid Voice toggles";
        Tap(primary, "Play");
        yield return UntilElapsed(0.5f);
        for (int i = 0; i < 6; i++) { Tap(voice, "Voice toggle " + (i + 1)); yield return Frames(2); }
        Check(NarrationPlayer.Voice && PlayerPrefs.GetInt(NarrationPlayer.VoiceKey, 1) == 1, "final action wins: Voice on");
        Check(!source.isPlaying, "cue 1 never restarts within its step");
        yield return UntilElapsed(2.5f);
        Check(source.clip && source.clip.name == "ar_en_108_02", "next cue speaks normally");
        Tap(voice, "Voice off"); Tap(voice, "Voice on"); Tap(voice, "Voice off"); Tap(voice, "Voice on");
        yield return UntilElapsed(4.7f);
        Check(spoken.Count(s => s.clip == "ar_en_108_02" && s.run == model.Run) <= 1, "cue 2 gets at most one attempt");
        model.StopAnimation();
        yield return Frames(2);
    }

    IEnumerator VoiceOffRun()
    {
        scenario = "108 replay with Voice off";
        Tap(voice, "Voice off");
        int count = spoken.Count;
        Tap(primary, "Play");
        var steps = new HashSet<int>();
        yield return Until(() => { steps.Add(model.Step); return model.Elapsed >= 9.3f; }, 15);
        Check(spoken.Count == count, "Voice off run is silent");
        Check(steps.SetEquals(new[] { 0, 1, 2, 3 }), "captions still advance through all 4 steps: " + string.Join(",", steps));
        Tap(voice, "Voice on (last step)");
        yield return Until(() => !model.IsPlaying, 5);
        Check(spoken.Count == count, "Voice on in the last step waits for Replay");
        Tap(primary, "Replay");
        yield return Frames(2);
        Check(source.clip && source.clip.name == "ar_en_108_01", "Replay speaks cue 1");
        model.StopAnimation();
        yield return Frames(2);
    }

    IEnumerator TrackingLoss()
    {
        scenario = "108 tracking loss";
        Tap(primary, "Play");
        yield return UntilElapsed(0.6f);
        bool speaking = source.isPlaying;
        Line("LOSE TARGET (model hidden, as ReferenceImageExperiments does after the grace)");
        model.gameObject.SetActive(false);
        Check(!source.isPlaying, $"loss cuts speech at once (was speaking: {speaking})");
        Check(!model.IsPlaying, "loss ends the run");
        yield return Frames(3);
        Check(Flat(captionText.text).Contains("Point back at the diagram"), "loss: guidance to point back");
        Check(!primary.interactable, "loss: Play disabled");
        yield return Shot("08_ohm_lost");
        Tap(details, "Details while lost");
        yield return Frames(2);
        Check(Flat(detailsText.text).StartsWith("Ohm's law"), "Details pinned through loss");
        yield return Shot("09_ohm_lost_details");
        int count = spoken.Count;
        Line("TARGET FOUND AGAIN");
        model.gameObject.SetActive(true);
        Frame();
        yield return Seconds(3);
        Check(spoken.Count == count && !model.IsPlaying, "reacquiring never auto-plays or speaks");
        Check(primary.interactable, "Play restored when ready");
        Tap(close, "Close");
        yield return Frames(2);
    }

    IEnumerator AppPause()
    {
        scenario = "108 app pause and focus";
        var narration = controls.GetComponent<NarrationPlayer>();
        Tap(primary, "Play");
        yield return UntilElapsed(5.0f);
        bool speaking = source.isPlaying;
        Line("OnApplicationPause(true)");
        narration.SendMessage("OnApplicationPause", true);
        Check(!source.isPlaying && !model.IsPlaying, $"background stops speech and the run (was speaking: {speaking})");
        yield return Frames(5);
        Line("OnApplicationPause(false)");
        narration.SendMessage("OnApplicationPause", false);
        int count = spoken.Count;
        yield return Seconds(3);
        Check(spoken.Count == count && !model.IsPlaying, "nothing auto-speaks after resume");
        Tap(primary, "Play");
        yield return UntilElapsed(0.5f);
        Line("OnApplicationFocus(false) (call / audio interruption)");
        narration.SendMessage("OnApplicationFocus", false);
        Check(!source.isPlaying && model.IsPlaying, "focus loss cuts the line, run continues");
        narration.SendMessage("OnApplicationFocus", true);
        yield return UntilElapsed(2.5f);
        Check(source.clip && source.clip.name == "ar_en_108_02", "rejoins at the next cue");
        model.StopAnimation();
        yield return Frames(2);
    }

    IEnumerator SecondTarget()
    {
        scenario = "second diagram in view";
        models[1].gameObject.SetActive(true); // Vernier (lower reference) comes into view while Ohm's law is owner
        yield return Frames(3);
        Check(Flat(captionText.text).Contains("Ohm's law"), "a second target in view does not steal the controls");
        Tap(details, "Details (Ohm's law)");
        yield return Frames(2);
        Check(detailsPanel.gameObject.activeSelf, "Details open for Ohm's law");
        Line("TAP the Vernier model (deliberate start of a different model)");
        models[1].PlayAnimation();
        yield return Frames(2);
        Check(Flat(captionText.text).Contains("Vernier caliper"), "deliberate start switches title and caption");
        Check(!detailsPanel.gameObject.activeSelf, "old Details closes on transfer");
        Check(source.clip && source.clip.name == "ar_en_01_01" && (source.isPlaying || !audioWorks),
            "first cue of the newly started model is spoken (was its clip loaded in time?)");
        models[1].StopAnimation();
        models[1].gameObject.SetActive(false);
        yield return Frames(3);
    }

    IEnumerator InclinedPlane()
    {
        scenario = "03 inclined plane";
        yield return Show(3);
        yield return FullRun("10_plane", 3.0f, stopAt: 3.0f);
    }

    /// A student reads Details for the inclined plane, then turns to the pendulum page (plane page lost, pendulum found).
    IEnumerator DetailsOpenThenNextPage()
    {
        scenario = "Details open, student turns to the next diagram";
        Tap(details, "Details (inclined plane)");
        yield return Frames(2);
        Line("PLANE PAGE LOST, PENDULUM PAGE FOUND");
        yield return Show(8);
        yield return Frames(2);
        Check(primary.interactable && Flat(captionText.text).Contains("Simple pendulum"),
            "UX: the pendulum now in view can be started with Play while the old Details card is open");
        yield return Shot("14_details_pinned_next_page");
        if (detailsPanel.gameObject.activeSelf) Tap(close, "Close");
        yield return Frames(2);
    }

    IEnumerator Pendulum()
    {
        scenario = "08 pendulum";
        yield return Show(8);
        yield return FullRun("11_pendulum", 10f, stopAt: -1);
    }

    IEnumerator Vernier()
    {
        scenario = "01 vernier";
        yield return Show(1);
        yield return FullRun("12_vernier", 3.6f, stopAt: -1);
    }

    /// Plays one model to the end with Voice on, checking each cue speaks once near its catalog time, then optionally
    /// replays and stops mid-run.
    IEnumerator FullRun(string shot, float shotAt, float stopAt)
    {
        var record = model.Narration;
        var cueAt = new Dictionary<int, float>();
        void OnCue(ExperimentTapAnimation m, int step) { if (m == model) cueAt[step] = m.Elapsed; }
        ExperimentTapAnimation.CueStarted += OnCue;
        int count = spoken.Count;
        Tap(primary, "Play");
        yield return UntilElapsed(shotAt);
        yield return Shot(shot + "_playing");
        yield return Until(() => !model.IsPlaying, model.duration + 5);
        yield return Frames(1);
        ExperimentTapAnimation.CueStarted -= OnCue;
        var said = spoken.Skip(count).Select(s => s.clip).ToList();
        for (int i = 0; i < record.Cues.Length; i++)
        {
            var cue = record.Cues[i];
            bool reached = cueAt.TryGetValue(i, out float at);
            metrics.AppendLine($"{record.Id:00} cue {i + 1} catalog {cue.Time:0.00}s window {cue.WindowEnd:0.00}s -> caption at {(reached ? at.ToString("0.00") : "never")}s, spoken {said.Count(c => c == cue.Clip)}x  \"{cue.Caption}\"");
            Check(reached, $"{record.Id} cue {i + 1} caption shown");
            Check(said.Count(c => c == cue.Clip) == 1 || !audioWorks, $"{record.Id} cue {i + 1} spoken exactly once (spoken: {string.Join(",", said)})");
        }
        Check(model.Completed && Flat(primaryText.text) == "Replay" && !source.isPlaying, $"{record.Id} completes silently with Replay");
        yield return Shot(shot + "_completed");
        if (stopAt > 0)
        {
            Tap(primary, "Replay");
            yield return UntilElapsed(stopAt);
            bool speaking = source.isPlaying;
            Tap(primary, "Stop");
            Check(!source.isPlaying && !model.IsPlaying, $"{record.Id} Stop at {stopAt} s silent at once (was speaking: {speaking})");
            int after = spoken.Count;
            yield return Seconds(3);
            Check(spoken.Count == after, $"{record.Id} no later cue after Stop");
            Tap(details, "Details");
            yield return Frames(2);
            Check(Flat(detailsText.text).StartsWith(record.Title), $"{record.Id} Details after Stop shows {record.Title}");
            Tap(close, "Close");
            yield return Frames(2);
            Tap(primary, "Play");
            yield return Frames(2);
            Check(model.Step == 0 && source.clip && source.clip.name == record.Cues[0].Clip, $"{record.Id} fresh Play starts at cue 1");
            model.StopAnimation();
        }
        yield return Frames(2);
    }

    IEnumerator AccidentalInput()
    {
        scenario = "accidental input";
        yield return Show(108);
        Frame(fill: true); // phone close to the page: the model is behind every control
        yield return Frames(3);
        Canvas.ForceUpdateCanvases();
        cam.Render(); // batchmode only places a camera-space canvas when its camera renders
        var overUI = typeof(ExperimentTapAnimation).GetMethod("OverUI", Any);
        foreach (var control in new Component[] { primary, voice, details, labels, captionPanel })
        {
            if (!control.gameObject.activeInHierarchy) continue;
            var center = Center((RectTransform)control.transform);
            bool blocked = (bool)overUI.Invoke(null, new object[] { center });
            bool modelBehind = Physics.Raycast(cam.ScreenPointToRay(center), out var hit, 1000) && hit.collider.GetComponentInParent<ExperimentTapAnimation>() == model;
            // shortcut: informational only; GraphicRaycaster does not resolve presses for a camera-space canvas drawn into a
            // RenderTexture in batchmode, so this probe cannot prove the guard. Needs a touch-driven device check.
            Line($"probe press at {control.name} {center}: model behind={modelBehind}, OverUI={blocked}");
        }
        // gap between Play and Voice: a near miss
        var gap = (Center((RectTransform)primary.transform) + Center((RectTransform)voice.transform)) / 2;
        bool gapBlocked = (bool)overUI.Invoke(null, new object[] { gap });
        bool gapModel = Physics.Raycast(cam.ScreenPointToRay(gap), out var gapHit, 1000) && gapHit.collider.GetComponentInParent<ExperimentTapAnimation>() == model;
        metrics.AppendLine($"Near miss between Play and Voice at {gap}: ignored by model={gapBlocked}, model behind={gapModel} (a tap here {(gapBlocked || !gapModel ? "does nothing" : "STARTS the model")})");
        int run = model.Run;
        Tap(voice, "Voice off"); Tap(voice, "Voice on"); Tap(details, "Details");
        yield return Frames(2);
        Tap(answer, "Show answer"); Tap(close, "Close");
        yield return Frames(2);
        if (labels.gameObject.activeInHierarchy) { Tap(labels, "Show labels"); Tap(labels, "Hide labels"); }
        yield return Frames(2);
        Check(!model.IsPlaying && model.Run == run, "non-Play controls never start or replay the model");
        yield return Shot("13_ohm_model_behind_controls");
        Frame();
    }

    IEnumerator Persistence()
    {
        scenario = "voice preference persistence";
        Tap(voice, "Voice off");
        yield return Relaunch();
        Check(!NarrationPlayer.Voice && Flat(voiceText.text).Contains("Voice off"), "Voice off survives a relaunch");
        Tap(voice, "Voice on");
        yield return Relaunch();
        Check(NarrationPlayer.Voice && Flat(voiceText.text).Contains("Voice on"), "Voice on survives a relaunch");
    }

    IEnumerator Relaunch()
    {
        Line("RELAUNCH (controls destroyed, saved Voice re-read)");
        UnityEngine.Object.Destroy(controls);
        yield return null;
        ResetVoiceCache();
        yield return CreateControls();
        yield return Frames(2);
    }

    // ------------------------------------------------------------------ measuring

    void Metrics()
    {
        var backing = captionPanel.GetComponent<Image>().color;
        var idle = (Color)new Color32(24, 43, 58, 255);
        var on = voice.image.color;
        var disabledTint = primary.colors.disabledColor;
        metrics.AppendLine("Contrast (WCAG, text over its backing; panel alpha composited over worst-case camera image):");
        foreach (var bg in new[] { Color.white, Color.black, new Color(.93f, .91f, .86f) })
        {
            var panel = Over(backing, bg);
            metrics.AppendLine($"  camera {Hex(bg)}: caption white on panel {Hex(panel)} = {Contrast(Color.white, panel):0.0}:1; step label #9FD3FF = {Contrast(new Color32(159, 211, 255, 255), panel):0.0}:1");
            var disabled = Over(idle * disabledTint, bg);
            metrics.AppendLine($"  camera {Hex(bg)}: disabled Play text on {Hex(disabled)} = {Contrast(Color.white, disabled):0.0}:1");
        }
        metrics.AppendLine($"  button white on idle {Hex(idle)} = {Contrast(Color.white, idle):0.0}:1; on active {Hex(on)} = {Contrast(Color.white, on):0.0}:1");
        metrics.AppendLine($"  caption font {captionText.fontSize} units, details {detailsText.fontSize}, buttons {primaryText.fontSize}");
    }

    void LayoutMetrics((int w, int h, float density) phone)
    {
        float s = canvas.scaleFactor;
        string Dp(RectTransform r) { var b = PixelRect(r); return $"{b.width / phone.density:0}x{b.height / phone.density:0} dp at ({b.x / phone.density:0},{(phone.h - b.yMax) / phone.density:0}) from top-left"; }
        metrics.AppendLine($"Layout {phone.w}x{phone.h} @{phone.density}x: canvas scale {s:0.000}, canvas {((RectTransform)canvas.transform).rect.size}");
        foreach (var b in new[] { primary, voice, details, labels, reset })
            if (b.gameObject.activeInHierarchy) metrics.AppendLine($"  {b.name}: {Dp((RectTransform)b.transform)}");
        var bar = ToolbarRect();
        Check(bar.height / phone.density <= 130, $"{phone.w}x{phone.h}: Play, Voice, Details, Show labels and Reset view fit two rows ({bar.height / phone.density:0} dp)");
        foreach (var b in new[] { primary, voice, details, labels, reset })
            if (b.gameObject.activeInHierarchy)
            {
                var r = PixelRect((RectTransform)b.transform); // exactly 48 dp on some phones: allow float rounding
                Check(Mathf.Min(r.width, r.height) / phone.density >= 47.9f, $"{phone.w}x{phone.h}: {b.name} is at least 48 dp ({r.width / phone.density:0.0}x{r.height / phone.density:0.0})");
            }
        metrics.AppendLine($"  caption panel: {Dp(captionPanel)}; text {captionText.fontSize * s / phone.density:0.0} sp");
        if (detailsPanel.gameObject.activeInHierarchy) metrics.AppendLine($"  details panel: {Dp(detailsPanel)}; text {detailsText.fontSize * s / phone.density:0.0} sp");
        var m = ModelScreenRect();
        metrics.AppendLine($"  model on screen: {m.width / phone.density:0}x{m.height / phone.density:0} dp at ({m.x / phone.density:0},{(phone.h - m.yMax) / phone.density:0})");
        foreach (var (name, r) in new[] { ("caption", captionPanel), ("toolbar", toolbar), ("details", detailsPanel) })
            if (r.gameObject.activeInHierarchy)
            {
                var p = r == toolbar ? ToolbarRect() : PixelRect(r);
                float overlap = Overlap(m, p) / Mathf.Max(1, m.width * m.height);
                metrics.AppendLine($"  {name} covers {overlap:P0} of the model's screen box");
            }
    }

    Rect ToolbarRect()
    {
        Rect? all = null;
        foreach (var b in new[] { primary, voice, details, labels, reset })
            if (b.gameObject.activeInHierarchy)
            {
                var r = PixelRect((RectTransform)b.transform);
                all = all == null ? r : Rect.MinMaxRect(Mathf.Min(all.Value.xMin, r.xMin), Mathf.Min(all.Value.yMin, r.yMin), Mathf.Max(all.Value.xMax, r.xMax), Mathf.Max(all.Value.yMax, r.yMax));
            }
        return all ?? Rect.zero;
    }

    Rect ModelScreenRect()
    {
        var b = ModelBounds();
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var p = cam.WorldToScreenPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(Mathf.Max(0, x0), Mathf.Max(0, y0), Mathf.Min(cam.pixelWidth, x1), Mathf.Min(cam.pixelHeight, y1));
    }

    static float Overlap(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

    Rect PixelRect(RectTransform r)
    {
        var c = new Vector3[4];
        r.GetWorldCorners(c);
        var a = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
        var b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    Vector2 Center(RectTransform r) => PixelRect(r).center;

    Bounds ModelBounds()
    {
        var renderers = model.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is LineRenderer) && !(r is ParticleSystemRenderer) && !r.GetComponent<TMP_Text>()).ToArray();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    /// Frames the model like a phone held over the page in portrait: from the front and above, filling ~85% of the width.
    void Frame(bool fill = false)
    {
        var b = ModelBounds();
        cam.ResetAspect();
        float half = Mathf.Atan(Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect);
        float radius = b.extents.magnitude;
        float distance = radius / Mathf.Sin(half) * (fill ? .35f : 1.05f);
        cam.transform.position = b.center + new Vector3(0, .8f, -1).normalized * distance;
        cam.transform.LookAt(b.center);
        cam.nearClipPlane = distance * .01f;
        cam.farClipPlane = distance * 20;
        canvas.planeDistance = Mathf.Max(cam.nearClipPlane * 2, Mathf.Min(distance * .45f, (distance - radius) * .9f)); // in front of the model
    }

    // ------------------------------------------------------------------ screenshots

    IEnumerator Shot(string name)
    {
        foreach (var phone in Phones)
        {
            var rt = phone.w == screen.width && phone.h == screen.height ? screen : new RenderTexture(phone.w, phone.h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            if (model) Frame();
            yield return Frames(2); // canvas scaler and controls relayout for this size
            PhoneLayout(phone.density);
            Canvas.ForceUpdateCanvases();
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate(true, true);
            if (name.StartsWith("00_"))
                metrics.AppendLine($"Text render check {phone.w}x{phone.h}: caption '{Flat(captionText.text)}' font={captionText.font?.name} " +
                    $"shader={captionText.canvasRenderer.GetMaterial()?.shader.name ?? captionText.fontSharedMaterial?.shader.name} " +
                    $"verts={captionText.mesh?.vertexCount} lossy={captionText.transform.lossyScale.y:E2} plane={canvas.planeDistance:0.000} alpha={captionText.alpha}");
            var texture = Composite(rt);
            File.WriteAllBytes(Path.Combine(outDir, $"{name}_{phone.w}x{phone.h}.png"), texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
            if (name == "01_ohm_ready" || name == "03_ohm_details_open_playing") LayoutMetrics(phone);
            cam.targetTexture = screen;
            if (rt != screen) rt.Release();
            Set("layoutDirty", true);
        }
        if (model) Frame();
        yield return Frames(1);
    }

    /// TMP text vanishes when a camera-space canvas sits millimetres from the camera (needed to stay in front of a
    /// real-scale model), so the scene and the UI are drawn separately: the UI at a normal plane distance over black
    /// and over white, which gives its exact coverage per pixel, then laid over the scene in linear space, the way
    /// the device blends it.
    Texture2D Composite(RenderTexture rt)
    {
        int mask = cam.cullingMask;
        float near = cam.nearClipPlane, far = cam.farClipPlane, plane = canvas.planeDistance;
        var paper = cam.backgroundColor;
        cam.cullingMask = mask & ~(1 << 5);
        canvas.enabled = false;
        cam.Render();
        var scene = Read(rt);
        canvas.enabled = true;
        cam.cullingMask = 1 << 5;
        cam.nearClipPlane = .3f; cam.farClipPlane = 1000; canvas.planeDistance = 100;
        Canvas.ForceUpdateCanvases();
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate(true, true);
        cam.backgroundColor = Color.black; cam.Render(); var black = Read(rt);
        cam.backgroundColor = Color.white; cam.Render(); var white = Read(rt);
        cam.cullingMask = mask; cam.nearClipPlane = near; cam.farClipPlane = far; canvas.planeDistance = plane; cam.backgroundColor = paper;
        var s = scene.GetPixels(); var b = black.GetPixels(); var w = white.GetPixels();
        for (int i = 0; i < s.Length; i++)
        {
            Color bl = b[i].linear, through = w[i].linear - bl; // what the UI adds, and how much background shows through
            var o = bl + new Color(through.r * s[i].linear.r, through.g * s[i].linear.g, through.b * s[i].linear.b);
            s[i] = new Color(Mathf.Clamp01(o.r), Mathf.Clamp01(o.g), Mathf.Clamp01(o.b)).gamma;
        }
        scene.SetPixels(s);
        scene.Apply();
        UnityEngine.Object.Destroy(black);
        UnityEngine.Object.Destroy(white);
        return scene;
    }

    static Texture2D Read(RenderTexture rt)
    {
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;
        return texture;
    }

    /// The controls' Layout() reads Screen.dpi, which batchmode does not report for a phone: run their own Layout()
    /// with the phone's density, and with Reset view shown as it is on a tracked page.
    void PhoneLayout(float density)
    {
        if (model) reset.gameObject.SetActive(true);
        Set("densityOverride", density);
        typeof(ExperimentLabelButton).GetMethod("Layout", Any).Invoke(ui, null);
    }

    // ------------------------------------------------------------------ driving and recording

    void Tap(Button button, string what)
    {
        if (!button.gameObject.activeInHierarchy || !button.IsInteractable()) { Line($"TAP {what}: ignored (not available)"); return; }
        Line("TAP " + what);
        button.onClick.Invoke();
        Tick();
    }

    // Player frames: in an EditMode [UnityTest] a bare `yield return null` is an editor tick, not a game frame.
    IEnumerator Frames(int n)
    {
        int target = Time.frameCount + n;
        while (Time.frameCount < target) { yield return null; Tick(); }
    }

    IEnumerator Seconds(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) { yield return null; Tick(); }
    }

    IEnumerator UntilElapsed(float t) => Until(() => model.Elapsed >= t || !model.IsPlaying, 30);

    IEnumerator Until(Func<bool> done, float timeout)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!done())
        {
            if (Time.realtimeSinceStartup > end) { Check(false, "timed out"); yield break; }
            yield return null;
            Tick();
        }
    }

    /// Per-frame watch: every speech start, restart, and any audible voice outside a run or with Voice off.
    void Tick()
    {
        if (!source || !model) return;
        bool playing = source.isPlaying;
        string clip = source.clip ? source.clip.name : null;
        float time = playing ? source.time : 0;
        var speaker = models.Values.FirstOrDefault(m => m && m.IsPlaying);
        if (playing && (!lastPlaying || clip != lastClip || time + .05f < lastClipTime))
        {
            int run = speaker ? speaker.Run : -1;
            if (spoken.Contains((clip, run))) Check(false, $"{clip} spoke twice in run {run}");
            spoken.Add((clip, run));
            float due = speaker && speaker.Narration != null ? speaker.Narration.Cues.FirstOrDefault(c => c.Clip == clip)?.Time ?? -1 : -1;
            Line($"SPEAK {clip} at t={(speaker ? speaker.Elapsed : -1):0.00} (cue at {due:0.00})");
        }
        if (playing && !speaker) Check(false, $"{clip} audible with no run playing");
        if (playing && !NarrationPlayer.Voice) Check(false, $"{clip} audible with Voice off");
        if (!playing && lastPlaying) Line($"SILENT ({lastClip} at {lastClipTime:0.00}s of {(source.clip ? source.clip.length : 0):0.00}s)");
        lastPlaying = playing;
        if (playing) { lastClip = clip; lastClipTime = time; }
        var key = $"[{model.referenceNumber}] step={model.Step} playing={model.IsPlaying} done={model.Completed} voice={(NarrationPlayer.Voice ? "on" : "off")} " +
                  $"primary='{Flat(primaryText.text)}'{(primary.interactable ? "" : "(disabled)")} details={(detailsPanel.gameObject.activeSelf ? "open" : "closed")} caption='{Flat(captionText.text)}'";
        if (key != lastKey) { Line(key); lastKey = key; }
    }

    int RunOf(int id) => models[id].Run;

    void Line(string text) => log.AppendLine($"{Time.realtimeSinceStartup,8:0.00} [{scenario}] t={(model ? model.Elapsed : 0),5:0.00} {text}");

    void Check(bool ok, string what)
    {
        Line((ok ? "PASS " : "FAIL ") + what);
        if (!ok) failures.Add($"[{scenario}] {what}");
    }

    void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || message.StartsWith("[Narration]"))
            Line($"LOG {type}: {message.Split('\n')[0]}");
        if (type == LogType.Exception) failures.Add($"[{scenario}] exception: {message.Split('\n')[0]}");
    }

    T Get<T>(string field) => (T)typeof(ExperimentLabelButton).GetField(field, Any).GetValue(ui);
    void Set(string field, object value) { if (ui) typeof(ExperimentLabelButton).GetField(field, Any).SetValue(ui, value); }
    static void ResetVoiceCache() => typeof(NarrationPlayer).GetField("voice", Any).SetValue(null, null);
    static string Flat(string rich) => Regex.Replace(rich ?? "", "<[^>]+>", "").Replace("\n", " / ");

    static Color Over(Color top, Color bottom) => new Color(
        top.r * top.a + bottom.r * (1 - top.a), top.g * top.a + bottom.g * (1 - top.a), top.b * top.a + bottom.b * (1 - top.a), 1);

    static float Luminance(Color c)
    {
        float L(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
        return .2126f * L(c.r) + .7152f * L(c.g) + .0722f * L(c.b);
    }

    static float Contrast(Color a, Color b)
    {
        float x = Luminance(a), y = Luminance(b);
        return (Mathf.Max(x, y) + .05f) / (Mathf.Min(x, y) + .05f);
    }

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
}
