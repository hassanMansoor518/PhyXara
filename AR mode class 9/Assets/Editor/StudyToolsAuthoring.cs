using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using Vuforia;

/// Authoring checks for the AR study tools (Look here targets, review steps, quick checks).
/// Batchmode: -executeMethod StudyToolsAuthoring.Validate (throws on failure) or StudyToolsAuthoring.DumpParts.
/// Step stills: PhyXara > Study Tools > Capture Step Stills, or -runTests -testPlatform EditMode -testFilter StudyToolsCaptures.StepStills
public static class StudyToolsAuthoring
{
    static readonly string[] Scenes = { "Assets/Scenes/SampleScene.unity", MobileARSetup.ScenePath };

    /// Writes every model's part paths (with renderer kind) and its page target size, for authoring focus targets.
    [MenuItem("PhyXara/Study Tools/Dump Model Parts")]
    public static void DumpParts()
    {
        var text = new StringBuilder();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(MobileARSetup.ScenePath);
            foreach (var tap in Models(scene).OrderBy(t => t.referenceNumber))
            {
                var target = tap.GetComponentInParent<ImageTargetBehaviour>(true);
                text.AppendLine($"== {tap.referenceNumber} {tap.name} driver={(tap.driver ? tap.driver.GetType().Name : "-")} " +
                    $"clip={(tap.animationPlayer && tap.animationPlayer.clip ? tap.animationPlayer.clip.name : "-")} " +
                    $"target={(target ? target.TargetName : "-")} targetScale={(target ? target.transform.localScale.ToString("F4") : "-")} " +
                    $"modelLocalScale={tap.transform.localScale.ToString("F5")}");
                foreach (var part in tap.GetComponentsInChildren<Transform>(true))
                {
                    var renderer = part.GetComponent<Renderer>();
                    text.AppendLine($"  {FocusPath.Of(tap.transform, part)}{(renderer ? " [" + renderer.GetType().Name + "]" : "")}");
                }
            }
        }
        finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/ModelParts.txt", text.ToString());
        Debug.Log("MODEL_PARTS_OK Logs/ModelParts.txt");
    }

    /// Every Look here and Quick check part resolves on the saved models of both scenes, every cue has Review text, and
    /// every quiz is well formed. Missing step stills are listed (they are simply not shown at runtime).
    [MenuItem("PhyXara/Study Tools/Validate")]
    public static void Validate()
    {
        var errors = new List<string>();
        var found = new HashSet<int>();
        foreach (var record in NarrationCatalog.All)
        {
            var quiz = record.Quiz;
            if (quiz == null || quiz.Options.Length < 2 || quiz.Options.Length > 3 || quiz.Correct < 0 || quiz.Correct >= quiz.Options.Length)
                errors.Add($"{record.Id}: quick check missing or malformed");
            for (int i = 0; i < record.Cues.Length; i++)
                if (string.IsNullOrEmpty(record.Cues[i].StepTitle) || string.IsNullOrEmpty(record.Cues[i].StepText))
                    errors.Add($"{record.Id} cue {i + 1}: no Review a step text");
        }
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                foreach (var tap in Models(scene))
                {
                    var record = tap.Narration;
                    if (record == null) continue;
                    found.Add(record.Id);
                    var targets = record.Cues.Select(c => c.Focus).Append(record.Quiz?.Focus).Where(f => f != null);
                    foreach (var focus in targets)
                        if (!FocusPath.Find(tap.transform, focus)) errors.Add($"{record.Id} in {Path.GetFileNameWithoutExtension(path)}: part '{focus}' not found");
                }
            }
        }
        finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        foreach (var record in NarrationCatalog.All)
            if (!found.Contains(record.Id)) errors.Add($"{record.Id}: no saved model in {string.Join(", ", Scenes)}");
        var missing = NarrationCatalog.All.SelectMany(r => r.Cues.Select((c, i) => $"{r.Id}_{i + 1}"))
            .Where(still => !File.Exists($"Assets/Resources/StepStills/{still}.png")).ToList();
        if (errors.Count > 0) throw new Exception("Study tools check failed:\n" + string.Join("\n", errors));
        Debug.Log($"STUDY_TOOLS_OK {NarrationCatalog.All.Length} experiments; missing stills: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}");
    }

    /// Poses each saved model at each cue's teaching moment and writes Assets/Resources/StepStills/<id>_<step>.png.
    [MenuItem("PhyXara/Study Tools/Capture Step Stills")]
    public static void CaptureStills() =>
        ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            testNames = new[] { "StudyToolsCaptures.StepStills" }
        }));

    static IEnumerable<ExperimentTapAnimation> Models(UnityEngine.SceneManagement.Scene scene) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true));
}

/// Step stills import as small compressed sprites for the Details card.
sealed class StepStillsImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/StepStills/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 512;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }
}
