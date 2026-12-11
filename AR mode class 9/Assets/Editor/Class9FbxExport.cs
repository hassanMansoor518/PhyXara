using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Saves every Class 9 book model as a standalone FBX file (geometry, materials, textures and its tap animation) in
/// Assets/Experiments/Models/Class 9 FBX, and swaps the code-built hierarchy in both AR scenes for a prefab variant of
/// that file. Tap animations, controllers, colliders, labels and image-target links carry over. Text and leader lines
/// stay Unity objects because FBX has no live text.
public static class Class9FbxExport
{
    const string Folder = "Assets/Experiments/Models/Class 9 FBX";
    static readonly string[] Scenes = { "Assets/Scenes/SampleScene.unity", MobileARSetup.ScenePath };

    /// Batch entry: rebuild the code models with the latest changes, reinstall their labels, export, then render the review.
    public static void RebuildExportAndRender()
    {
        BakeReferenceExperiments.RebuildBookAnimations();
        ExperimentProcedureSetup.Install();
        Export();
        Class9Review.Render();
    }

    /// Batch entry after caliper or label changes, run on the code-built scenes (restore them from Library/BeforeFbxExport):
    /// rebuild the caliper prefab, reinstall labels, export, then render the review.
    public static void RebuildCaliperExportAndRender()
    {
        VernierCaliperBuilder.Build();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // the build dirties the scratch scene
        ExperimentProcedureSetup.Install();
        Export();
        Class9Review.Render();
    }

