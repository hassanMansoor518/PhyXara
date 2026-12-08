using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// One-shot: after the next script reload, rebuild the vernier caliper prefab (and its preview PNGs in Docs/)
// if Library/PendingVernierRebuild exists. The flag is deleted first, so this runs only once.
[InitializeOnLoad]
static class PendingModelRebuild
{
    const string Flag = "Library/PendingVernierRebuild";

    static PendingModelRebuild()
    {
        if (!File.Exists(Flag)) return;
        File.Delete(Flag);
        EditorApplication.delayCall += () =>
        {
            try
            {
                VernierCaliperBuilder.BuildAndPreview();
                Debug.Log("[PendingModelRebuild] Vernier caliper rebuilt with the new scales and steel finish.");
            }
            catch (Exception e) { Debug.LogException(e); }
        };
    }
}
