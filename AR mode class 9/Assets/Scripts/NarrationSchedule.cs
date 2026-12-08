using System;

/// Pure cue and speech rules for one narrated run (no Unity calls, so EditMode tests can drive it).
public sealed class NarrationSchedule
{
    /// Silence kept after a clip before its window closes.
    public const float Margin = .15f;

    int run = -1;
    bool[] attempted;

    /// Latest cue reached at <paramref name="now"/>, never below <paramref name="current"/>: a frame that crosses
    /// several boundaries lands on the newest one and the skipped cues are never started.
    public static int Next(int current, NarrationCatalog.Cue[] cues, float now, Func<string, bool> eventReached)
    {
        for (int i = cues.Length - 1; i > current; i--)
            if (now >= cues[i].Time && (cues[i].Event == null || eventReached(cues[i].Event)))
                return i;
        return current;
    }

    public void Begin(int run, int cueCount)
    {
        this.run = run;
        attempted = new bool[cueCount];
    }

    public void End()
    {
        run = -1;
        attempted = null;
    }

    public bool IsCurrent(int run) => attempted != null && run == this.run;

    /// One attempt per cue per run. A stale run, Voice off, a missing clip (length = infinity) or too little window
    /// left all consume the attempt silently, so a line is never queued, replayed or spoken late.
    public bool MaySpeak(int run, int cue, bool voice, float now, float windowEnd, float clipLength)
    {
        if (!IsCurrent(run) || cue < 0 || cue >= attempted.Length || attempted[cue]) return false;
        attempted[cue] = true;
        return voice && clipLength + Margin <= windowEnd - now;
    }
}
