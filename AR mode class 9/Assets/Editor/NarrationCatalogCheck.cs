using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhyXara.Bridge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Release check for AR narration: catalog completeness, cue timing against both saved scenes, and clip fit.
/// Batchmode: -executeMethod NarrationCatalogCheck.Run (throws, so Unity exits non-zero, when anything fails).
public static class NarrationCatalogCheck
{
    static readonly string[] Scenes = { "Assets/Scenes/SampleScene.unity", MobileARSetup.ScenePath };

    [MenuItem("PhyXara/Validate Narration")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save scenes and exit Play Mode before validating narration.");

        var errors = new List<string>();
        void Check(bool ok, string message) { if (!ok) errors.Add(message); }

        var expected = Enumerable.Range(1, 13).Concat(Enumerable.Range(101, 12)).ToArray();
        var ids = NarrationCatalog.All.Select(r => r.Id).ToArray();
        Check(ids.Length == 25 && ids.Distinct().Count() == 25 && !expected.Except(ids).Any(),
            "Catalog must hold the 25 unique IDs 1-13 and 101-112; has " + string.Join(",", ids));

        // Durations and drivers come from the saved scenes, so the catalog is checked against what students see.
        var models = new Dictionary<int, ExperimentTapAnimation>();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                var taps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true)).ToArray();
                var numbers = taps.Select(t => t.referenceNumber).ToArray();
                Check(numbers.Length == 25 && numbers.Distinct().Count() == 25 && !expected.Except(numbers).Any(),
                    $"{path}: expected one model for each catalog ID; found {string.Join(",", numbers.OrderBy(n => n))}");
                foreach (var tap in taps)
                {
                    if (models.TryGetValue(tap.referenceNumber, out var other))
                        Check(Mathf.Approximately(other.duration, tap.duration),
                            $"{tap.referenceNumber}: duration differs between scenes ({other.duration} vs {tap.duration})");
                    else models[tap.referenceNumber] = tap;
                    if (tap.animationPlayer && tap.animationPlayer.clip)
                        Check(Mathf.Abs(tap.animationPlayer.clip.length - tap.duration) < .05f,
                            $"{path} {tap.referenceNumber}: clip is {tap.animationPlayer.clip.length:0.##} s but the run is {tap.duration} s");
                    foreach (var cue in NarrationCatalog.Find(tap.referenceNumber)?.Cues ?? Array.Empty<NarrationCatalog.Cue>())
                        Check(cue.Event == null ||
                            (cue.Event == NarrationCatalog.VernierClamped && tap.driver is VernierCaliperController) ||
                            (cue.Event == NarrationCatalog.PlaneFinished && tap.driver is InclinedPlaneController),
                            $"{path} {tap.referenceNumber}: cue event '{cue.Event}' has no matching driver");
                }
            }

            int clips = 0;
            foreach (var record in NarrationCatalog.All)
            {
                string id = record.Id.ToString("00");
                float duration = models.TryGetValue(record.Id, out var model) ? model.duration : 0;
                Check(new[] { record.Title, record.Watch, record.Why, record.Reading, record.Check, record.Answer }.All(s => !string.IsNullOrWhiteSpace(s)),
                    id + ": Title, Details sections, Check and answer are all required");
                Check(record.Cues.Length == 4, id + ": expected 4 cues");
                for (int i = 0; i < record.Cues.Length; i++)
                {
                    var cue = record.Cues[i];
                    string at = $"{id} cue {i + 1}";
                    float next = i + 1 < record.Cues.Length ? record.Cues[i + 1].Time : duration;
                    Check(!string.IsNullOrWhiteSpace(cue.Caption), at + ": empty caption");
                    Check(cue.Caption.Split(' ').Length <= 7, at + ": caption over 7 words: " + cue.Caption);
                    Check(i == 0 ? cue.Time == 0 : cue.Time > record.Cues[i - 1].Time, at + ": cue times must start at 0 and ascend");
                    Check(cue.Time < duration, $"{at}: starts at {cue.Time} s, after the {duration} s run");
                    Check(cue.WindowEnd > cue.Time && cue.WindowEnd <= next + .001f,
                        $"{at}: window {cue.Time}-{cue.WindowEnd} s must end by the next cue or the run end ({next} s)");
                    var clip = Resources.Load<AudioClip>(NarrationCatalog.ClipFolder + "/" + cue.Clip);
                    Check(clip, $"{at}: missing clip Assets/Resources/{NarrationCatalog.ClipFolder}/{cue.Clip}.wav");
                    if (!clip) continue;
                    clips++;
                    Check(clip.length + NarrationSchedule.Margin <= cue.WindowEnd - cue.Time,
                        $"{at}: '{cue.Caption}' is {clip.length:0.00} s; window {cue.WindowEnd - cue.Time:0.00} s leaves no {NarrationSchedule.Margin} s margin");
                }
            }
            Check(clips == 100, $"{clips}/100 clips present");
        }
        finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }

        string result = errors.Count == 0
            ? "PASS: 25 narration records, 100 cues and clips; both scenes resolve every ID; every clip fits its window."
            : $"FAIL ({errors.Count}):\n" + string.Join("\n", errors);
        File.WriteAllText("../docs/narration-validation.txt", result + "\n");
        if (errors.Count > 0) throw new InvalidOperationException("NARRATION_VALIDATION_FAILED " + result);
        Debug.Log("NARRATION_VALIDATION_OK: " + result);
    }
}
