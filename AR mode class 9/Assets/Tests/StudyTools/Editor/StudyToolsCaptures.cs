using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PhyXara.Bridge;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// Play-mode captures for the AR study tools, from the real saved models (copied out of the mobile scene, so each counts
/// as revealed and tracked) and the real runtime controls.
///  StepStills: every model posed at every cue's teaching moment -> Assets/Resources/StepStills/<id>_<step>.png.
///  PhoneCaptures: 1080x2400 portrait screenshots -> ../docs/study-tools-captures (run StepStills first).
/// Run: -runTests -testPlatform EditMode -testFilter StudyToolsCaptures.StepStills (then .PhoneCaptures)
public sealed class StudyToolsCaptures
{
    const string SourceScene = "Assets/Scenes/PhyXaraMobile.unity", StillsFolder = "Assets/Resources/StepStills";
    const int StillWidth = 512, StillHeight = 384, PhoneWidth = 1080, PhoneHeight = 2400;
    const float PhoneDensity = 2.625f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly Color Backdrop = new Color32(226, 229, 232, 255); // neutral light grey, no page texture

    readonly Dictionary<int, ExperimentTapAnimation> models = new Dictionary<int, ExperimentTapAnimation>();
    readonly List<string> notes = new List<string>();
    Camera cam;
    ExperimentLabelButton ui;
    Canvas canvas;

    // ------------------------------------------------------------------ step stills

