using System.Collections.Generic;
using UnityEngine;

/// The single narration voice for live AR: one non-spatial AudioSource that follows the playing model's cues.
/// Added by ExperimentLabelButton, so it lives and dies with the AR scene's controls.
public sealed class NarrationPlayer : MonoBehaviour
{
    public const string VoiceKey = "phyxara.ar.voice";

    static NarrationPlayer instance;
    static bool? voice;
    static readonly HashSet<string> warned = new HashSet<string>();

    readonly NarrationSchedule schedule = new NarrationSchedule();
    AudioSource source;
    ExperimentTapAnimation speaker;
    // Clips of every model that came into view (25 x 4 short lines at most), so a tap on any ready model has its cue 1.
    readonly Dictionary<int, ResourceRequest[]> clips = new Dictionary<int, ResourceRequest[]>();

    /// Saved choice, read once per app session; on by default.
    public static bool Voice
    {
        get => voice ??= LoadVoice();
        set
        {
            voice = value;
            PlayerPrefs.SetInt(VoiceKey, value ? 1 : 0);
            PlayerPrefs.Save(); // survives an immediate back, pause or kill
            if (!value) Silence();
        }
    }

    public static bool LoadVoice() => PlayerPrefs.GetInt(VoiceKey, 1) != 0;

    /// Cuts the current line now; the run (and its captions) continues and can speak again at its next cue.
    public static void Silence()
    {
        if (instance && instance.source) instance.source.Stop();
    }

    /// Cuts speech and invalidates the run, for session exits. Nothing from the old run can speak afterwards.
    public static void StopAll()
    {
        if (!instance) return;
        Silence();
        instance.schedule.End();
        instance.speaker = null;
    }

    void Awake()
    {
        instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0; // narration is a voice beside the student, not a sound in the scene
    }

    void OnEnable()
    {
        ExperimentTapAnimation.RunStarted += OnRunStarted;
        ExperimentTapAnimation.CueStarted += OnCue;
        ExperimentTapAnimation.RunEnded += OnRunEnded;
    }

    void OnDisable()
    {
        ExperimentTapAnimation.RunStarted -= OnRunStarted;
        ExperimentTapAnimation.CueStarted -= OnCue;
        ExperimentTapAnimation.RunEnded -= OnRunEnded;
        StopAll();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// Starts loading the clips of a model that came into view, off the cue path. Once per experiment.
    public void Prepare(ExperimentTapAnimation model)
    {
        var record = model ? model.Narration : null;
        if (record == null || clips.ContainsKey(record.Id)) return;
        var requests = new ResourceRequest[record.Cues.Length];
        for (int i = 0; i < requests.Length; i++)
            requests[i] = Resources.LoadAsync<AudioClip>(NarrationCatalog.ClipFolder + "/" + record.Cues[i].Clip);
        clips[record.Id] = requests;
    }

    void OnRunStarted(ExperimentTapAnimation model)
    {
        source.Stop();
        Prepare(model);
        speaker = model;
        schedule.Begin(model.Run, model.Narration?.Cues.Length ?? 0);
    }

    void OnRunEnded(ExperimentTapAnimation model)
    {
        if (model != speaker) return; // an older run ending never silences the newer one
        source.Stop();
        schedule.End();
        speaker = null;
    }

    void OnCue(ExperimentTapAnimation model, int step)
    {
        var record = model.Narration;
        if (model != speaker || record == null || !clips.TryGetValue(record.Id, out var requests)) return;
        var cue = record.Cues[step];
        var request = requests[step];
        var clip = request.isDone ? request.asset as AudioClip : null; // still loading = too late for this cue
        if (request.isDone && !clip && warned.Add(cue.Clip))
            Debug.LogWarning($"[Narration] Missing clip Resources/{NarrationCatalog.ClipFolder}/{cue.Clip} (caption shown, voice skipped)", this);
        source.Stop(); // a newer step never talks over an older line
        if (!schedule.MaySpeak(model.Run, step, Voice, model.Elapsed, cue.WindowEnd, clip ? clip.length : float.PositiveInfinity))
            return;
        source.clip = clip;
        source.Play();
    }

    void Update()
    {
        // Any dropout cuts the line at once, even inside the model's visual grace period.
        if (source.isPlaying && (!speaker || !speaker.IsTracked)) source.Stop();
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        var model = speaker;
        StopAll();
        if (model && model.IsPlaying) model.StopAnimation(); // background ends the run; the student starts a fresh one
    }

    // Losing focus (call, assistant, audio interruption) cuts the line only; the run and captions continue.
    void OnApplicationFocus(bool focused)
    {
        if (!focused) Silence();
    }
}
