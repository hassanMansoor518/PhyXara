using NUnit.Framework;
using UnityEngine;

/// Run: -runTests -testPlatform EditMode -testFilter SafeAreaTests
public sealed class SafeAreaTests
{
    static readonly Vector2 Phone = new Vector2(720, 1600);

    [Test]
    public void NormalNotchSafeAreaIsKept() =>
        Assert.AreEqual(new Rect(0, 0, 720, 1520), ExperimentLabelButton.UsableSafeArea(new Rect(0, 0, 720, 1520), Phone));

    [Test]
    public void EmptyOrOffscreenSafeAreaFallsBackToFullView()
    {
        var full = new Rect(Vector2.zero, Phone);
        Assert.AreEqual(full, ExperimentLabelButton.UsableSafeArea(Rect.zero, Phone));
        Assert.AreEqual(full, ExperimentLabelButton.UsableSafeArea(new Rect(0, 0, 20, 1600), Phone));
        Assert.AreEqual(full, ExperimentLabelButton.UsableSafeArea(new Rect(700, 0, 1080, 2400), Phone));
    }

    [Test]
    public void LargerThanViewIsClippedToView() =>
        Assert.AreEqual(new Rect(Vector2.zero, Phone), ExperimentLabelButton.UsableSafeArea(new Rect(0, 0, 1080, 2400), Phone));
}