    [UnityTest, Timeout(1800000)]
    public IEnumerator StepStills()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!Application.isPlaying) BuildScene(); // the runner may replay this line after the play-mode domain reload
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Directory.CreateDirectory(StillsFolder);
        Setup(StillWidth, StillHeight, Backdrop);
        int written = 0;
        try
        {
            Time.timeScale = 4; // clocks and drivers run on scaled time; the poses are the same, only sooner
            foreach (var pair in models.OrderBy(p => p.Key))
            {
                var model = pair.Value;
                var record = model.Narration;
                if (record == null) continue;
                Solo(model);
                yield return Frames(2);
                Frame(model, 1.1f);
                model.PlayAnimation();
                for (int i = 0; i < record.Cues.Length; i++)
                {
                    var cue = record.Cues[i];
                    float next = i + 1 < record.Cues.Length ? record.Cues[i + 1].Time : model.duration;
                    float at = cue.StillAt >= 0 ? cue.StillAt : (cue.Time + next) / 2;
                    float limit = Time.realtimeSinceStartup + 30;
                    // The step's own moment, and never before the step is really on screen (event-gated cues wait for the driver).
                    while (model.IsPlaying && (model.Elapsed < at || model.Step < i) && Time.realtimeSinceStartup < limit) yield return null;
                    var texture = Render(cam.targetTexture);
                    File.WriteAllBytes($"{StillsFolder}/{record.Id}_{i + 1}.png", texture.EncodeToPNG());
                    UnityEngine.Object.Destroy(texture);
                    notes.Add($"{record.Id} step {i + 1} at t={model.Elapsed:0.00} (asked {at:0.00}) step shown {model.Step + 1}");
                    written++;
                }
                model.StopAnimation();
            }
        }
        finally
        {
            Time.timeScale = 1;
            File.WriteAllLines("Logs/StepStills.txt", notes);
        }
        yield return new ExitPlayMode();
        AssetDatabase.Refresh();
        Assert.AreEqual(NarrationCatalog.All.Sum(r => r.Cues.Length), written, "one still per cue");
    }

    // ------------------------------------------------------------------ phone captures

    [UnityTest, Timeout(900000)]
    public IEnumerator PhoneCaptures()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!Application.isPlaying) BuildScene();
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        string outDir = Path.GetFullPath("../docs/study-tools-captures");
        Directory.CreateDirectory(outDir);
        Setup(PhoneWidth, PhoneHeight, new Color32(236, 232, 220, 255)); // a lit book page behind the model
        try
        {
            // A bridge with the real registry, so the scan help can offer View in 3D.
            var bridge = new GameObject("RNBridge").AddComponent<RNBridge>();
            bridge.registry = AssetDatabase.LoadAssetAtPath<ExperimentRegistry>("Assets/Experiments/ExperimentRegistry.asset");
            var controls = new GameObject("AR Controls");
            ui = controls.AddComponent<ExperimentLabelButton>();
            canvas = Get<Canvas>("canvas");
            Get<List<GameObject>>("pages").Add(new GameObject("Scanning Page")); // the AR session is scanning
            canvas.renderMode = RenderMode.ScreenSpaceCamera; // overlay canvases cannot be captured in batchmode
            canvas.worldCamera = cam;
            foreach (var part in canvas.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 5;
            yield return Frames(2);
            var safe = Get<RectTransform>("safeAreaRoot");
            safe.anchorMin = Vector2.zero; // full-screen phone without cut-out; batchmode has no real safe area
            safe.anchorMax = Vector2.one;
            Set("densityOverride", PhoneDensity);
            Set("layoutDirty", true);
            var primary = Get<Button>("primary");
            var cardButtons = Get<List<Button>>("cardButtons");

            // 1. Look here on the ammeter while Ohm's law reads the meters.
            var ohm = models[108];
            yield return Show(ohm);
            primary.onClick.Invoke();
            yield return Until(() => ohm.Elapsed >= 5.6f, 20);
            Check(Get<LookHereSchedule>("look").Focus == "Ammeter", "108 cue 3 outlines the ammeter");
            yield return Shot(outDir, "1_look_here_ohm_ammeter", ohm);

            // 2. Quick check answered (Ohm's law).
            Time.timeScale = 3;
            yield return Until(() => ohm.Completed, 20);
            Time.timeScale = 1;
            yield return Frames(2);
            Get<Button>("quick").onClick.Invoke();
            yield return Frames(2);
            cardButtons[0].onClick.Invoke(); // "Ammeter"
            yield return Frames(3);
            Check(Get<TextMeshProUGUI>("cardNote").text.StartsWith("Correct."), "Quick check explains at once");
            yield return Shot(outDir, "3_quick_check_ohm_answered", ohm, 1.7f, 8);
            Get<Button>("quick").onClick.Invoke(); // close

            // 3. Review a step: heating, ice melting.
            var heating = models[13];
            yield return Show(heating);
            Get<Button>("details").onClick.Invoke();
            yield return Frames(2);
            Get<List<Button>>("chips")[1].onClick.Invoke();
            yield return Frames(3);
            Check(Get<Image>("reviewImage").sprite, "melting still loaded");
            Check(Get<TextMeshProUGUI>("reviewText").text.Contains("0 °C") || Get<TextMeshProUGUI>("reviewText").text.Contains("0 °C"), "melting card mentions 0 °C");
            yield return Shot(outDir, "2_review_step_heating_melting", heating, 2.2f, 10);
            Get<Button>("close").onClick.Invoke();

            // 4. Try it yourself after two weights (Hooke's law).
            var hooke = models[9];
            yield return Show(hooke);
            Get<Button>("practice").onClick.Invoke();
            yield return Frames(2);
            cardButtons[1].onClick.Invoke(); // Add weight
            yield return Seconds(3.5f);
            string one = Get<TextMeshProUGUI>("cardText").text;
            cardButtons[1].onClick.Invoke();
            yield return Seconds(3.5f);
            string two = Get<TextMeshProUGUI>("cardText").text;
            notes.Add("practice after 1 weight: " + one.Replace("\n", " / "));
            notes.Add("practice after 2 weights: " + two.Replace("\n", " / "));
            Check(two.Contains("Start mark:") && two.Contains("Weights added: 2"), "readout after two settled weights");
            Check(!primary.interactable, "Play disabled while practising");
            yield return Shot(outDir, "5_try_it_yourself_hooke_two_weights", hooke, 1.7f, 8);
            cardButtons[3].onClick.Invoke(); // Exit
            yield return Frames(2);
            Check(!hooke.Practising, "Exit hands the model back");

            // 5. Scan help: nothing in view, first hint, then the second hint and View in 3D.
            foreach (var m in models.Values) { m.StopAnimation(); m.gameObject.SetActive(false); }
            yield return Seconds(2);
            yield return Shot(outDir, "4_scan_hint", null);
            yield return Seconds(19.5f);
            Check(Get<Button>("view3D").gameObject.activeInHierarchy, "View in 3D offered after 20 s");
            yield return Shot(outDir, "4b_scan_hint_view_in_3d", null);
        }
        finally
        {
            Time.timeScale = 1;
            File.WriteAllLines(Path.Combine(outDir, "captures.txt"), notes);
        }
        yield return new ExitPlayMode();
        Assert.IsFalse(notes.Any(n => n.StartsWith("FAIL")), string.Join("\n", notes.Where(n => n.StartsWith("FAIL"))));
    }

    // ------------------------------------------------------------------ scene and camera

    static void BuildScene()
    {
        var harness = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var source = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
        foreach (var tap in source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true)))
        {
            if (tap.Narration == null) continue;
            var copy = UnityEngine.Object.Instantiate(tap.gameObject);
            copy.name = "Model " + tap.referenceNumber;
            copy.SetActive(false);
            SceneManager.MoveGameObjectToScene(copy, harness);
        }
        EditorSceneManager.CloseScene(source, true);
    }

    void Setup(int width, int height, Color background)
    {
        Application.targetFrameRate = 60;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name.StartsWith("Model ")) models[int.Parse(root.name.Substring(6))] = root.GetComponent<ExperimentTapAnimation>();
        var screen = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam = new GameObject("Phone Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.fieldOfView = 40;
        cam.targetTexture = screen;
        var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

    void Solo(ExperimentTapAnimation model)
    {
        foreach (var other in models.Values)
            if (other != model) { other.StopAnimation(); other.gameObject.SetActive(false); }
        model.gameObject.SetActive(true);
    }

    IEnumerator Show(ExperimentTapAnimation model)
    {
        Solo(model);
        yield return Frames(3);
        Frame(model, 1.05f);
        yield return Frames(3);
    }

    /// From the front and above, like a phone held over the page, with the whole model in view. A positive pitch tilts
    /// the phone down a little so the model sits above an open card, as a student would hold it.
    void Frame(ExperimentTapAnimation model, float margin, float pitch = 0)
    {
        var renderers = model.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer) && !r.GetComponent<TMP_Text>()).ToArray();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        cam.ResetAspect();
        float half = Mathf.Min(cam.fieldOfView * .5f, Mathf.Atan(Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        float radius = b.extents.magnitude;
        float distance = radius / Mathf.Sin(half) * margin;
        cam.transform.position = b.center + new Vector3(0, .7f, -1).normalized * distance;
        cam.transform.LookAt(b.center);
        cam.transform.Rotate(pitch, 0, 0, Space.Self);
        cam.nearClipPlane = distance * .01f;
        cam.farClipPlane = distance * 20;
        if (canvas) canvas.planeDistance = Mathf.Max(cam.nearClipPlane * 2, Mathf.Min(distance * .45f, (distance - radius) * .9f));
    }

    Texture2D Render(RenderTexture rt)
    {
        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;
        return texture;
    }

    IEnumerator Shot(string outDir, string name, ExperimentTapAnimation model, float margin = 1.05f, float pitch = 0)
    {
        if (model) Frame(model, margin, pitch);
        yield return Frames(2);
        Canvas.ForceUpdateCanvases();
        var texture = Composite(cam.targetTexture);
        File.WriteAllBytes(Path.Combine(outDir, $"{name}_{PhoneWidth}x{PhoneHeight}.png"), texture.EncodeToPNG());
        UnityEngine.Object.Destroy(texture);
        notes.Add("SHOT " + name);
    }

    /// TMP vanishes on a camera-space canvas millimetres from the camera, so the scene and the UI are drawn separately
    /// (the UI over black and over white for its exact coverage) and laid over each other in linear space, as on device.
    Texture2D Composite(RenderTexture rt)
    {
        int mask = cam.cullingMask;
        float near = cam.nearClipPlane, far = cam.farClipPlane, plane = canvas.planeDistance;
        var paper = cam.backgroundColor;
        cam.cullingMask = mask & ~(1 << 5);
        canvas.enabled = false;
        var scene = Render(rt);
        canvas.enabled = true;
        cam.cullingMask = 1 << 5;
        cam.nearClipPlane = .3f; cam.farClipPlane = 1000; canvas.planeDistance = 100;
        Canvas.ForceUpdateCanvases();
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate(true, true);
        cam.backgroundColor = Color.black; var black = Render(rt);
        cam.backgroundColor = Color.white; var white = Render(rt);
        cam.cullingMask = mask; cam.nearClipPlane = near; cam.farClipPlane = far; canvas.planeDistance = plane; cam.backgroundColor = paper;
        var s = scene.GetPixels(); var bk = black.GetPixels(); var w = white.GetPixels();
        for (int i = 0; i < s.Length; i++)
        {
            Color bl = bk[i].linear, through = w[i].linear - bl;
            var o = bl + new Color(through.r * s[i].linear.r, through.g * s[i].linear.g, through.b * s[i].linear.b);
            s[i] = new Color(Mathf.Clamp01(o.r), Mathf.Clamp01(o.g), Mathf.Clamp01(o.b)).gamma;
        }
        scene.SetPixels(s);
        scene.Apply();
        UnityEngine.Object.Destroy(black);
        UnityEngine.Object.Destroy(white);
        return scene;
    }

    // ------------------------------------------------------------------ driving

    // Player frames: in an EditMode [UnityTest] a bare `yield return null` is an editor tick, not a game frame.
    static IEnumerator Frames(int n)
    {
        int target = Time.frameCount + n;
        while (Time.frameCount < target) yield return null;
    }

    static IEnumerator Seconds(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    IEnumerator Until(Func<bool> done, float timeout)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!done())
        {
            if (Time.realtimeSinceStartup > end) { Check(false, "timed out"); yield break; }
            yield return null;
        }
    }

    void Check(bool ok, string what) => notes.Add((ok ? "PASS " : "FAIL ") + what);

    T Get<T>(string field) => (T)typeof(ExperimentLabelButton).GetField(field, Any).GetValue(ui);
    void Set(string field, object value) => typeof(ExperimentLabelButton).GetField(field, Any).SetValue(ui, value);
}
