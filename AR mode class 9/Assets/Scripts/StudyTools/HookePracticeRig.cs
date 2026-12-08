using System.Linq;
using UnityEngine;

/// Bridges Try it yourself to the saved Hooke's law model (ref 09). That model has no HookesLawController: its load,
/// stretch and pointer come from one baked clip. The rig reuses exactly that behaviour: it samples the clip's own
/// loading run, notes the pointer reading at which each slotted weight appears (the model's limit: every
/// "Additional weight" under "Hanging masses"), and poses the clip at the reading for the chosen load.
/// Readings are taken off the model's ruler ("Ruler graduations" = 0 cm, 1 unit = 1 mm).
public sealed class HookePracticeRig
{
    public const int Reference = 9;
    const float SampleStep = .01f;

    readonly ExperimentTapAnimation model;
    readonly AnimationClip clip;
    readonly Transform pointer, zero;
    readonly Transform[] weights;
    readonly Vector3[] loadedScale;
    readonly float[] times, readings, weightReadings;

    public int MaxWeights => weights.Length;
    /// Pointer reading with no added weight, in mm on the model's scale.
    public float StartMarkMm => weightReadings[0];
    /// How much larger than real the model's scale is drawn (1 = real size).
    public readonly float Enlargement;

    public static bool Supports(ExperimentTapAnimation model) =>
        model && model.referenceNumber == Reference && model.animationPlayer && model.animationPlayer.clip &&
        FocusPath.Find(model.transform, "Hanging masses/Pointer") && FocusPath.Find(model.transform, "Ruler graduations");

    /// Null when the model lacks the parts or the clip has no loading run to reuse.
    public static HookePracticeRig Create(ExperimentTapAnimation model)
    {
        if (!Supports(model)) return null;
        var rig = new HookePracticeRig(model);
        return rig.weights.Length > 0 && rig.times.Length > 1 ? rig : null;
    }

    HookePracticeRig(ExperimentTapAnimation model)
    {
        this.model = model;
        clip = model.animationPlayer.clip;
        pointer = FocusPath.Find(model.transform, "Hanging masses/Pointer");
        zero = FocusPath.Find(model.transform, "Ruler graduations");
        var load = FocusPath.Find(model.transform, "Hanging masses");
        // The bake names duplicates "Additional weight", "Additional weight 2", ...; the lowest is hung first.
        weights = load.Cast<Transform>().Where(t => t.name.StartsWith("Additional weight")).OrderBy(t => t.localPosition.y).ToArray();

        // Sample the whole clip once; the loading run ends at the lowest pointer reading and starts at the last moment
        // before it with the unloaded reading.
        int count = Mathf.FloorToInt(clip.length / SampleStep) + 1;
        var allTimes = new float[count];
        var allReadings = new float[count];
        var shown = new int[count];
        for (int i = 0; i < count; i++)
        {
            allTimes[i] = Mathf.Min(clip.length, i * SampleStep);
            clip.SampleAnimation(model.gameObject, allTimes[i]);
            allReadings[i] = Reading();
            shown[i] = weights.Count(w => w.localScale.y > .5f);
        }
        int bottom = 0;
        for (int i = 1; i < count; i++) if (allReadings[i] < allReadings[bottom]) bottom = i;
        int top = bottom;
        while (top > 0 && allReadings[top - 1] > allReadings[top] + 1e-4f) top--;
        times = allTimes.Skip(top).Take(bottom - top + 1).ToArray();
        readings = allReadings.Skip(top).Take(bottom - top + 1).ToArray();

        clip.SampleAnimation(model.gameObject, allTimes[bottom]);
        loadedScale = weights.Select(w => w.localScale).ToArray();
        weightReadings = new float[weights.Length + 1];
        weightReadings[0] = readings[0];
        for (int k = 1; k <= weights.Length; k++)
        {
            int first = System.Array.FindIndex(shown, top, bottom - top + 1, n => n >= k);
            weightReadings[k] = first < 0 ? readings[readings.Length - 1] : allReadings[first];
        }

        // World units are metres (Vuforia pages too), so one ruler millimetre spans 0.001 world units at real size.
        Enlargement = zero.parent.TransformVector(Vector3.up).magnitude / .001f;
    }

    /// Pointer reading on the model's scale, in mm (the scale numbers rise upwards from its zero mark).
    public float Reading() => zero.parent.InverseTransformPoint(pointer.position).y - zero.localPosition.y;

    /// Reading the model shows with <paramref name="position"/> weights' worth of stretch (fractional while bouncing).
    public float ReadingFor(float position)
    {
        int k = Mathf.Clamp(Mathf.FloorToInt(position), 0, Mathf.Max(0, MaxWeights - 1));
        return Mathf.LerpUnclamped(weightReadings[k], weightReadings[Mathf.Min(k + 1, MaxWeights)], position - k);
    }

    /// Poses the model's clip at the stretch for <paramref name="position"/> and hangs exactly <paramref name="hung"/> weights.
    public void Apply(float position, int hung)
    {
        clip.SampleAnimation(model.gameObject, HookePractice.TimeAt(times, readings, ReadingFor(position)));
        for (int i = 0; i < weights.Length; i++)
            weights[i].localScale = i < hung ? loadedScale[i] : loadedScale[i] * .001f;
    }
}
