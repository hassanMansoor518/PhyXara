using NUnit.Framework;
using UnityEngine;

/// Pure logic behind the AR study tools: scan hint hysteresis, Look here scheduling, Quick check, Hooke practice.
public sealed class StudyToolsLogicTests
{
    [Test]
    public void ScanHintsWaitOutDropoutsAndEscalateOneAtATime()
    {
        var scan = new ScanHelp();
        scan.Update(false, 0);
        Assert.AreEqual(ScanHelp.KeepInView, scan.Hint, "first hint while searching");
        scan.Update(false, 7.9f);
        Assert.AreEqual(ScanHelp.KeepInView, scan.Hint);
        scan.Update(false, 8);
        Assert.AreEqual(ScanHelp.FlatNoGlare, scan.Hint, "second hint after 8 s");
        Assert.IsFalse(scan.OfferPreview);
        scan.Update(false, 20);
        Assert.IsTrue(scan.OfferPreview, "View in 3D after 20 s");

        scan.Update(true, 21);
        scan.Update(true, 21.3f);
        Assert.IsFalse(scan.Found, "found only after 0.4 s in view");
        scan.Update(true, 21.45f);
        Assert.IsTrue(scan.Found);
        Assert.IsNull(scan.Hint);
        Assert.IsFalse(scan.OfferPreview, "offer recedes once found");

        scan.Update(false, 22);
        scan.Update(false, 22.5f);
        scan.Update(true, 22.55f);
        Assert.IsTrue(scan.Found, "a 0.55 s dropout never shows a hint");
        Assert.IsNull(scan.Hint);

        scan.Update(false, 23);
        scan.Update(false, 23.59f);
        Assert.IsNull(scan.Hint);
        scan.Update(false, 23.65f);
        Assert.AreEqual(ScanHelp.KeepInView, scan.Hint, "real loss after 0.6 s starts at the first hint again");
    }

    [Test]
    public void ThreeLossesInAMinuteOfferThePreview()
    {
        var scan = new ScanHelp();
        float t = 0;
        scan.Update(true, t);
        for (int loss = 1; loss <= 3; loss++)
        {
            scan.Update(false, t += 1);
            scan.Update(false, t += 1); // counted as lost (> 0.6 s), searching only 1 s
            if (loss == 3) break;
            Assert.IsFalse(scan.OfferPreview, "loss " + loss);
            scan.Update(true, t += 1);
            scan.Update(true, t += 1); // found again
        }
        Assert.IsTrue(scan.OfferPreview, "third loss within a minute");
        scan.Reset();
        Assert.IsFalse(scan.OfferPreview);
    }

    [Test]
    public void LookHereBelongsToItsRunAndFades()
    {
        var look = new LookHereSchedule();
        look.Show(5, "Ammeter", "Ammeter", 4.8f, 2);
        Assert.AreEqual(0, look.Alpha(6, 5), "another run never shows this run's mark");
        Assert.AreEqual(.5f, look.Alpha(5, 4.8f + LookHereSchedule.FadeIn / 2), 1e-4f, "fades in");
        Assert.AreEqual(1, look.Alpha(5, 6));
        Assert.Greater(look.Alpha(5, 4.8f + 2 + LookHereSchedule.FadeOut / 2), 0, "fades out");
        Assert.AreEqual(0, look.Alpha(5, 4.8f + 2 + LookHereSchedule.FadeOut));
        Assert.IsNull(look.Focus, "cleared once faded");

        look.Show(7, "Ammeter", "Ammeter", 0, 2);
        look.Clear(); // Stop
        Assert.AreEqual(0, look.Alpha(7, 1));
        look.Show(8, "Ammeter", "Ammeter", 0, 2); // Replay: a new run shows it again
        Assert.AreEqual(1, look.Alpha(8, 1));

        var cue = new NarrationCatalog.Cue(4, 9, "x");
        Assert.AreEqual(LookHereSchedule.MaxHold, LookHereSchedule.HoldFor(cue, 9));
        Assert.AreEqual(LookHereSchedule.MinHold, LookHereSchedule.HoldFor(cue, 4.5f));
    }