    [MenuItem("PhyXara/Export Class 9 Models to FBX")]
    public static void Export()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory("Library/BeforeFbxExport");
        foreach (var path in Scenes)
        {
            // Keep the first backup: it is the code-built scene to restore if a later run goes wrong.
            var backup = Path.Combine("Library/BeforeFbxExport", Path.GetFileName(path));
            if (!File.Exists(backup)) File.Copy(path, backup);
            var scene = EditorSceneManager.OpenScene(path);
            var taps = Taps(scene);
            if (taps.Length != 13) throw new InvalidOperationException($"Expected 13 Class 9 models in {path}, found {taps.Length}");
            var linksBefore = taps.ToDictionary(t => t.referenceNumber, Links);
            // One FBX per model shared by both scenes; each scene keeps its own prefab variant of it.
            string suffix = path == MobileARSetup.ScenePath ? " Mobile" : "";
            var missingBefore = Missing(scene);
            foreach (var tap in taps) Convert(tap, suffix);
            var broken = Missing(scene).Except(missingBefore).ToArray();
            if (broken.Length > 0) throw new InvalidOperationException($"{path}: links broken by the export: " + string.Join("; ", broken));
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
            // Reload from disk: every label, line and caption link must have been saved.
            scene = EditorSceneManager.OpenScene(path);
            foreach (var tap in Taps(scene))
            {
                var lost = linksBefore[tap.referenceNumber].Except(Links(tap)).ToArray();
                if (lost.Length > 0)
                    throw new InvalidOperationException($"{path}: model {tap.referenceNumber} lost {string.Join(", ", lost)} on reload (restore from {backup})");
            }
            Debug.Log($"CLASS9_FBX_OK: 13 models in {path} now use FBX files from {Folder}");
        }
        AssetDatabase.SaveAssets();
    }

    static void Convert(ExperimentTapAnimation tap, string suffix)
    {
        var model = tap.gameObject;
        var root = model.transform;
        // Parts of a prefab instance (the vernier) cannot be re-parented; the converter unpacks it anyway.
        if (PrefabUtility.IsPartOfPrefabInstance(model))
            PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(model), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        int number = tap.referenceNumber;
        string file = $"{number:00} {string.Concat(model.name.Split(Path.GetInvalidFileNameChars()))}";
        int geometry = model.GetComponentsInChildren<MeshRenderer>(true).Count(r => !Loose(r.transform));
        var manager = UnityEngine.Object.FindObjectsByType<ReferenceImageExperiments>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
        var linked = new SerializedObject(manager).FindProperty("experiments");
        bool hasEntry = Enumerable.Range(0, linked.arraySize).Any(i => linked.GetArrayElementAtIndex(i).FindPropertyRelative("Model").objectReferenceValue == model.GetComponent<Animation>() && model.GetComponent<Animation>());

        // Lift labels, printed captions and leader lines out of the hierarchy so they are not baked into the FBX.
        var lifted = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t != root && Loose(t) && !Between(t, root).Any(Loose))
            .Select(t => (item: t, parent: t.parent, index: t.GetSiblingIndex())).ToList();
        // Keep local values both ways: the new parts only take their final transforms after conversion.
        foreach (var l in lifted) l.item.SetParent(null, false);

        // The converter renames repeated names across the model; do it now and point the animation clips at the new names.
        var oldPaths = root.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => AnimationUtility.CalculateTransformPath(t, root));
        typeof(ConvertToNestedPrefab).GetMethod("EnforceUniqueNames", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, new object[] { new[] { model } });
        var renamed = oldPaths.Where(p => p.Key != root).GroupBy(p => p.Value).ToDictionary(g => g.Key, g => AnimationUtility.CalculateTransformPath(g.First().Key, root));
        foreach (var clip in AnimationUtility.GetAnimationClips(model))
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (AnimationUtility.GetAnimatedObject(model, binding) || !renamed.TryGetValue(binding.path, out var path)) continue;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                AnimationUtility.SetEditorCurve(clip, binding, null);
                var moved = binding;
                moved.path = path;
                AnimationUtility.SetEditorCurve(clip, moved, curve);
            }
            EditorUtility.SetDirty(clip);
        }
        var parentPaths = lifted.Select(l => AnimationUtility.CalculateTransformPath(l.parent, root)).ToArray();

        // The converter drops some links: ones to scene objects outside the model (labels, captions, image target) are
        // saved empty, and ones to a component it has not copied yet (model 2's controller) come out empty. Note every
        // link to a scene object now and set it again on the converted model.
        var links = new List<(string path, Type type, int index, string property, Func<Transform, UnityEngine.Object> value)>();
        foreach (var component in root.GetComponentsInChildren<Component>(true).Where(c => c && !(c is Transform)))
        {
            var property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.propertyPath != "m_GameObject"
                    && (property.objectReferenceValue is GameObject || property.objectReferenceValue is Component))
                    links.Add((AnimationUtility.CalculateTransformPath(component.transform, root), component.GetType(),
                        Array.IndexOf(component.GetComponents(component.GetType()), component), property.propertyPath, Locate(property.objectReferenceValue, root)));
        }

        var instance = ConvertToNestedPrefab.ConvertToPrefabVariant(model,
            fbxFullPath: Path.GetFullPath($"{Folder}/{file}.fbx"),
            prefabFullPath: Path.GetFullPath($"{Folder}/{file}{suffix}.prefab"),
            // Maya-style names ("Pivoted_bar") would break the tap clips and labels, which find parts by name.
            convertOptions: new ConvertToPrefabVariantOptions { ExportFormat = ExportFormat.Binary, UseMayaCompatibleNames = false });
        if (!instance) throw new InvalidOperationException($"Could not convert model {number} ({model.name})");
        // The FBX carries the clip too, so its import adds an Animator; the model keeps playing through its Animation.
        var animator = instance.GetComponent<Animator>();
        if (animator) animator.enabled = false;

        for (int i = 0; i < lifted.Count; i++)
        {
            var parent = At(instance.transform, parentPaths[i]);
            if (!parent) throw new InvalidOperationException($"Model {number}: no part {parentPaths[i]} to hold {lifted[i].item.name}");
            lifted[i].item.SetParent(parent, false);
            lifted[i].item.SetSiblingIndex(Mathf.Min(lifted[i].index, parent.childCount - 1));
        }

        foreach (var group in links.GroupBy(o => (o.path, o.type, o.index)))
        {
            var component = At(instance.transform, group.Key.path)?.GetComponents(group.Key.type).ElementAtOrDefault(group.Key.index);
            if (!component) throw new InvalidOperationException($"Model {number}: no {group.Key.type.Name} on {group.Key.path} to relink");
            var relink = new SerializedObject(component);
            foreach (var o in group)
            {
                var value = o.value(instance.transform);
                if (!value) throw new InvalidOperationException($"Model {number}: {group.Key.type.Name}.{o.property} on {group.Key.path} has no target after export");
                relink.FindProperty(o.property).objectReferenceValue = value;
            }
            relink.ApplyModifiedProperties();
        }
        // The converter (and the Animator switch above) set values straight on the instance; only recorded overrides survive a save.
        foreach (var c in instance.GetComponentsInChildren<Component>(true))
            if (c && PrefabUtility.IsPartOfPrefabInstance(c) && !PrefabUtility.IsAddedComponentOverride(c))
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);

        // Self-check: same geometry, working animation, labels still point at parts, image target still drives it.
        var converted = instance.GetComponent<ExperimentTapAnimation>();
        if (!converted || converted.referenceNumber != number) throw new InvalidOperationException($"Model {number} lost its tap animation");
        int after = instance.GetComponentsInChildren<MeshRenderer>(true).Count(r => !Loose(r.transform) && !Between(r.transform, instance.transform).Any(Loose));
        if (after != geometry) throw new InvalidOperationException($"Model {number}: {geometry} parts before export, {after} after");
        foreach (var clip in AnimationUtility.GetAnimationClips(instance))
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (!AnimationUtility.GetAnimatedObject(instance, binding))
                    throw new InvalidOperationException($"Model {number}: animation lost part {binding.path}");
        if (converted.labelledParts != null && converted.labelledParts.Any(p => !p)) throw new InvalidOperationException($"Model {number}: a label lost its part");
        linked = new SerializedObject(manager).FindProperty("experiments");
        if (hasEntry && !Enumerable.Range(0, linked.arraySize).Any(i => linked.GetArrayElementAtIndex(i).FindPropertyRelative("Model").objectReferenceValue == instance.GetComponent<Animation>()))
            throw new InvalidOperationException($"Model {number}: image target no longer drives the converted model");
    }

    static ExperimentTapAnimation[] Taps(UnityEngine.SceneManagement.Scene scene) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true))
            .Where(t => t.referenceNumber >= 1 && t.referenceNumber <= 13).OrderBy(t => t.referenceNumber).ToArray();

    /// Finds the same object again after the model is replaced: objects outside the model stay, parts inside it are found by path.
    static Func<Transform, UnityEngine.Object> Locate(UnityEngine.Object value, Transform root)
    {
        if (!Inside(value, root)) return _ => value;
        var go = value as GameObject ?? ((Component)value).gameObject;
        var path = AnimationUtility.CalculateTransformPath(go.transform, root);
        if (value is GameObject) return r => At(r, path)?.gameObject;
        var type = value.GetType();
        int index = Array.IndexOf(go.GetComponents(type), value);
        return r => At(r, path)?.GetComponents(type).ElementAtOrDefault(index);
    }

    static Transform At(Transform root, string path) => path.Length == 0 ? root : root.Find(path);

    static bool Inside(UnityEngine.Object value, Transform root) =>
        value is GameObject go ? go.transform.IsChildOf(root) : value is Component c && c.transform.IsChildOf(root);

    /// Links the tap script holds (labels, leader lines, parts, captions, image target); compared before export and after reload.
    static HashSet<string> Links(Component tap)
    {
        var links = new HashSet<string>();
        var property = new SerializedObject(tap).GetIterator();
        while (property.Next(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue) links.Add(property.propertyPath);
        return links;
    }

    static bool Loose(Transform t) => t.name == "Procedure Labels" || t.GetComponent<TMP_Text>() || t.GetComponent<LineRenderer>();

    /// Ancestors of t below root.
    static IEnumerable<Transform> Between(Transform t, Transform root)
    {
        for (var p = t.parent; p && p != root; p = p.parent) yield return p;
    }

    /// Every link in the scene that points at an object that no longer exists.
    static HashSet<string> Missing(UnityEngine.SceneManagement.Scene scene)
    {
        var missing = new HashSet<string>();
        foreach (var component in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).Where(c => c))
        {
            var property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference && !property.objectReferenceValue && property.objectReferenceInstanceIDValue != 0)
                    missing.Add($"{AnimationUtility.CalculateTransformPath(component.transform, null)} {component.GetType().Name}.{property.propertyPath}");
        }
        return missing;
    }
}
