using UnityEditor;
using UnityEngine;

/// Narration clips: short mono speech, decoded on load so a cue starts with no decode latency on the phone.
sealed class NarrationAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/" + NarrationCatalog.ClipFolder + "/")) return;
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = true;
        importer.loadInBackground = true;
        // Clips are mastered to -18 LUFS; Unity's peak "Normalize" would undo that matching. No public API for it.
        var serialized = new SerializedObject(importer);
        var normalize = serialized.FindProperty("m_Normalize");
        if (normalize != null && normalize.boolValue) { normalize.boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .6f;
        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        settings.sampleRateOverride = 22050; // speech band; keeps the APK small
        importer.defaultSampleSettings = settings;
    }
}
