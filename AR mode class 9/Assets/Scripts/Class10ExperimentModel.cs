using System;
using System.Collections.Generic;
using UnityEngine;

// Apparatus dimensions use millimetres; the scene scales them to metres.
public sealed partial class Class10ExperimentModel
{
    public static readonly Color32 Steel = new Color32(177, 193, 210, 255);
    public static readonly Color32 Dark = new Color32(34, 48, 56, 255);
    public static readonly Color32 Wood = new Color32(137, 90, 53, 255); // mid-dark oak (ApparatusMaterials.Woods)
    public static readonly Color32 Brass = new Color32(228, 174, 73, 255);
    static readonly Color32 Blue = new Color32(42, 127, 205, 255);
    static readonly Color32 Glass = new Color32(130, 217, 237, 110);
    static readonly Color32 GlassEdge = new Color32(106, 185, 179, 190);
    public static readonly Color32 Enamel = new Color32(224, 229, 218, 255);
    static readonly Color32 Red = new Color32(226, 67, 57, 255);
    public static readonly Color32 White = new Color32(235, 241, 245, 255);
    static readonly Color32 Green = new Color32(53, 157, 121, 255);
    static readonly Color32 Yellow = new Color32(246, 180, 39, 255);
    static readonly Color32 Wire = new Color32(39, 48, 61, 255);
    static readonly Color32 Water = new Color32(64, 160, 222, 96);
    static readonly Color32 Rubber = new Color32(30, 31, 34, 255);

    readonly Transform root;
    readonly Func<Color32, Material> material;
    public readonly List<Transform> LabelledParts = new List<Transform>();
    public readonly List<string> PartLabels = new List<string>();

    public Class10ExperimentModel(Transform root, Func<Color32, Material> material)
    {
        this.root = root;
        this.material = material;
    }

    public Action<float> Build(int number)
    {
        switch (number)
        {
            case 1: return GlassSlab();
            case 2: return WaterIndex();
            case 3: return CriticalAngle();
            case 4: return PrismDeviation();
            case 5: return ConvexLens();
            case 6: return Telescope();
            case 7: return Microscope();
            case 8: return OhmsLaw();
            case 9: return SeriesCircuit();
            case 10: return ParallelCircuit();
            case 11: return Galvanometer();
            case 12: return MagneticField();
            default: throw new ArgumentOutOfRangeException(nameof(number));
        }
    }

    Transform Mark(Transform part, string label)
    {
        LabelledParts.Add(part);
        PartLabels.Add(label);
        return part;
    }

    static Transform Group(Transform parent, string name, Vector3 position)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    Transform Shape(Transform parent, string name, PrimitiveType primitive, Vector3 position, Vector3 size, Color32 color)
    {
        var shape = GameObject.CreatePrimitive(primitive);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = size;
        shape.GetComponent<Renderer>().sharedMaterial = material(color);
        UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape.transform;
    }

    // Parts at least this thick get softened edges; finer details (ticks, slots) stay crisp and cheap.
    const float RoundedMinimum = 1.5f;

    Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Color32 color, float radius = -1)
    {
        float smallest = Mathf.Min(size.x, size.y, size.z);
        if (smallest < RoundedMinimum && radius < 0) return Shape(parent, name, PrimitiveType.Cube, position, size, color);
        return Part(parent, name, position, ApparatusMeshes.RoundedBox(size, radius >= 0 ? radius : Mathf.Min(smallest * .16f, 2.4f)), color);
    }

    /// Solid cylinder with rounded rims. Pass unit = true for parts whose scale is animated.
    Transform Cylinder(Transform parent, string name, Vector3 position, float diameter, float height, Color32 color, bool unit = false)
    {
        if (unit || Mathf.Min(diameter, height) < .3f)
            return Shape(parent, name, PrimitiveType.Cylinder, position, new Vector3(diameter, height / 2, diameter), color);
        return Part(parent, name, position, ApparatusMeshes.Cylinder(diameter, height), color);
    }

    Transform Part(Transform parent, string name, Vector3 position, Mesh mesh, Color32 color)
    {
        var part = new GameObject(name).transform;
        part.SetParent(parent, false);
        part.localPosition = position;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material(color);
        return part;
    }

    Transform Lathe(Transform parent, string name, Vector3 position, Vector2[] profile, Color32 color, int sides = 48) =>
        Part(parent, name, position, ApparatusMeshes.Lathe(name, profile, sides), color);

    Transform Sphere(Transform parent, string name, Vector3 position, Vector3 size, Color32 color) =>
        Shape(parent, name, PrimitiveType.Sphere, position, size, color);

    void Screw(Transform parent, Vector3 position, float diameter = 2.5f, bool front = false)
    {
        var screw = Group(parent, "Slotted screw", position);
        if (front) screw.localRotation = Quaternion.Euler(-90, 0, 0);
        Cylinder(screw, "Steel head", Vector3.zero, diameter, .65f, Steel);
        Box(screw, "Driver slot", Vector3.up * .34f, new Vector3(diameter * .73f, .14f, .38f), Dark);
    }

    void Feet(Transform parent, float halfWidth, float halfDepth, float y = .8f)
    {
        foreach (int x in new[] { -1, 1 })
        foreach (int z in new[] { -1, 1 })
            Cylinder(parent, "Rubber foot", new Vector3(x * halfWidth, y, z * halfDepth), 6, 1.6f, Rubber);
    }

    /// A real millimetre rule: a tick every millimetre, longer ticks at 5 mm and 10 mm, and a number every centimetre
    /// (larger at each <paramref name="majorStep"/>). Pass body = true when nothing underneath carries it.
    void MillimetreScale(Transform parent, Vector3 zero, int length, int majorStep, bool body = false)
    {
        var scale = Group(parent, "Measurement Scale", zero);
        if (body)
        {
            Box(scale, "Ruler body", new Vector3(length * .5f, -.31f, .5f), new Vector3(length + 18, .5f, 10.5f), White);
            Box(scale, "Ruler bevelled edge", new Vector3(length * .5f, -.2f, -.35f), new Vector3(length + 18, .3f, .7f), Enamel);
        }
        Box(scale, "Ruler datum", new Vector3(length * .5f, 0, 0), new Vector3(length, .12f, .2f), Dark);
        Part(scale, "Ruler graduations", Vector3.zero,
            ApparatusMeshes.Graduations(length, 1, new Vector3(1.5f, 2.3f, 3.2f), .13f, .13f), Dark);
        for (int mm = 0; mm <= length; mm += 10)
            PlateText(scale, mm.ToString(), new Vector3(mm, .13f, -2), mm % majorStep == 0 ? 13 : 10);
        PlateText(scale, "mm", new Vector3(length + 7, .13f, -2), 13);
    }

    void PlateText(Transform plate, string value, Vector3 position, float size)
    {
        EText(plate, value, position, size).localRotation = Quaternion.Euler(90, 0, 0);
    }

    Transform Rod(Transform parent, string name, Vector3 start, Vector3 end, float diameter, Color32 color)
    {
        var rod = Cylinder(parent, name, Vector3.zero, diameter, 1, color, true);
        Stretch(rod, start, end);
        return rod;
    }

    static void Stretch(Transform rod, Vector3 start, Vector3 end)
    {
        var axis = end - start;
        rod.localPosition = (start + end) * .5f;
        rod.localRotation = Quaternion.FromToRotation(Vector3.up, axis.normalized);
        var scale = rod.localScale;
        scale.y = Mathf.Max(.001f, axis.magnitude * .5f);
        rod.localScale = scale;
    }
}
