using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Saves each Class 10 book model (geometry, materials and its procedure clip) as an FBX in Library/Class10 FBX, for the
/// mobile app's bake script (Mobile/scripts/bake-class10-unity-models.mjs). Scenes are opened but never saved, and
/// labels and leader lines are left out because they are Unity text, not geometry.
public static class Class10FbxExport
{
    public const string Folder = "Library/Class10 FBX";

    /// Batch entry: Unity -batchmode -quit -projectPath "AR mode class 9" -executeMethod Class10FbxExport.Export
    [MenuItem("PhyXara/Export Class 10 Models For Mobile")]
    public static void Export()
    {
        Directory.CreateDirectory(Folder);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var book = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Class 10 Book")
            ?? throw new InvalidOperationException("SampleScene has no Class 10 Book; run PhyXara/Build Class 10 Book Experiments first.");
        foreach (var entry in Class10Book.Entries)
        {
            var model = book.transform.Find("Class 10 - " + entry.Title + " Image Target/" + entry.Title)
                ?? throw new InvalidOperationException("Class 10 model not found: " + entry.Title);
            var copy = UnityEngine.Object.Instantiate(model.gameObject);
            copy.name = model.name;
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var loose in copy.GetComponentsInChildren<Transform>(true)
                         .Where(t => t && t != copy.transform && (t.name == "Procedure Labels" || t.GetComponent<TMP_Text>() || t.GetComponent<LineRenderer>()))
                         .ToArray())
                if (loose) UnityEngine.Object.DestroyImmediate(loose.gameObject);
            string path = Path.GetFullPath($"{Folder}/Class 10 {entry.Number:00}.fbx");
            try
            {
                // Unity names are kept as-is so the procedure clip still finds its parts.
                if (ModelExporter.ExportObject(path, copy, new ExportModelOptions { ExportFormat = ExportFormat.Binary, UseMayaCompatibleNames = false }) == null)
                    throw new InvalidOperationException("FBX export failed for " + entry.Title);
                Debug.Log("Exported " + path);
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
    }
}
