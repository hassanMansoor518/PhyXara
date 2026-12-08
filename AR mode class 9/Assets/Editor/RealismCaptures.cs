using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vuforia;

/// Unity editor previews (NOT phone captures) of Ohm's law (108), the Vernier caliper (1) and the calorimeter (12), rendered
/// inside the saved mobile AR scene with its own lights, reflections and the Android ("Mobile") quality level, no MSAA,
/// standing on a plain white page on a desk. Views: front and 35° to the side, both from 30° above the page, plus an
/// arm's-length phone view (0.4 m) and close-ups. Output: ../docs/realism-captures/{before|after}. The scene is never saved.
/// Batchmode: -executeMethod RealismCaptures.Before / RealismCaptures.After.
public static class RealismCaptures
{
    const int Width = 1080, Height = 1350;

    public static void Before() => Render("before");

    [MenuItem("PhyXara/Render Realism Captures (after)")]
    public static void After() => Render("after");

    /// Batch entry: rebuild through the project's own authoring paths (Class 10 boards and lighting, calorimeter bake,
    /// caliper finishes, mobile scene), run the validators, then render the "after" previews.
    public static void RebuildValidateAndCapture()
    {
        Class10Setup.Build();
        BakeReferenceExperiments.RebuildCalorimeter();
        VernierCaliperBuilder.RefreshMaterials();
        MobileARSetup.Build();
        Class10Review.Validate();
        NarrationCatalogCheck.Run();
        PulleyBoardReview.Run();
        After();
    }

