using System.Collections.Generic;
using UnityEngine;

/// When the "Look here" outline shows: one focus at a time, owned by the run (token) that set it, on that run's clock.
public sealed class LookHereSchedule
{
    public const float FadeIn = .25f, FadeOut = .4f, MinHold = 1.2f, MaxHold = 3f;

    public string Focus { get; private set; }
    public string Label { get; private set; }
    int run;
    float start, hold;

    /// How long a cue's focus holds: until the next boundary, kept between 1.2 and 3 seconds.
    public static float HoldFor(NarrationCatalog.Cue cue, float nextTime) => Mathf.Clamp(nextTime - cue.Time, MinHold, MaxHold);

    public void Show(int run, string focus, string label, float start, float hold)
    {
        this.run = run; Focus = focus; Label = label; this.start = start; this.hold = hold;
    }

    public void Clear() => Focus = Label = null;

    /// Opacity at <paramref name="now"/>; 0 (and cleared) once faded, 0 for any other run.
    public float Alpha(int run, float now)
    {
        if (Focus == null || run != this.run) return 0;
        float t = now - start;
        if (t >= hold + FadeOut) { Clear(); return 0; }
        return Mathf.Clamp01(Mathf.Min(t / FadeIn, (hold + FadeOut - t) / FadeOut));
    }
}

/// Scan guidance with hysteresis: a diagram counts as lost only after 0.6 s and as found after 0.4 s, so brief
/// dropouts never flicker the hint. One hint at a time; "View in 3D" after 20 s searching or 3 losses in a minute.
public sealed class ScanHelp
{
    public const float LostDelay = .6f, FoundDelay = .4f, SecondHintAfter = 8, OfferAfter = 20, LossWindow = 60;
    public const int OfferLosses = 3;
    public const string KeepInView = "Keep the whole diagram in view.", FlatNoGlare = "Hold the page flat and move away from glare.";

    bool started, raw, found;
    float rawSince, searchingSince;
    readonly List<float> losses = new List<float>();

    public bool Found => found;
    public string Hint { get; private set; }
    /// Latched until a diagram is found again, so the offer does not blink as old losses age out.
    public bool OfferPreview { get; private set; }

    public void Update(bool seen, float now)
    {
        if (!started) { started = true; raw = found = seen; rawSince = searchingSince = now; }
        if (seen != raw) { raw = seen; rawSince = now; }
        if (raw != found && now - rawSince >= (raw ? FoundDelay : LostDelay))
        {
            found = raw;
            if (found) OfferPreview = false;
            else { searchingSince = rawSince; losses.Add(rawSince); }
        }
        losses.RemoveAll(t => now - t > LossWindow);
        if (found) { Hint = null; return; }
        float searching = now - searchingSince;
        Hint = searching >= SecondHintAfter ? FlatNoGlare : KeepInView;
        if (searching >= OfferAfter || losses.Count >= OfferLosses) OfferPreview = true;
    }

    /// Session closed: the next scan starts fresh.
    public void Reset()
    {
        started = false;
        losses.Clear();
        Hint = null;
        OfferPreview = false;
    }
}

/// One multiple-choice check: answer, immediate explanation, retry.
public sealed class QuickCheckState
{
    public NarrationCatalog.Quiz Quiz { get; private set; }
    public int Chosen { get; private set; } = -1;
    public bool Answered => Chosen >= 0;
    public bool Correct => Answered && Chosen == Quiz.Correct;

    public void Open(NarrationCatalog.Quiz quiz) { Quiz = quiz; Chosen = -1; }

    public bool Answer(int option)
    {
        if (Quiz == null || Answered || option < 0 || option >= Quiz.Options.Length) return false;
        Chosen = option;
        return true;
    }

    public void Retry() => Chosen = -1;

    public string Feedback => !Answered ? null
        : (Correct ? "Correct. " : $"Not quite. The answer is {Quiz.Options[Quiz.Correct]}. ") + Quiz.Explanation;
}

/// Try it yourself on a spring: one weight at a time within the model's own limit. The load bounces and settles like a
/// real loaded spring; a reading is offered only once it has settled. Position is in weight steps (0..Max).
public sealed class HookePractice
{
    const float Omega = 2 * Mathf.PI * 1.3f, Damping = .4f, Step = 1 / 240f;
    public const float SettleHold = .3f;

    public readonly int MaxWeights;
    public int Weights { get; private set; }
    public float Position { get; private set; }
    float velocity, settledFor = SettleHold;

    public HookePractice(int maxWeights) => MaxWeights = Mathf.Max(0, maxWeights);

    public bool Settled => settledFor >= SettleHold;

    public bool Add() => Set(Weights + 1);
    public bool Remove() => Set(Weights - 1);

    /// Repeatable start: no added weights, spring at rest, start mark readable at once.
    public void Reset()
    {
        Weights = 0;
        Position = velocity = 0;
        settledFor = SettleHold;
    }

    bool Set(int weights)
    {
        if (weights < 0 || weights > MaxWeights) return false;
        Weights = weights;
        settledFor = 0;
        return true;
    }

    public void Tick(float deltaTime)
    {
        for (float left = Mathf.Max(0, deltaTime); left > 0; left -= Step)
        {
            float dt = Mathf.Min(Step, left);
            velocity += (-Omega * Omega * (Position - Weights) - 2 * Damping * Omega * velocity) * dt;
            Position += velocity * dt;
        }
        bool still = Mathf.Abs(Position - Weights) < .01f && Mathf.Abs(velocity) < .02f;
        settledFor = still ? settledFor + Mathf.Max(0, deltaTime) : 0;
        if (Settled) { Position = Weights; velocity = 0; }
    }

    /// Inverts a monotonic sampled curve: the time at which <paramref name="values"/> reaches <paramref name="value"/>.
    public static float TimeAt(float[] times, float[] values, float value)
    {
        int last = values.Length - 1;
        bool rising = values[last] >= values[0];
        if (rising ? value <= values[0] : value >= values[0]) return times[0];
        if (rising ? value >= values[last] : value <= values[last]) return times[last];
        for (int i = 1; i <= last; i++)
            if (rising ? values[i] >= value : values[i] <= value)
                return Mathf.Lerp(times[i - 1], times[i], Mathf.InverseLerp(values[i - 1], values[i], value));
        return times[last];
    }
}