    [Test]
    public void QuickCheckExplainsAndRetries()
    {
        var quiz = new NarrationCatalog.Quiz("Which meter?", 0, "It is in series.", "Ammeter", "Ammeter", "Ammeter", "Voltmeter");
        var state = new QuickCheckState();
        state.Open(quiz);
        Assert.IsFalse(state.Answered);
        Assert.IsNull(state.Feedback);
        Assert.IsTrue(state.Answer(1));
        Assert.IsFalse(state.Correct);
        Assert.AreEqual("Not quite. The answer is Ammeter. It is in series.", state.Feedback);
        Assert.IsFalse(state.Answer(0), "one answer until Try again");
        state.Retry();
        Assert.IsFalse(state.Answered);
        Assert.IsFalse(state.Answer(5), "out of range");
        Assert.IsTrue(state.Answer(0));
        Assert.IsTrue(state.Correct);
        StringAssert.StartsWith("Correct. ", state.Feedback);
    }

    [Test]
    public void EveryExperimentHasReviewStepsAndAValidQuickCheck()
    {
        foreach (var record in NarrationCatalog.All)
        {
            var quiz = record.Quiz;
            Assert.IsNotNull(quiz, $"{record.Id} quick check");
            Assert.That(quiz.Options.Length, Is.InRange(2, 3), $"{record.Id} options");
            Assert.That(quiz.Correct, Is.InRange(0, quiz.Options.Length - 1), $"{record.Id} correct option");
            foreach (var cue in record.Cues)
                Assert.IsFalse(string.IsNullOrEmpty(cue.StepTitle) || string.IsNullOrEmpty(cue.StepText), $"{record.Id} '{cue.Caption}' review text");
        }
    }

    [Test]
    public void HookePracticeAddsOneWeightAtATimeAndSettles()
    {
        var practice = new HookePractice(2);
        Assert.IsTrue(practice.Settled, "start mark readable at once");
        Assert.IsFalse(practice.Remove(), "cannot go below no weights");
        Assert.IsTrue(practice.Add());
        Assert.IsFalse(practice.Settled, "no reading while it moves");
        float time = 0;
        while (!practice.Settled && time < 10) { practice.Tick(1 / 60f); time += 1 / 60f; }
        Assert.IsTrue(practice.Settled, "settles");
        Assert.Less(time, 6, "within a few seconds");
        Assert.AreEqual(1, practice.Position);
        Assert.IsTrue(practice.Add());
        Assert.IsFalse(practice.Add(), "the model's own limit");
        Assert.AreEqual(2, practice.Weights);
        practice.Tick(.05f);
        Assert.AreNotEqual(2, practice.Position, "bounces on the way");
        practice.Reset();
        Assert.IsTrue(practice.Settled);
        Assert.AreEqual(0, practice.Weights);
        Assert.AreEqual(0, practice.Position);
    }

    [Test]
    public void TimeAtInvertsRisingAndFallingCurves()
    {
        var times = new[] { 0f, 1, 2 };
        Assert.AreEqual(1.5f, HookePractice.TimeAt(times, new[] { 0f, 10, 20 }, 15), 1e-4f);
        Assert.AreEqual(.5f, HookePractice.TimeAt(times, new[] { 40f, 30, 20 }, 35), 1e-4f);
        Assert.AreEqual(0, HookePractice.TimeAt(times, new[] { 40f, 30, 20 }, 50));
        Assert.AreEqual(2, HookePractice.TimeAt(times, new[] { 40f, 30, 20 }, 0));
    }

    [Test]
    public void FocusPathFindsNestedAndDeduplicatedNames()
    {
        var root = new GameObject("Model").transform;
        try
        {
            Transform Child(Transform parent, string name) { var t = new GameObject(name).transform; t.SetParent(parent); return t; }
            var air = Child(root, "Weight in air");
            Child(air, "Dial face");
            var water = Child(root, "Apparent weight");
            var dial = Child(Child(water, "Housing"), "Dial face 1");
            var exact = Child(root, "Thermometer");
            Child(root, "Thermometer 3");
            Assert.AreSame(dial, FocusPath.Find(root, "Apparent weight/Dial face"), "de-duplicated name, at any depth");
            Assert.AreSame(exact, FocusPath.Find(root, "Thermometer"), "an exact name wins");
            Assert.IsNull(FocusPath.Find(root, "Apparent weight/Needle"), "missing part");
            Assert.IsNull(FocusPath.Find(root, "Dial"), "a prefix alone is not a match");
        }
        finally { Object.DestroyImmediate(root.gameObject); }
    }
}
