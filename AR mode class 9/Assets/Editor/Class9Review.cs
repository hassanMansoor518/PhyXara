using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vuforia;

/// Renders every Class 9 book model inside the real AR scene (same lights and materials), seen from the front and
/// a little above like the book's pictures, into ../docs/class9-review/model-N.png. Also renders frames of the
/// "rising out of the book" reveal as reveal-N-F.png. The scene is never saved.
public static class Class9Review
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    static readonly float[] SampleTimes = { 0, 0, 0, 0, 0, 7, 7, 0, 0, 9, 7, 7, 2, 11 };

    /// Batch entry point: rebuild the Class 9 procedural models, reinstall their procedures, rebuild the caliper,
    /// then render the review images.
    public static void RebuildAndRender()
    {
        BakeReferenceExperiments.RebuildBookAnimations();
        ExperimentProcedureSetup.Install();
        VernierCaliperBuilder.Build();
        Render();
    }

    [MenuItem("PhyXara/Render Class 9 Review")]
    public static void Render()
    {
        string output = Path.GetFullPath("../docs/class9-review");
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var taps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true))
            .Where(t => t.referenceNumber >= 1 && t.referenceNumber <= 13).OrderBy(t => t.referenceNumber).ToArray();
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).ToArray();
        foreach (var r in all) r.enabled = false;

        var camera = new GameObject("Review camera").AddComponent<Camera>();
        camera.fieldOfView = 26;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.93f, .93f, .91f);
        camera.nearClipPlane = .001f;
        camera.farClipPlane = 20;
        var texture = new RenderTexture(1600, 1200, 24) { antiAliasing = 4 };
        camera.targetTexture = texture;

        foreach (var tap in taps)
        {
            int number = tap.referenceNumber;
            for (var t = tap.transform; t; t = t.parent) t.gameObject.SetActive(true);
            if (tap.animationPlayer && tap.animationPlayer.clip)
                tap.animationPlayer.clip.SampleAnimation(tap.gameObject, Mathf.Min(SampleTimes[number], tap.animationPlayer.clip.length));
            var shown = ModelRenderers(tap);
            foreach (var r in shown) r.enabled = true;
            Frame(camera, tap, shown);
            Save(camera, texture, Path.Combine(output, $"model-{number}.png"));
            File.WriteAllLines(Path.Combine(output, $"liquids-{number}.txt"), tap.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name.Contains("water") || r.name.Contains("flame") || r.name.Contains("Outer") || r.name.Contains("Inner"))
                .Select(r => $"{r.name}\tenabled={r.enabled}\tactive={r.gameObject.activeInHierarchy}\tshown={shown.Contains(r)}\t" +
                    $"bounds={r.bounds.center:F4}/{r.bounds.size:F4}\tlossy={r.transform.lossyScale:F4}\t" +
                    $"verts={(r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.vertexCount : -1)}\t" +
                    $"tris={(r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : -1)}"));
            // Material inventory: renderer path, material asset, shader, colour, metallic/smoothness and base map.
            File.WriteAllLines(Path.Combine(output, $"materials-{number}.txt"), shown.Where(r => !r.GetComponent<TMP_Text>())
                .SelectMany(r => r.sharedMaterials.Where(m => m).Select(m =>
                    $"{r.name}\t{m.name}\t{AssetDatabase.GetAssetPath(m)}\t{m.shader.name}\t" +
                    $"{(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")}\t" +
                    $"M{(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1):0.00} S{(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1):0.00}\t" +
                    $"{(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")) : "-")}"))
                .Distinct());
            if (number == 12 || number == 13) RenderLabelled(camera, texture, tap, shown, Path.Combine(output, $"model-{number}-labels.png"));
            if (number == 12)
            {
                // Flame check: close-up of the burner flame, then the same with the water material swapped in.
                var flames = shown.Where(r => r.name == "Outer flame" || r.name == "Inner cone").ToArray();
                Frame(camera, tap, flames);
                Save(camera, texture, Path.Combine(output, "flame-12.png"));
                var original = flames.Select(f => f.sharedMaterial).ToArray();
                var water = shown.First(r => r.name == "Boiler water").sharedMaterial;
                foreach (var f in flames) f.sharedMaterial = water;
                Save(camera, texture, Path.Combine(output, "flame-12-water.png"));
                for (int i = 0; i < flames.Length; i++) flames[i].sharedMaterial = original[i];
                File.WriteAllLines(Path.Combine(output, "flame-12.txt"), flames.Select(f => $"{f.name} {f.bounds} layer={f.gameObject.layer} " +
                    $"queue={f.sharedMaterial.renderQueue} shadow={f.shadowCastingMode} mask={camera.cullingMask} " +
                    $"kw={string.Join(",", f.sharedMaterial.shaderKeywords)} mesh={f.GetComponent<MeshFilter>().sharedMesh.name} " +
                    $"normals={f.GetComponent<MeshFilter>().sharedMesh.normals.Take(40).Select(n => n.ToString("F2")).Aggregate((x, y) => x + y)}"));
            }
            if (number == 13)
            {
                tap.animationPlayer.clip.SampleAnimation(tap.gameObject, 2);
                Frame(camera, tap, shown);
                Save(camera, texture, Path.Combine(output, "model-13-t2.0.png"));
            }
            if (number == 12)
                foreach (float time in new[] { 5.2f, 7.6f, 11.8f })
                {
                    tap.animationPlayer.clip.SampleAnimation(tap.gameObject, time);
                    Frame(camera, tap, shown);
                    Save(camera, texture, Path.Combine(output, $"model-12-t{time:0.0}.png"));
                }
            foreach (var r in shown) r.enabled = false;
        }

        // Reveal frames for a few models: drive the runtime reveal in edit mode through its private methods.
        foreach (int number in new[] { 4, 9, 10 })
        {
            var tap = taps.FirstOrDefault(t => t.referenceNumber == number);
            if (!tap) continue;
            var shown = ModelRenderers(tap);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(ExperimentTapAnimation);
            type.GetMethod("Awake", flags).Invoke(tap, null);
            type.GetMethod("SetRevealTracking", flags).Invoke(tap, new object[] { true });
            var advance = type.GetMethod("AdvanceReveal", flags);
            var mask = tap.transform.root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Page Reveal")).ToArray();
            var target = tap.GetComponentInParent<ImageTargetBehaviour>(true);
            var page = target ? target.GetComponent<Renderer>() : null;
            foreach (var r in shown) r.enabled = true;
            if (page) page.enabled = true;
            Frame(camera, tap, shown);
            float[] times = { .35f, .7f, 1.05f, 1.8f };
            float previous = 0;
            for (int f = 0; f < times.Length; f++)
            {
                advance.Invoke(tap, new object[] { times[f] - previous });
                previous = times[f];
                Save(camera, texture, Path.Combine(output, $"reveal-{number}-{f + 1}.png"));
            }
            foreach (var r in shown) r.enabled = false;
            if (page) page.enabled = false;
            foreach (var r in mask) r.enabled = false;
        }

        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(texture);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("CLASS9_REVIEW_OK: rendered " + taps.Length + " models into " + output);
    }

    /// Shows the part labels and leader lines the way the app does when labels are switched on, and frames them too.
    static void RenderLabelled(Camera camera, RenderTexture texture, ExperimentTapAnimation tap, Renderer[] shown, string path)
    {
        if (tap.labels == null || tap.labels.Length < 3) return;
        var labels = tap.labels.Skip(2).Where(l => l).ToArray();
        foreach (var label in labels)
        {
            label.gameObject.SetActive(true);
            label.GetComponent<Renderer>().enabled = true;
            label.alpha = 1;
            label.ForceMeshUpdate();
        }
        foreach (var line in tap.leaderLines.Where(l => l)) { line.gameObject.SetActive(true); line.enabled = true; }
        Frame(camera, tap, shown.Concat(labels.Select(l => l.GetComponent<Renderer>())).ToArray());
        tap.UpdateLabels(camera);
        Save(camera, texture, path);
        // Leader lines aim at the bounds centre of each labelled part; list what feeds it.
        File.WriteAllLines(Path.ChangeExtension(path, ".txt"), tap.labelledParts.Where(p => p).SelectMany(p =>
            p.GetComponentsInChildren<Renderer>(true).Select(r => $"{p.name}\t{r.name}\t{r.GetType().Name}\t{r.bounds.center:F4}\t{r.bounds.size:F4}")));
        foreach (var label in labels) label.GetComponent<Renderer>().enabled = false;
        foreach (var line in tap.leaderLines.Where(l => l)) line.enabled = false;
    }

    static Renderer[] ModelRenderers(ExperimentTapAnimation tap)
    {
        var hidden = new System.Collections.Generic.HashSet<Renderer>();
        foreach (var label in tap.labels ?? Array.Empty<TextMeshPro>()) if (label) hidden.Add(label.GetComponent<Renderer>());
        if (tap.procedureLabel) hidden.Add(tap.procedureLabel.GetComponent<Renderer>());
        foreach (var line in tap.leaderLines ?? Array.Empty<LineRenderer>()) if (line) hidden.Add(line);
        return tap.GetComponentsInChildren<Renderer>(true)
            .Where(r => !hidden.Contains(r) && r.gameObject.activeInHierarchy && !(r is LineRenderer) && !r.name.StartsWith("Page Reveal")).ToArray();
    }

    static void Frame(Camera camera, ExperimentTapAnimation tap, Renderer[] shown)
    {
        var solid = shown.Where(r => !r.GetComponent<TMP_Text>() || (tap.labels != null && tap.labels.Contains(r.GetComponent<TextMeshPro>()))).ToArray();
        var bounds = solid.Length > 0 ? solid[0].bounds : new Bounds(tap.transform.position, Vector3.one * .1f);
        foreach (var r in solid) bounds.Encapsulate(r.bounds);
        // Front of every model faces its local -Z; the book draws apparatus from the front, slightly above.
        var model = tap.transform;
        var local = new Vector3(.28f, .42f, -1);
        // Imported models turned 180° to face the reader: keep the camera on the reader's side of the page.
        if (model.Find("Book orientation")) local = new Vector3(-local.x, local.y, -local.z);
        var direction = model.TransformDirection(local.normalized).normalized;
        float radius = bounds.extents.magnitude;
        float distance = radius / Mathf.Sin(camera.fieldOfView * .5f * Mathf.Deg2Rad) * .92f;
        camera.transform.position = bounds.center + direction * distance;
        camera.transform.LookAt(bounds.center, model.up);
        camera.nearClipPlane = distance * .02f;
        camera.farClipPlane = distance * 4;
    }

    static void Save(Camera camera, RenderTexture texture, string path)
    {
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = texture;
        var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        RenderTexture.active = previous;
        UnityEngine.Object.DestroyImmediate(image);
    }
}
