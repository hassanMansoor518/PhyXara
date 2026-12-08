using NUnit.Framework;
using UnityEngine;

public sealed class NarrationScheduleTests
{
    static readonly NarrationCatalog.Cue[] Cues =
    {
        new NarrationCatalog.Cue(0, 2, "One"), new NarrationCatalog.Cue(2, 4, "Two", "done"),
        new NarrationCatalog.Cue(4, 6, "Three"), new NarrationCatalog.Cue(6, 8, "Four")
    };

    [Test]
    public void EachBoundaryStartsExactlyOnce()
    {
        var started = new int[Cues.Length];
        int step = -1;
        for (float t = 0; t <= 8; t += 1 / 30f)
        {
            int next = NarrationSchedule.Next(step, Cues, t, _ => t >= 2.5f);
            if (next != step) started[step = next]++;
        }
        CollectionAssert.AreEqual(new[] { 1, 1, 1, 1 }, started);
    }

    [Test]
    public void SkippedBoundariesCollapseToTheLatestAndEventsGate()
    {
        Assert.AreEqual(3, NarrationSchedule.Next(0, Cues, 7, _ => true));
        Assert.AreEqual(0, NarrationSchedule.Next(0, Cues, 3, _ => false), "event cue waits for its driver state");
        Assert.AreEqual(2, NarrationSchedule.Next(2, Cues, 0, _ => true), "never moves backwards");
    }

    [Test]
    public void OneAttemptPerCueAndStaleRunsAreSilent()
    {
        var schedule = new NarrationSchedule();
        schedule.Begin(7, 4);
        Assert.IsFalse(schedule.MaySpeak(6, 0, true, 0, 2, 1), "stale run");
        Assert.IsTrue(schedule.MaySpeak(7, 0, true, 0, 2, 1));
        Assert.IsFalse(schedule.MaySpeak(7, 0, true, 0, 2, 1), "no replay within a run");
        Assert.IsFalse(schedule.MaySpeak(7, 1, false, 2, 4, 1), "voice off consumes the cue");
        Assert.IsFalse(schedule.MaySpeak(7, 1, true, 2.5f, 4, 1), "voice turned on mid-step waits for the next cue");
        Assert.IsFalse(schedule.MaySpeak(7, 2, true, 5, 6, 1), "too little window left");
        Assert.IsFalse(schedule.MaySpeak(7, 3, true, 6, 8, float.PositiveInfinity), "missing clip");
        schedule.End();
        Assert.IsFalse(schedule.MaySpeak(7, 3, true, 6, 8, 1), "ended run");
        schedule.Begin(8, 4);
        Assert.IsTrue(schedule.MaySpeak(8, 0, true, 0, 2, 1.8f), "a fresh run speaks its first cue");
    }

    /// A dropout shorter than the tracking grace cuts the line (NarrationPlayer) and pauses the run; after reacquiring,
    /// the interrupted cue is never spoken again and only later cues speak.
    [Test]
    public void SubGraceDropoutNeverReplaysTheInterruptedCue()
    {
        var schedule = new NarrationSchedule();
        schedule.Begin(3, 4);
        int step = NarrationSchedule.Next(-1, Cues, 0, _ => true);
        Assert.IsTrue(schedule.MaySpeak(3, step, true, 0, 2, 1), "cue 1 starts");
        // Dropout at 0.5 s: the clip is stopped and Elapsed stays at 0.5 while the page is lost.
        Assert.AreEqual(step, NarrationSchedule.Next(step, Cues, .5f, _ => false), "reacquired mid-step: no new boundary");
        Assert.IsFalse(schedule.MaySpeak(3, step, true, .5f, 2, 1), "the interrupted cue is not replayed");
        step = NarrationSchedule.Next(step, Cues, 2.6f, _ => true);
        Assert.AreEqual(1, step);
        Assert.IsTrue(schedule.MaySpeak(3, step, true, 2.6f, 4, 1), "the next cue speaks normally");
    }

    [Test]
    public void VoiceDefaultsOnAndReadsTheSavedChoice()
    {
        bool had = PlayerPrefs.HasKey(NarrationPlayer.VoiceKey);
        int saved = PlayerPrefs.GetInt(NarrationPlayer.VoiceKey, 1);
        try
        {
            PlayerPrefs.DeleteKey(NarrationPlayer.VoiceKey);
            Assert.IsTrue(NarrationPlayer.LoadVoice());
            PlayerPrefs.SetInt(NarrationPlayer.VoiceKey, 0);
            Assert.IsFalse(NarrationPlayer.LoadVoice());
        }
        finally
        {
            if (had) PlayerPrefs.SetInt(NarrationPlayer.VoiceKey, saved); else PlayerPrefs.DeleteKey(NarrationPlayer.VoiceKey);
        }
    }
}