    static void Render(string folder)
    {
        string output = Path.GetFullPath("../docs/realism-captures/" + folder);
        Directory.CreateDirectory(output);
        int quality = QualitySettings.GetQualityLevel();
        QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Mobile"), true);
        RenderTexture texture = null;
        try
        {
            var scene = EditorSceneManager.OpenScene(MobileARSetup.ScenePath);
            // Created after the scene load: opening a scene unloads unreferenced assets, a render texture included.
            texture = new RenderTexture(Width, Height, 24) { antiAliasing = 1 };
            var taps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true)).ToArray();
            foreach (var r in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true))) r.enabled = false;
            var camera = new GameObject("Capture camera").AddComponent<Camera>();
            camera.fieldOfView = 60; // portrait phone camera
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.46f, .45f, .43f);
            camera.targetTexture = texture;
            var notes = new List<string> { "Unity editor previews rendered in " + MobileARSetup.ScenePath + " (Mobile quality, no MSAA). Not phone captures." };

            var ohm = Show(taps, 108, t => t.animationPlayer.clip.SampleAnimation(t.gameObject, 12), true);
            Shot(camera, ohm, 0, 30, output, "ohm-108-front");
            Shot(camera, ohm, 35, 30, output, "ohm-108-angle35");
            ohm.title.enabled = false;
            Shot(camera, ohm, 0, 40, output, "ohm-108-armlength-front", .40f);
            Shot(camera, ohm, 0, 12, output, "ohm-108-dials", 0, "Ammeter", "Voltmeter");
            ohm.tap.animationPlayer.clip.SampleAnimation(ohm.tap.gameObject, 2.9f);
            Shot(camera, ohm, 0, 12, output, "ohm-108-dials-t2.9", 0, "Ammeter", "Voltmeter");
            notes.Add("108 needle fraction of full scale (ammeter, voltmeter) by time: " + string.Join("  ", new[] { 0, 2.5f, 2.8f, 3, 3.2f, 3.5f, 4, 6, 9, 9.5f, 12 }.Select(time =>
            {
                ohm.tap.animationPlayer.clip.SampleAnimation(ohm.tap.gameObject, time);
                return $"{time}s {Reading(ohm.tap, "Ammeter"):0.000}/{Reading(ohm.tap, "Voltmeter"):0.000}";
            })));
            notes.AddRange(CablesThroughSolids(ohm.tap.transform));
            Hide(ohm);
            // The other electrical boards share the meters, leads and the floating 3D title (the only label shown in AR).
            foreach (int number in new[] { 109, 110, 111 })
            {
                var board = Show(taps, number, t => t.animationPlayer.clip.SampleAnimation(t.gameObject, 12), true);
                Shot(camera, board, 0, 30, output, $"circuit-{number}-front");
                Shot(camera, board, 35, 30, output, $"circuit-{number}-angle35");
                notes.AddRange(CablesThroughSolids(board.tap.transform).Select(line => number + ": " + line));
                Hide(board);
            }

            var vernier = Show(taps, 1, t =>
            {
                var caliper = t.GetComponent<VernierCaliperController>();
                typeof(VernierCaliperController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(caliper, null);
                caliper.PlayAnimation();
                caliper.SetOpeningMm(caliper.animationWorkpieceMm);
                caliper.StopAnimation();
            });
            Shot(camera, vernier, 0, 30, output, "vernier-01-front");
            Shot(camera, vernier, 35, 30, output, "vernier-01-angle35");
            Shot(camera, vernier, 0, 55, output, "vernier-01-scales", 0, "Slider");
            Hide(vernier);

            var calorimeter = Show(taps, 12, t => t.animationPlayer.clip.SampleAnimation(t.gameObject, 7.9f));
            Shot(camera, calorimeter, 0, 30, output, "calorimeter-12-front-t7.9");
            Shot(camera, calorimeter, 0, 25, output, "calorimeter-12-cup-t7.9", 0, "Calorimeter", "Thermometer A");
            calorimeter.tap.animationPlayer.clip.SampleAnimation(calorimeter.tap.gameObject, 11.8f);
            Shot(camera, calorimeter, 35, 30, output, "calorimeter-12-angle35-t11.8");
            Shot(camera, calorimeter, 35, 25, output, "calorimeter-12-cup-angle35-t11.8", 0, "Calorimeter", "Thermometer A");
            Hide(calorimeter);

            File.WriteAllLines(Path.Combine(output, "README.txt"), notes);
            foreach (var line in notes) Debug.Log("REALISM_CAPTURE " + line);
        }
        finally
        {
            QualitySettings.SetQualityLevel(quality, true);
            if (texture) UnityEngine.Object.DestroyImmediate(texture);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("REALISM_CAPTURES_OK: " + output);
    }

    sealed class Subject
    {
        public ExperimentTapAnimation tap;
        public ImageTargetBehaviour target;
        public Renderer[] shown;
        public GameObject desk;
        public Renderer title;
    }

    static Subject Show(ExperimentTapAnimation[] taps, int number, Action<ExperimentTapAnimation> pose, bool withTitle = false)
    {
        var tap = taps.Single(t => t.referenceNumber == number);
        for (var t = tap.transform; t; t = t.parent) t.gameObject.SetActive(true);
        pose(tap);
        var hidden = new HashSet<Renderer>();
        foreach (var label in tap.labels ?? Array.Empty<TextMeshPro>()) if (label) hidden.Add(label.GetComponent<Renderer>());
        if (tap.procedureLabel) hidden.Add(tap.procedureLabel.GetComponent<Renderer>());
        var shown = tap.GetComponentsInChildren<Renderer>(true)
            .Where(r => !hidden.Contains(r) && r.gameObject.activeInHierarchy && !(r is LineRenderer) && !r.name.StartsWith("Page Reveal")).ToArray();
        foreach (var r in shown) r.enabled = true;
        var target = tap.GetComponentInParent<ImageTargetBehaviour>(true);
        Renderer title = null;
        if (withTitle && tap.labels != null && tap.labels.Length > 0 && tap.labels[0])
        {
            tap.labels[0].gameObject.SetActive(true);
            tap.labels[0].alpha = 1;
            tap.labels[0].ForceMeshUpdate();
            title = tap.labels[0].GetComponent<Renderer>();
            title.enabled = true;
        }
        return new Subject { tap = tap, target = target, shown = shown, desk = Desk(target), title = title };
    }

    static void Hide(Subject s)
    {
        foreach (var r in s.shown) r.enabled = false;
        if (s.title) s.title.enabled = false;
        UnityEngine.Object.DestroyImmediate(s.desk);
    }

    /// A plain white page the size of the target on a light desk, so the apparatus is seen standing on something.
    static GameObject Desk(ImageTargetBehaviour target)
    {
        var root = new GameObject("Capture desk");
        root.transform.SetPositionAndRotation(target.transform.position, target.transform.rotation);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        Quad(root.transform, "Desk", new Vector2(2, 2), -.0008f, new Color(.62f, .55f, .47f), .35f);
        var size = target.GetSize();
        Quad(root.transform, "Page", size.x > 0 ? size : new Vector2(.2f, .14f), -.0003f, new Color(.93f, .92f, .89f), .1f);
        return root;

        void Quad(Transform parent, string name, Vector2 size, float y, Color color, float smoothness)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = Vector3.up * y;
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
            quad.transform.localScale = new Vector3(size.x, size.y, 1) / parent.lossyScale.x;
            var material = new Material(lit) { color = color };
            material.SetFloat("_Smoothness", smoothness);
            quad.GetComponent<Renderer>().sharedMaterial = material;
        }
    }

    /// Camera on the reader's side of the page (target -Z), turned yaw degrees round the page normal, pitch degrees above
    /// the page. distance 0 frames the parts (or the named parts); otherwise the camera stands that many metres away.
    static void Shot(Camera camera, Subject s, float yaw, float pitch, string output, string file, float distance = 0, params string[] parts)
    {
        var solid = s.shown.Where(r => !r.GetComponent<TMP_Text>()).ToArray();
        if (parts.Length > 0)
            solid = solid.Where(r => parts.Any(p => r.transform.GetComponentsInParent<Transform>(true).Any(t => t.name == p))).ToArray();
        if (solid.Length == 0) throw new InvalidOperationException("Nothing to frame for " + file);
        var bounds = solid[0].bounds;
        foreach (var r in solid) bounds.Encapsulate(r.bounds);
        var page = s.target.transform;
        var direction = page.rotation * (Quaternion.Euler(0, -yaw, 0) * new Vector3(0, Mathf.Sin(pitch * Mathf.Deg2Rad), -Mathf.Cos(pitch * Mathf.Deg2Rad)));
        float horizontal = Mathf.Atan(Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) * Width / Height);
        float range = distance > 0 ? distance : bounds.extents.magnitude / Mathf.Sin(horizontal) * 1.02f;
        camera.transform.position = bounds.center + direction * range;
        camera.transform.LookAt(bounds.center, page.up);
        camera.nearClipPlane = range * .05f;
        camera.farClipPlane = range * 20;
        // The app billboards the title towards the camera at its authored place above the apparatus.
        if (s.title && s.title.enabled) s.title.transform.rotation = camera.transform.rotation;
        camera.Render();
        camera.Render(); // the first render after loading warms up the material variants
        var previous = RenderTexture.active;
        RenderTexture.active = camera.targetTexture;
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(output, file + "_unity-preview.png"), image.EncodeToPNG());
        RenderTexture.active = previous;
        UnityEngine.Object.DestroyImmediate(image);
    }

    /// Needle position as a fraction of full scale (0 at -65°... the left stop, 1 at the right stop).
    static float Reading(ExperimentTapAnimation tap, string meter)
    {
        var needle = tap.transform.Find(meter + "/Needle pivot");
        return needle ? Mathf.InverseLerp(65, -65, Mathf.DeltaAngle(0, needle.localEulerAngles.z)) : float.NaN;
    }

    /// Lists cable sample points that pass through a meter, supply, key or rheostat body (bounds test, 0.3 mm tolerance).
    static IEnumerable<string> CablesThroughSolids(Transform model)
    {
        var solids = model.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.name == "Meter housing" || f.name == "Power supply housing" || f.name == "Key base" || f.name == "Rheostat base" || f.name == "Resistance box").ToArray();
        var found = new List<string>();
        foreach (var cable in model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == "Insulated cable"))
        {
            var vertices = cable.sharedMesh.vertices;
            foreach (var solid in solids)
            {
                var b = solid.sharedMesh.bounds;
                b.Expand(-.6f);
                int inside = vertices.Count(v => b.Contains(solid.transform.InverseTransformPoint(cable.transform.TransformPoint(v))));
                if (inside > 0) found.Add($"CABLE_THROUGH_SOLID {cable.transform.parent.name} -> {solid.transform.parent.name}/{solid.name}: {inside} vertices");
            }
        }
        if (found.Count == 0) found.Add("CABLES_CLEAR: no lead passes through a meter, supply, key or rheostat body");
        return found;
    }
}
