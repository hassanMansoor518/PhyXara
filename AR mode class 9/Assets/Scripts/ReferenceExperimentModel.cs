using System;
using UnityEngine;

// Model dimensions are in millimetres. Y rises from the target surface.
public sealed class ReferenceExperimentModel
{
    static readonly Color32 Steel = new Color32(177, 193, 210, 255);
    static readonly Color32 Dark = new Color32(45, 59, 77, 255);
    static readonly Color32 Wood = new Color32(172, 104, 62, 255);
    static readonly Color32 DarkOak = new Color32(137, 90, 53, 255);
    static readonly Color32 Brass = new Color32(238, 176, 69, 255);
    static readonly Color32 Blue = new Color32(42, 149, 205, 255);
    static readonly Color32 Glass = new Color32(141, 217, 230, 90);
    static readonly Color32 Water = new Color32(42, 149, 205, 80);
    static readonly Color32 ClearWater = new Color32(120, 190, 222, 120); // lightly tinted, glassy: the solid and bulb show through
    static readonly Color32 Ripple = new Color32(228, 242, 250, 110);
    static readonly Color32 Rubber = new Color32(33, 35, 39, 255);
    static readonly Color32 FlameOuter = new Color32(255, 150, 60, 120);
    static readonly Color32 FlameCore = new Color32(255, 225, 140, 170);
    static readonly Color32 Iron = new Color32(112, 119, 113, 255);
    static readonly Color32 Ice = new Color32(222, 238, 248, 170);
    static readonly Color32 Vapour = new Color32(240, 245, 250, 90);
    static readonly Color32 Red = new Color32(238, 76, 54, 255);
    static readonly Color32 White = new Color32(235, 243, 246, 255);
    static readonly Color32 TablePaint = new Color32(236, 226, 220, 255);
    static readonly Color32 Copper = new Color32(184, 115, 76, 255);
    static readonly Color32 Cork = new Color32(190, 140, 96, 255);
    static readonly Color32 Aluminium = new Color32(150, 156, 160, 255);

    readonly Transform root;
    readonly Func<Color32, Material> material;

    public ReferenceExperimentModel(Transform root, Func<Color32, Material> material)
    {
        this.root = root;
        this.material = material;
    }

    public Action<float> Build(int image)
    {
        Action<float> pose;
        switch (image)
        {
            case 4: return PulleyBoard();
            case 5: pose = PulleyTable(false); break;
            case 6: pose = PulleyTable(true); break;
            case 8: return Pendulum();
            case 9: pose = Spring(); break;
            case 10: pose = Buoyancy(); break;
            case 11: pose = Syringe(); break;
            case 12: return Calorimeter();
            case 13: return Heating();
            default: throw new ArgumentOutOfRangeException(nameof(image));
        }
        if (image == 9)
            return t => pose(2 * Mathf.SmoothStep(0, 1, t <= 6 ? Mathf.InverseLerp(3, 6, t) : 1 - Mathf.InverseLerp(6, 9, t)));
        // One procedure: prepare, move once, then hold the final reading.
        return t => pose(2 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3, 9, t)));
    }

    public static float Duration(int image) => image == 8 ? 20 : 12;

    Action<float> PulleyBoard()
    {
        var cord = new Color32(32, 28, 23, 255);
        var pulleyColor = new Color32(219, 158, 120, 255);
        Box(root, "Foot", new Vector3(-23, 5, 14), new Vector3(76, 6, 33), DarkOak);
        foreach (float x in new[] { -47f, 1f })
            Cylinder(root, "Rubber foot", new Vector3(x, 1, 6), 8, 2, cord);
        Box(root, "Vertical board", new Vector3(-23, 65, 14), new Vector3(52, 115, 7), DarkOak);
        Box(root, "Pulley support", new Vector3(21, 92, 14), new Vector3(40, 9, 7), DarkOak);
        Box(root, "Lower support", new Vector3(10, 70, 14), new Vector3(14, 8, 7), DarkOak);
        for (int dash = 0; dash < 12; dash++)
            foreach (float x in new[] { -36.5f, -23.5f })
                Box(root, "Bar rest position", new Vector3(x, 16 + dash * 7, 10.3f), new Vector3(.5f, 3.5f, .3f), White);
        var hinge = Group(root, "Pivoted bar", new Vector3(-30, 98, 4));
        Box(hinge, "Bar edge", new Vector3(0, -42, 0), new Vector3(13, 84, 6), cord);
        Box(hinge, "Bar", new Vector3(.7f, -42, -3.2f), new Vector3(11.6f, 84, 1), DarkOak);
        var end = Shape(hinge, "Bar end B", PrimitiveType.Cylinder, new Vector3(0, -80, -4), new Vector3(3, .5f, 3), cord);
        end.localRotation = Quaternion.Euler(90, 0, 0);
        var first = Wheel(root, "Pulley P1", new Vector3(-39, 112, -4), 7.5f, pulleyColor);
        var second = Wheel(root, "Pulley P2", new Vector3(35, 92, -4), 7.5f, pulleyColor);
        var bob = Shape(root, "Falling bob", PrimitiveType.Sphere, new Vector3(-42.75f, 84, -4), Vector3.one * 10, Iron);
        var suspension = Rod(root, "Bob thread", .45f, cord);
        var thread = Rod(root, "Thread", .45f, cord);
        var tension = Rod(root, "Tension thread", .45f, cord);
        var cutEnd = Rod(root, "Cut thread", .45f, cord);
        var firstRim = new Transform[8];
        var secondRim = new Transform[8];
        for (int i = 0; i < firstRim.Length; i++)
        {
            firstRim[i] = Rod(root, "P1 groove thread", .45f, cord);
            secondRim[i] = Rod(root, "P2 groove thread", .45f, cord);
        }
        Stretch(Rod(root, "Fall height", .35f, cord), new Vector3(-53, 84, -4), new Vector3(-53, 23, -4));
        foreach (float y in new[] { 84f, 23f })
            Stretch(Rod(root, "Height mark", .35f, cord), new Vector3(-55, y, -4), new Vector3(-48, y, -4));
        var hang = RimPoint(first, Mathf.PI);
        var top1 = RimPoint(first, 75 * Mathf.Deg2Rad);
        var top2 = RimPoint(second, 75 * Mathf.Deg2Rad);
        // Book: the thread is burnt at P, about two thirds of the way from P1 to P2. Each cut piece keeps its length
        // from the moment of release: the bob drags its piece back over P1, the swinging bar drags the other over P2.
        var cutPoint = Vector3.Lerp(top1, top2, .64f);
        float bobPiece = 0, barPiece = 0;
        Pose(6, out var tip6, out float tangent6);
        bobPiece += Vector3.Distance(hang, new Vector3(-42.75f, 89, -4)) + Vector3.Distance(top1, cutPoint);
        barPiece += Vector3.Distance(RimPoint(second, tangent6), tip6) + Vector3.Distance(top2, cutPoint);
        for (int i = 0; i < 8; i++)
        {
            bobPiece += Vector3.Distance(FirstGroove(i), FirstGroove(i + 1));
            barPiece += Vector3.Distance(SecondGroove(tangent6, i), SecondGroove(tangent6, i + 1));
        }
        return t =>
        {
            float fall = Mathf.Clamp01((t - 6) / 1.5f);
            Pose(t, out var tip, out float tangent);
            bob.localPosition = new Vector3(-42.75f, 84 - 61 * fall * fall, -4);
            var bobTop = bob.localPosition + Vector3.up * 5;
            Stretch(tension, RimPoint(second, tangent), tip);
            if (t <= 6)
            {
                Lay(suspension, hang, bobTop);
                Lay(thread, top1, top2);
                Lay(cutEnd, cutPoint, cutPoint, false);
                for (int i = 0; i < 8; i++)
                {
                    Lay(firstRim[i], FirstGroove(i), FirstGroove(i + 1));
                    Lay(secondRim[i], SecondGroove(tangent, i), SecondGroove(tangent, i + 1));
                }
                return;
            }
            float left = bobPiece;
            Follow(suspension, bobTop, hang, ref left);
            for (int i = 0; i < 8; i++) Follow(firstRim[i], FirstGroove(i), FirstGroove(i + 1), ref left);
            Follow(thread, top1, top2, ref left);
            left = barPiece - Vector3.Distance(RimPoint(second, tangent), tip); // the bar's piece always reaches P2
            for (int i = 7; i >= 0; i--) Follow(secondRim[i], SecondGroove(tangent, i + 1), SecondGroove(tangent, i), ref left);
            Follow(cutEnd, top2, top1, ref left);
        };

        void Pose(float t, out Vector3 tip, out float tangent)
        {
            float fall = Mathf.Clamp01((t - 6) / 1.5f);
            float swing = t >= 3 && t < 6 ? 3 * Mathf.Sin((t - 3) * 2 * Mathf.PI / 1.5f) : 0;
            hinge.localRotation = Quaternion.Euler(0, 0, 31 * (1 - Mathf.SmoothStep(0, 1, fall)) + swing);
            tip = hinge.localPosition + hinge.localRotation * end.localPosition;
            var axis = tip - second.localPosition;
            axis.z = 0;
            tangent = Mathf.Atan2(axis.y, axis.x) + Mathf.Acos(3.75f / axis.magnitude);
        }
        Vector3 FirstGroove(int i) => RimPoint(first, Mathf.Lerp(180, 75, i / 8f) * Mathf.Deg2Rad);
        Vector3 SecondGroove(float tangent, int i) => RimPoint(second, Mathf.Lerp(75 * Mathf.Deg2Rad, tangent, i / 8f));
        // Draws `rod` from `from` toward `to`, using up to `left` units of thread; a rod with no thread left is hidden.
        void Follow(Transform rod, Vector3 from, Vector3 to, ref float left)
        {
            float length = Vector3.Distance(from, to), used = Mathf.Clamp(left, 0, length);
            left -= length;
            Lay(rod, from, length > 0 ? Vector3.Lerp(from, to, used / length) : to, used > .01f);
        }
        static void Lay(Transform rod, Vector3 from, Vector3 to, bool shown = true)
        {
            if (!shown) to = from + Vector3.up * .01f; // keeps a positive scale for the validator and the bake
            Stretch(rod, from, to);
            rod.localScale = new Vector3(shown ? .45f : .001f, rod.localScale.y, shown ? .45f : .001f);
        }

        Vector3 RimPoint(Transform wheel, float angle) => wheel.localPosition + new Vector3(3.75f * Mathf.Cos(angle), 3.75f * Mathf.Sin(angle), -2.5f);
    }

    Action<float> PulleyTable(bool roller)
    {
        var cord = new Color32(236, 232, 222, 255);
        // Book: a plain wooden lab table for sliding friction, a long pale painted table for rolling friction.
        var top = roller ? TablePaint : Wood;
        Box(root, "Tabletop", new Vector3(-10, 58, 0), new Vector3(127, 4, 55), top);
        Box(root, "Table apron", new Vector3(-10, 53.5f, 0), new Vector3(113, 5, 45), top);
        foreach (int x in new[] { -65, 45 })
            foreach (int z in new[] { -21, 21 })
                Box(root, "Leg", new Vector3(x, 27, z), new Vector3(6, 54, 6), top);

        var load = Group(root, roller ? "Roller" : "Friction block", new Vector3(-45, 68, 0));
        Transform wheel = null;
        float hookX;
        if (roller)
        {
            // Steel roller turning inside a dark yoke whose hook takes the string.
            wheel = Group(load, "Roller drum", Vector3.zero);
            Cylinder(wheel, "Roller body", Vector3.zero, 16, 29, Steel).localRotation = Quaternion.Euler(90, 0, 0);
            Box(wheel, "Rotation marker", new Vector3(0, 7.9f, 0), new Vector3(2.4f, .6f, 26), Dark, true);
            foreach (int side in new[] { -1, 1 })
            {
                Box(load, "Roller yoke side", new Vector3(2, 2, side * 16), new Vector3(14, 9, 1.6f), Dark);
                Cylinder(load, "Roller axle cap", new Vector3(0, 0, side * 17.2f), 4, 1.2f, Steel).localRotation = Quaternion.Euler(90, 0, 0);
            }
            Box(load, "Roller yoke bar", new Vector3(10, 5, 0), new Vector3(3, 2.4f, 33.6f), Dark);
            hookX = 13.5f;
        }
        else
        {
            // Polished steel block with an eye for the string and two hooked 50 g weights on top.
            Box(load, "Block", Vector3.down * 3, new Vector3(30, 10, 22), Steel);
            HookedWeight(load, "Added mass", new Vector3(-7, 2, 0), 9, 8, Iron);
            HookedWeight(load, "Second added mass", new Vector3(7, 2, 0), 9, 8, Iron);
            hookX = 17.4f;
        }
        Part(load, "String eye", new Vector3(hookX - 1.4f, -3, 0), ApparatusMeshes.Torus(1.6f, .45f), Steel).localRotation = Quaternion.Euler(90, 0, 0);

        // Pulley clamped to the table edge on a short bracket.
        Box(root, "Pulley clamp", new Vector3(50.5f, 55, -6), new Vector3(7, 14, 9), Dark);
        Cylinder(root, "Clamp screw", new Vector3(50.5f, 45.5f, -6), 2, 8, Steel);
        Cylinder(root, "Clamp screw pad", new Vector3(50.5f, 49.8f, -6), 5, 1, Steel);
        Cylinder(root, "Clamp thumb screw", new Vector3(50.5f, 41.2f, -6), 7, 1.6f, Dark);
        Stretch(Rod(root, "Pulley arm", 3, Dark), new Vector3(52, 61, -6), new Vector3(60, 61, -6));
        var pulley = Wheel(root, "Pulley", new Vector3(60, 61, 0), 15, Steel);

        var pan = HangingPan(root, "Hanging pan", new Vector3(67, 39, 0), 12, 12, cord);
        if (roller)
            for (int i = 0; i < 3; i++)
                SlottedMass(pan, i == 0 ? "Slotted mass" : "Slotted mass " + (i + 1), Vector3.up * (1.2f + i * 2.6f), 11, 2.4f);
        else HookedWeight(pan, "Slotted mass", Vector3.up * 1.2f, 8, 7, Iron);
        var line = Rod(root, "Table cord", .8f, cord);
        var drop = Rod(root, "Hanging cord", .8f, cord);

        return t =>
        {
            float travel = 22 * Cycle(t);
            load.localPosition = new Vector3(-45 + travel, 68, 0);
            if (roller)
                wheel.localRotation = Quaternion.Euler(0, 0, -travel / 8 * Mathf.Rad2Deg);
            pan.localPosition = new Vector3(67, 39 - travel, 0);
            pulley.localRotation = Quaternion.Euler(0, 0, -travel / 7.5f * Mathf.Rad2Deg);
            Stretch(line, load.localPosition + new Vector3(hookX + .3f, -3, 0), new Vector3(60, 68.5f, 0));
            Stretch(drop, new Vector3(67.5f, 61, 0), pan.localPosition + Vector3.up * 12);
        };
    }

    /// Book-style laboratory weight: a turned iron body with a neck and a hook ring on top. Position is the base.
    Transform HookedWeight(Transform parent, string name, Vector3 position, float diameter, float height, Color32 color)
    {
        var weight = Group(parent, name, position);
        float r = diameter / 2, neck = diameter * .17f, neckTop = height + height * .22f;
        Lathe(weight, name + " body", Vector3.zero, new[]
        {
            new Vector2(0, 0), new Vector2(r - .5f, 0), new Vector2(r, .5f), new Vector2(r, height - .9f), new Vector2(r - .9f, height),
            new Vector2(neck, height), new Vector2(neck, neckTop), new Vector2(0, neckTop)
        }, color, 40);
        float ring = diameter * .22f;
        Part(weight, name + " hook", Vector3.up * (neckTop + ring), ApparatusMeshes.Torus(ring, diameter * .06f), color)
            .localRotation = Quaternion.Euler(90, 0, 0);
        return weight;
    }

    /// Slotted iron disc, as stacked on a weight hanger. Position is the base.
    Transform SlottedMass(Transform parent, string name, Vector3 position, float diameter, float height)
    {
        var disc = Group(parent, name, position);
        Cylinder(disc, name + " disc", Vector3.up * height / 2, diameter, height, Iron);
        Box(disc, name + " slot", new Vector3(diameter * .3f, height / 2, 0), new Vector3(diameter * .45f, height + .05f, 1.4f), Dark, true);
        return disc;
    }

    /// Shallow metal pan hung on three strings meeting at a ring. Position is the pan base; the ring sits at stringHeight.
    Transform HangingPan(Transform parent, string name, Vector3 position, float radius, float stringHeight, Color32 cord)
    {
        var pan = Group(parent, name, position);
        Lathe(pan, "Pan", Vector3.zero, new[]
        {
            new Vector2(0, 0), new Vector2(radius - 1.5f, 0), new Vector2(radius, 1.6f), new Vector2(radius + .2f, 1.9f),
            new Vector2(radius - .4f, 1.9f), new Vector2(radius - 1.9f, .5f), new Vector2(0, .5f)
        }, Steel, 48);
        var top = Vector3.up * stringHeight;
        Part(pan, "Pan ring", top + Vector3.up * 1.2f, ApparatusMeshes.Torus(1.2f, .35f), Steel).localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 3; i++)
        {
            float a = (90 + 120 * i) * Mathf.Deg2Rad;
            Stretch(Rod(pan, "Pan string", .5f, cord), new Vector3(Mathf.Cos(a) * (radius - .3f), 1.9f, Mathf.Sin(a) * (radius - .3f)), top);
        }
        return pan;
    }

    Action<float> Pendulum()
    {
        Stand(-45, 124, 118);
        Box(root, "Support arm", new Vector3(-22, 118, 0), new Vector3(54, 5, 6), Steel);
        var pivot = Group(root, "Pendulum pivot", new Vector3(2, 115, 0));
        Stretch(Rod(pivot, "Pendulum thread", 1.4f, White), Vector3.zero, Vector3.down * 85);
        Shape(pivot, "Bob", PrimitiveType.Sphere, Vector3.down * 85, Vector3.one * 17, Brass);
        Part(pivot, "Bob hook", Vector3.down * 76.2f, ApparatusMeshes.Torus(1.3f, .45f), Steel).localRotation = Quaternion.Euler(90, 0, 0);
        Cylinder(pivot, "Thread clamp", Vector3.zero, 4, 3, Brass).localRotation = Quaternion.Euler(90, 0, 0);
        return t =>
        {
            // Ten small oscillations after the initial displacement; duration is illustrative.
            float angle = t < 3 ? 10 * Mathf.SmoothStep(0, 1, t / 3) : 10 * Mathf.Cos(2 * Mathf.PI * 10 * Mathf.Clamp01((t - 3) / 15));
            pivot.localRotation = Quaternion.Euler(0, 0, angle);
        };
    }

    Action<float> Spring()
    {
        // Book: a flat metal base plate, a stand rod with a clamp arm, a close-coiled spring, dark slotted weights
        // with a pointer, and a tall vertical scale standing on the base beside the spring.
        Box(root, "Stand base", new Vector3(-8, 2, 4), new Vector3(118, 4, 64), Iron);
        foreach (int fx in new[] { -1, 1 })
            foreach (int fz in new[] { -1, 1 })
                Cylinder(root, "Stand foot", new Vector3(-8 + fx * 52, -.3f, 4 + fz * 26), 7, 1.2f, Rubber);
        Cylinder(root, "Rod socket", new Vector3(-45, 5.5f, 0), 9, 3, Steel);
        Cylinder(root, "Stand rod", new Vector3(-45, 66, 0), 4, 124, Steel);
        Sphere(root, "Rod end cap", new Vector3(-45, 128, 0), 4.4f, Steel);
        Box(root, "Boss head", new Vector3(-45, 120, 0), new Vector3(9, 10, 9), Dark);
        Cylinder(root, "Boss screw", new Vector3(-45, 120, -6.5f), 2, 5, Steel).localRotation = Quaternion.Euler(90, 0, 0);
        Cylinder(root, "Boss screw knob", new Vector3(-45, 120, -9.5f), 6, 2, Dark).localRotation = Quaternion.Euler(90, 0, 0);
        Box(root, "Clamp", new Vector3(-20, 120, 0), new Vector3(50, 4, 6), Steel);
        Part(root, "Spring hook", new Vector3(0, 116.6f, 0), ApparatusMeshes.Torus(1.6f, .45f), Steel).localRotation = Quaternion.Euler(90, 0, 0);

        // Vertical metre scale on its own foot, reading against the pointer.
        Box(root, "Scale foot", new Vector3(26, 7, 7), new Vector3(16, 6, 12), Dark);
        Box(root, "Ruler", new Vector3(26, 66, 7), new Vector3(10, 116, 3), White);
        // Metre-rule face: a tick every millimetre (longer at 5 mm and 1 cm) and each centimetre numbered.
        Part(root, "Ruler graduations", new Vector3(21.4f, 18, 5.45f),
                ApparatusMeshes.Graduations(100, 1, new Vector3(1.6f, 2.6f, 3.9f), .18f, .2f), Dark)
            .localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
        Box(root, "Ruler datum line", new Vector3(21.4f, 68, 5.45f), new Vector3(.22f, 100, .2f), Dark);
        for (int cm = 0; cm <= 10; cm++)
            Caption(root, cm.ToString(), new Vector3(28, 18 + 10 * cm, 5.3f), 2.6f);
        Caption(root, "cm", new Vector3(25.5f, 121, 5.3f), 1.8f);

        var coil = Group(root, "Spring coil", new Vector3(0, 115, 0));
        // A long close-coiled steel spring with hooked ends.
        Part(coil, "Spring wire", Vector3.zero, ApparatusMeshes.Helix("Spring", 4.6f, .65f, 40, 16, 28), Steel);

        var load = Group(root, "Hanging masses", Vector3.zero);
        Stretch(Rod(load, "Weight hanger", 1.6f, Steel), new Vector3(0, 6, 0), new Vector3(0, 30, 0));
        Part(load, "Hanger hook", new Vector3(0, 31.6f, 0), ApparatusMeshes.Torus(1.6f, .45f), Steel).localRotation = Quaternion.Euler(90, 0, 0);
        Cylinder(load, "Mass", Vector3.zero, 19, 6, Dark);
        SlottedMass(load, "Added mass", Vector3.up * 3, 18, 3.2f);
        var addedWeights = new Transform[5];
        for (int i = 0; i < addedWeights.Length; i++)
            addedWeights[i] = SlottedMass(load, "Additional weight", Vector3.up * (6.2f + 3.2f * i), 18, 3.2f);
        Box(load, "Pointer", new Vector3(12, 22, 0), new Vector3(21, 1.4f, 1.6f), Red);
        return t =>
        {
            float extension = 18 * Cycle(t);
            for (int i = 0; i < addedWeights.Length; i++)
                addedWeights[i].localScale = Vector3.one * (Cycle(t) >= (i + 1) / 6f ? 1 : .001f);
            coil.localScale = new Vector3(1, 1 + extension / 40, 1);
            // The hanger hook stays on the spring's lower hook as the coil stretches.
            load.localPosition = new Vector3(0, 37.9f - extension * 1.1f, 0);
        };
    }

    Action<float> Buoyancy()
    {
        var movingScale = new Transform[2];
        Transform needle = null;
        Transform collected = null;
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -47 : 43;
            Cup(root, x, 0, 24, 43, Glass);
            VesselWall(root, x, 17, 22, 29, Blue, "Beaker water");
            Stretch(Rod(root, "Overflow spout", 4, Glass), new Vector3(x + 23, 32, 0), new Vector3(x + 34, 29, 0));
            Cup(root, x + 37, 0, 11, 13, Glass);
            if (i == 1)
                collected = Cylinder(root, "Displaced water", new Vector3(x + 37, 4, 0), 19, 1, Water, true);
            var scale = Group(root, i == 0 ? "Weight in air" : "Apparent weight", new Vector3(x, 103, -4));
            movingScale[i] = scale;
            Cylinder(scale, "Dial rim", Vector3.zero, 31, 5, Steel).localRotation = Quaternion.Euler(90, 0, 0);
            Cylinder(scale, "Dial face", Vector3.back * 3, 27, 1, White).localRotation = Quaternion.Euler(90, 0, 0);
            for (int tick = 0; tick < 40; tick++)
            {
                float angle = tick * Mathf.PI / 20;
                var mark = Box(scale, "Dial tick", new Vector3(12 * Mathf.Sin(angle), 12 * Mathf.Cos(angle), -4), new Vector3(.55f, tick % 5 == 0 ? 2.4f : 1.2f, .5f), Dark);
                mark.localRotation = Quaternion.Euler(0, 0, -tick * 9);
            }
            for (int n = 0; n < 10; n++)
            {
                float angle = n * Mathf.PI / 5;
                Caption(scale, n.ToString(), new Vector3(9 * Mathf.Sin(angle), 9 * Mathf.Cos(angle), -4.5f), 2.7f);
            }
            var pointer = Group(scale, "Scale needle", Vector3.back * 5);
            Box(pointer, "Needle", Vector3.up * 4, new Vector3(.9f, 10, .6f), Red);
            Shape(pointer, "Needle hub", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.2f, Dark);
            Cylinder(scale, "Glass cover", Vector3.back * 5.6f, 28, .6f, Glass).localRotation = Quaternion.Euler(90, 0, 0);
            // Hanging ring on top, a short stem and hook below, as on a real dial spring balance.
            Part(scale, "Hanging ring", new Vector3(0, 19.5f, 0), ApparatusMeshes.Torus(3, .8f), Steel).localRotation = Quaternion.Euler(90, 0, 0);
            Cylinder(scale, "Balance stem", new Vector3(0, -18, 0), 3, 5, Steel);
            Part(scale, "Balance hook", new Vector3(0, -22, 0), ApparatusMeshes.Torus(1.8f, .5f), Steel).localRotation = Quaternion.Euler(90, 0, 0);
            Stretch(Rod(scale, "Suspension", 1.1f, Steel), new Vector3(0, -23.5f, 0), new Vector3(0, -38.5f, 0));
            // Book shows a tapered metal block ("5 kg") on the hook.
            Lathe(scale, "Suspended mass", new Vector3(0, -50, 0), new[]
            {
                new Vector2(0, 0), new Vector2(8, 0), new Vector2(8.3f, .5f), new Vector2(5, 11), new Vector2(4.4f, 11.6f),
                new Vector2(1.2f, 11.6f), new Vector2(1.2f, 12.5f), new Vector2(0, 12.5f)
            }, Iron, 40);
            if (i == 1) needle = pointer;
        }
        return t =>
        {
            float immersion = Cycle(t);
            movingScale[1].localPosition = new Vector3(43, 103 - 39 * immersion, -4);
            needle.localRotation = Quaternion.Euler(0, 0, -72 * immersion);
            collected.localScale = new Vector3(19, .5f + 4 * immersion, 19);
            collected.localPosition = new Vector3(80, 3.5f + 4 * immersion, 0);
        };
    }

    Action<float> Syringe()
    {
        var plastic = new Color32(244, 246, 242, 255);
        var rubber = new Color32(33, 35, 39, 255);
        var clear = new Color32(190, 220, 230, 55);
        // The AR scenes have no lights; keep the plastic shading visible when this target is tracked.
        var light = Group(root, "Syringe lighting", Vector3.zero).gameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.transform.localRotation = Quaternion.Euler(35, -35, 0);
        var body = Group(root, "Syringe", new Vector3(0, 65, 0));
        body.localRotation = Quaternion.Euler(0, 0, -135);
        Revolve(body, "Syringe barrel", new[] { new Vector2(8.2f, -37), new Vector2(9, -37), new Vector2(9, 33), new Vector2(8.2f, 33) }, clear);
        Revolve(body, "Syringe nozzle", new[] { new Vector2(.7f, -49), new Vector2(1.8f, -49), new Vector2(2.6f, -41), new Vector2(8.9f, -37), new Vector2(8.2f, -36), new Vector2(.7f, -40) }, plastic);
        Revolve(body, "Syringe barrel rim", new[] { new Vector2(8.2f, 31), new Vector2(9.6f, 31), new Vector2(9.6f, 34), new Vector2(8.2f, 34) }, clear);
        var flange = Cylinder(body, "Finger flange", new Vector3(0, 34, 0), 1, 3, plastic);
        flange.localScale = new Vector3(33, 1.5f, 17);
        var plunger = Group(body, "Plunger", Vector3.zero);
        Revolve(plunger, "Syringe rubber piston", new[] { new Vector2(.01f, -3), new Vector2(7.5f, -3), new Vector2(8.1f, -2), new Vector2(8.1f, -1), new Vector2(7.6f, 0), new Vector2(8.1f, 1), new Vector2(8.1f, 2), new Vector2(7.5f, 3), new Vector2(.01f, 3) }, rubber);
        Box(plunger, "Plunger rib", Vector3.up * 35, new Vector3(10, 65, 1.8f), plastic);
        Box(plunger, "Plunger cross rib", Vector3.up * 35, new Vector3(1.8f, 65, 10), plastic);
        var pad = Cylinder(plunger, "Thumb pad", Vector3.up * 69, 1, 3, plastic);
        pad.localScale = new Vector3(25, 1.5f, 18);
        for (int mark = 0; mark <= 25; mark++)
        {
            float y = -30 + mark * 2.16f;
            Box(body, "Graduation", new Vector3(-1.8f, y, -9.1f), new Vector3(mark % 5 == 0 ? 8 : 4, .35f, .2f), rubber);
            if (mark % 5 == 0 && mark > 0)
                Caption(body, (mark / 5).ToString(), new Vector3(4.5f, y, -9.5f), 3.6f);
        }
        Caption(body, "ml", new Vector3(4, 28, -9.5f), 3);
        var liquid = Cylinder(body, "Syringe water", new Vector3(0, -34, 0), 15.8f, .1f, new Color32(80, 170, 215, 100));
        return t =>
        {
            float length = 54 * Cycle(t);
            plunger.localPosition = Vector3.up * (-29 + length);
            liquid.localPosition = new Vector3(0, -33 + length / 2, 0);
            liquid.localScale = new Vector3(15.8f, Mathf.Max(.05f, length / 2), 15.8f);
        };
    }

    void Revolve(Transform parent, string name, Vector2[] profile, Color32 color)
    {
        const int sides = 72;
        var vertices = new Vector3[profile.Length * (sides + 1)];
        var triangles = new int[profile.Length * sides * 6];
        for (int ring = 0; ring < profile.Length; ring++)
        {
            for (int side = 0; side <= sides; side++)
            {
                float angle = 2 * Mathf.PI * side / sides;
                vertices[ring * (sides + 1) + side] = new Vector3(profile[ring].x * Mathf.Cos(angle), profile[ring].y, profile[ring].x * Mathf.Sin(angle));
                if (side == sides) continue;
                int a = ring * (sides + 1) + side;
                int b = ((ring + 1) % profile.Length) * (sides + 1) + side;
                int index = (ring * sides + side) * 6;
                triangles[index] = a;
                triangles[index + 1] = b;
                triangles[index + 2] = a + 1;
                triangles[index + 3] = a + 1;
                triangles[index + 4] = b;
                triangles[index + 5] = b + 1;
            }
        }
        var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var part = Group(parent, name, Vector3.zero).gameObject;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material(color);
    }

    /// Specific heat of a solid by the method of mixtures, after the book's sectioned diagram. The hypsometer, boiler,
    /// copper tube and calorimeter are cut away at the front, like a teaching model, so the solid, steam and water show.
    Action<float> Calorimeter()
    {
        // ---- Heating side: Bunsen burner, tripod and gauze, boiler, hypsometer with its inner copper tube ----
        const float hx = -50;
        var burner = Group(root, "Burner", new Vector3(hx, 0, 0));
        Lathe(burner, "Burner base", Vector3.zero, new[] { new Vector2(0, 0), new Vector2(12, 0), new Vector2(12, 1.2f), new Vector2(9, 3.2f),
            new Vector2(4.2f, 4.4f), new Vector2(0, 4.4f) }, Dark);
        Cylinder(burner, "Burner tube", new Vector3(0, 14.2f, 0), 6.4f, 20, Brass);
        Cylinder(burner, "Air regulator", new Vector3(0, 9.5f, 0), 8.2f, 4, Steel);
        var inlet = new Vector3(.5f, 0, -.866f);
        var gas = new Vector3(0, 6.5f, 0);
        Stretch(Rod(burner, "Gas inlet", 3, Brass), gas + inlet * 3, gas + inlet * 17);
        Cylinder(burner, "Hose barb", gas + inlet * 18.4f, 3.6f, 3, Brass).localRotation = Quaternion.FromToRotation(Vector3.up, inlet);
        Cylinder(burner, "Gas tap", gas + inlet * 11, 5, 5, Brass);
        Box(burner, "Gas tap lever", gas + inlet * 11 + Vector3.up * 3.1f, new Vector3(1.6f, 1.2f, 7), Dark).localRotation = Quaternion.LookRotation(inlet);
        var burnerFlame = Flame(root, "Burner flame", new Vector3(hx, 24.2f, 0), 3.4f, 12);
        Tripod(hx, 37, 20);

        const float b0 = 38.6f, b1 = 54.6f, h1 = 112;
        Sectioned(root, "Boiler", new Vector3(hx, 0, 0), new[] { new Vector2(0, b0), new Vector2(19, b0), new Vector2(19, b1), new Vector2(11.7f, b1),
            new Vector2(11.7f, b1 - .9f), new Vector2(18.2f, b1 - .9f), new Vector2(18.2f, b0 + .9f), new Vector2(0, b0 + .9f) }, Copper);
        Lathe(root, "Boiler water", new Vector3(hx, b0 + .9f, 0), new[] { new Vector2(0, 0), new Vector2(18.1f, 0), new Vector2(18.1f, 8.6f), new Vector2(0, 8.6f) }, Water);
        // Steam jacket: steam from the boiler rises round the inner tube and leaves by the side outlet.
        Sectioned(root, "Hypsometer", new Vector3(hx, 0, 0), new[] { new Vector2(12.5f, b1), new Vector2(12.5f, h1), new Vector2(8.2f, h1 + 4.5f),
            new Vector2(8.2f, h1 + 7), new Vector2(7.4f, h1 + 7), new Vector2(7.4f, h1 + 4.2f), new Vector2(11.7f, h1), new Vector2(11.7f, b1) }, Copper);
        Sectioned(root, "Hypsometer stopper", new Vector3(hx, 0, 0), new[] { new Vector2(5.7f, h1 + 7), new Vector2(9.2f, h1 + 7),
            new Vector2(9.2f, h1 + 12), new Vector2(5.7f, h1 + 12) }, Dark);
        Stretch(Rod(root, "Steam outlet", 4.4f, Copper), new Vector3(hx - 11, 66, 0), new Vector3(hx - 31, 53, 0));
        var escaping = Group(root, "Escaping steam", new Vector3(hx - 35, 51, 0));
        for (int i = 0; i < 3; i++)
            Shape(escaping, "Vapour", PrimitiveType.Sphere, new Vector3(-i * 3.4f, i * 1.8f - 1, (i % 2) * 1.5f), Vector3.one * (4 + i * 1.6f), Vapour);

        // Inner copper tube holding the solid pieces round thermometer B's bulb; it is carried to the calorimeter.
        var home = new Vector3(hx, 78, 0);
        var tube = Group(root, "Copper tube", home);
        Sectioned(tube, "Inner tube", Vector3.zero, new[] { new Vector2(5.5f, 0), new Vector2(5.5f, 48.5f), new Vector2(4.9f, 48.5f), new Vector2(4.9f, 0) }, Copper, 40);
        Sectioned(tube, "Tube collar", Vector3.zero, new[] { new Vector2(5.5f, 46), new Vector2(7.6f, 46), new Vector2(7.6f, 48.5f), new Vector2(5.5f, 48.5f) }, Copper, 40);
        Cylinder(tube, "Tube cork", new Vector3(0, 48.6f, 0), 9.6f, 4.2f, Cork);
        Cylinder(tube, "Hinge pin", new Vector3(5.2f, -.35f, 0), 1, 3, Steel).localRotation = Quaternion.Euler(90, 0, 0);
        var hinge = Group(tube, "Trap door hinge", new Vector3(5.2f, 0, 0));
        Cylinder(hinge, "Trap door", new Vector3(-5.2f, -.35f, 0), 11, .7f, Copper);
        var thermometerB = Thermometer(tube, "Thermometer B", 0, 7, 0, 70);

        var drop = new Vector3(31, 50, -10);
        var solid = Group(root, "Heated solid", home);
        const int pieces = 35;
        var inTube = new Vector3[pieces];
        var landed = new Vector3[pieces];
        var bits = new Transform[pieces];
        for (int i = 0; i < pieces; i++)
        {
            int layer = i / 7;
            float a = (i % 7 + layer * .5f) * Mathf.PI * 2 / 7;
            inTube[i] = new Vector3(3.75f * Mathf.Cos(a), 1.1f + layer * 1.85f, 3.75f * Mathf.Sin(a));
            // Settled mound on the calorimeter floor, in the solid group's frame at the drop point.
            int ring = i < 16 ? 0 : i < 28 ? 1 : 2, j = ring == 0 ? i : ring == 1 ? i - 16 : i - 28, n = ring == 0 ? 16 : ring == 1 ? 12 : 7;
            float r = (ring == 0 ? 5 : ring == 1 ? 3.6f : 2) * Mathf.Sqrt((j + .5f) / n), g = j * 2.4f + ring;
            landed[i] = new Vector3(30.5f + r * Mathf.Cos(g), 7.4f + ring * 1.5f, -7 + r * Mathf.Sin(g)) - drop;
            bits[i] = Box(solid, "Solid piece", inTube[i], new Vector3(1.8f, 1.5f, 1.7f) * (.92f + .08f * (i % 3)), Iron);
            bits[i].localRotation = Quaternion.Euler(i * 47 % 360, i * 83 % 360, i * 29 % 360);
        }

        // ---- Wooden screen shields the calorimeter from the burner ----
        Box(root, "Wooden screen", new Vector3(-12, 58, 0), new Vector3(3, 108, 56), Wood);
        Box(root, "Screen foot", new Vector3(-12, 2, 0), new Vector3(18, 4, 56), Wood);

        // ---- Calorimeter in its outer jacket on cork supports, with lid, ring stirrer and thermometer A ----
        const float cx = 30, c0 = 5.5f, c1 = 37.5f;
        Sectioned(root, "Outer jacket", new Vector3(cx, 0, 0), new[] { new Vector2(0, 0), new Vector2(24, 0), new Vector2(24, 46), new Vector2(23.2f, 46),
            new Vector2(23.2f, 1.5f), new Vector2(0, 1.5f) }, Aluminium);
        var supports = Group(root, "Insulating supports", new Vector3(cx, 0, 0));
        var cone = new[] { new Vector2(0, 0), new Vector2(3.4f, 0), new Vector2(0, 4) };
        foreach (float deg in new[] { 90f, 210f, 330f })
            Lathe(supports, "Cork cone", new Vector3(9 * Mathf.Cos(deg * Mathf.Deg2Rad), 1.5f, 9 * Mathf.Sin(deg * Mathf.Deg2Rad)), cone, Cork, 20);
        var wedge = new[] { new Vector2(0, 0), new Vector2(3, 0), new Vector2(0, 8.2f) };
        foreach (float y in new[] { 14f, 30f })
            foreach (float deg in new[] { 45f, 135f, 205f, 335f })
            {
                var d = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0, Mathf.Sin(deg * Mathf.Deg2Rad));
                Lathe(supports, "Cork wedge", d * 23.2f + Vector3.up * y, wedge, Cork, 20).localRotation = Quaternion.FromToRotation(Vector3.up, -d);
            }
        Sectioned(root, "Calorimeter", new Vector3(cx, 0, 0), new[] { new Vector2(0, c0), new Vector2(15, c0), new Vector2(15, c1 - .6f), new Vector2(15.6f, c1),
            new Vector2(14.2f, c1), new Vector2(14.2f, c0 + 1), new Vector2(0, c0 + 1) }, Copper);
        // Level surface with a small meniscus climbing the copper wall.
        const float level = 19.5f, surface = c0 + 1 + level;
        Lathe(root, "Calorimeter water", new Vector3(cx, c0 + 1, 0), new[] { new Vector2(0, 0), new Vector2(14.1f, 0), new Vector2(14.1f, level + .55f),
            new Vector2(13.75f, level + .2f), new Vector2(13.1f, level + .05f), new Vector2(0, level) }, ClearWater);
        Sectioned(root, "Lid", new Vector3(cx, 0, 0), new[] { new Vector2(0, c1 + .1f), new Vector2(15.8f, c1 + .1f), new Vector2(15.8f, c1 + 1.3f),
            new Vector2(0, c1 + 1.3f) }, Dark);
        var stirrer = Group(root, "Stirrer", new Vector3(cx, 13.5f, 0));
        Part(stirrer, "Stirrer ring", Vector3.zero, ApparatusMeshes.Torus(11, .55f), Copper);
        Part(stirrer, "Stirrer rod", new Vector3(11 * Mathf.Cos(20 * Mathf.Deg2Rad), 0, 11 * Mathf.Sin(20 * Mathf.Deg2Rad)),
            ApparatusMeshes.Tube("Stirrer rod", new[] { Vector3.zero, new Vector3(0, 52, 0), new Vector3(-.6f, 55, 0), new Vector3(-2.6f, 57, 0),
                new Vector3(-5.6f, 57.4f, 0), new Vector3(-7.6f, 56, 0) }, .6f), Copper);
        var thermometerA = Thermometer(root, "Thermometer A", 24, 14, 3, 95);

        // Clamp stand holding thermometer A in a cork-lined two-jaw clamp.
        const float sx = 70, sz = 3, clampY = 88;
        Box(root, "Stand base", new Vector3(sx + 8, 2, sz), new Vector3(34, 4, 30), Dark);
        Cylinder(root, "Stand rod", new Vector3(sx, 64, sz), 4, 120, Steel);
        Sphere(root, "Rod end cap", new Vector3(sx, 124, sz), 4.4f, Steel);
        Box(root, "Boss head", new Vector3(sx, clampY, sz), new Vector3(8, 9, 8), Dark);
        Cylinder(root, "Boss screw knob", new Vector3(sx + 6.2f, clampY, sz), 5.4f, 2.6f, Rubber).localRotation = Quaternion.Euler(0, 0, 90);
        Stretch(Rod(root, "Clamp arm", 3, Steel), new Vector3(29.6f, clampY, sz), new Vector3(sx, clampY, sz));
        var clamp = Group(root, "Thermometer clamp", new Vector3(24, clampY, sz));
        Box(clamp, "Clamp bridge", new Vector3(0, 0, 4.3f), new Vector3(11.6f, 5, 2.2f), Steel);
        foreach (int side in new[] { -1, 1 })
        {
            Box(clamp, "Clamp jaw", new Vector3(side * 4.7f, 0, .8f), new Vector3(2.2f, 5, 9.2f), Steel);
            Box(clamp, "Cork pad", new Vector3(side * 3.4f, 0, 0), new Vector3(.6f, 4.4f, 4.6f), Cork);
        }
        Cylinder(clamp, "Clamp wing screw", new Vector3(6.6f, 0, -1.5f), 1.4f, 4, Steel).localRotation = Quaternion.Euler(0, 0, 90);

        // A ripple ring spreads where the first piece and a later one break the surface, at the moments they do (same fall as below).
        var rippleAt = new[] { 0, 17 };
        var rippleStart = new float[rippleAt.Length];
        var ripples = new Transform[rippleAt.Length];
        for (int k = 0; k < rippleAt.Length; k++)
        {
            int i = rippleAt[k];
            float u = Mathf.Sqrt((inTube[i].y - (surface - drop.y)) / (inTube[i].y - landed[i].y));
            rippleStart[k] = 7.3f + .018f * i + .5f * u;
            var at = drop + Vector3.Lerp(inTube[i], landed[i], u);
            ripples[k] = Part(root, "Ripple ring", new Vector3(at.x, surface + .03f, at.z), ApparatusMeshes.Torus(1, .1f, 40, 6), Ripple);
        }

        var up = home + Vector3.up * 48;
        var over = new Vector3(drop.x, up.y, drop.z);
        return t =>
        {
            float E(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
            // Heat until thermometer B steadies at 100 °C, lift the copper tube out, carry it over the screen, open the
            // trap door so the hot solid drops into the water, take the tube back, then stir and read thermometer A.
            Vector3 at;
            if (t < 8.4f) at = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(home, up, E(3, 4.2f)), over, E(4.2f, 6.2f)), drop, E(6.2f, 7.1f));
            else at = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(drop, over, E(8.5f, 9.3f)), up, E(9.3f, 10.9f)), home, E(10.9f, 11.8f));
            tube.localPosition = at;
            hinge.localRotation = Quaternion.Euler(0, 0, 100 * (E(7.1f, 7.35f) - E(8.3f, 8.5f)));
            solid.localPosition = t < 7.2f ? at : drop;
            for (int i = 0; i < pieces; i++)
            {
                float u = Mathf.Clamp01((t - 7.3f - .018f * i) / .5f);
                var p = Vector3.Lerp(inTube[i], landed[i], u);
                p.y = inTube[i].y + (landed[i].y - inTube[i].y) * u * u;
                bits[i].localPosition = p;
            }
            for (int k = 0; k < ripples.Length; k++)
            {
                float age = (t - rippleStart[k]) / .55f; // spreads and fades within about half a second
                ripples[k].localScale = age > 0 && age < 1
                    ? new Vector3(1, 0, 1) * Mathf.Lerp(.8f, 5.5f - k * 1.5f, Mathf.Sqrt(age)) + Vector3.up * .6f * (1 - age)
                    : Vector3.one * .001f;
            }
            thermometerB.Set(Mathf.Lerp(25, 100, E(0, 3)));
            thermometerA.Set(Mathf.Lerp(24, 31, E(8.3f, 11)));
            escaping.localScale = Vector3.one * Mathf.Max(.001f, E(1, 3)) * (1 + .1f * Mathf.Sin(t * 5));
            burnerFlame.localScale = new Vector3(1, 1 + .1f * Mathf.Sin(t * 13), 1);
            float stir = Mathf.InverseLerp(8.4f, 11.6f, t);
            stirrer.localPosition = new Vector3(cx, 13.5f + (stir > 0 && stir < 1 ? 9 * (.5f - .5f * Mathf.Cos(stir * Mathf.PI * 6)) : 0), 0);
        };
    }

    /// Turned part shown in section: the quarter facing the reader is cut away so the inside can be seen.
    Transform Sectioned(Transform parent, string name, Vector3 position, Vector2[] profile, Color32 color, int sides = 54) =>
        Part(parent, name, position, ApparatusMeshes.LatheCut(name, profile, -45, 270, sides), color);

    // Ice cubes (x, bottom above the floor, z, size) heaped on the beaker floor around the thermometer bulb.
    static readonly Vector4[] FrozenHeap =
    {
        new Vector4(-9, 0, -4, 11), new Vector4(3, 0, 2, 12), new Vector4(-4, 0, 11, 11), new Vector4(8, 0, 11, 10), new Vector4(13, 0, -1, 11),
        new Vector4(-13, 0, 6, 10), new Vector4(10, 0, -10, 10), new Vector4(-5, 9.5f, 3, 10), new Vector4(6, 9.5f, 6, 10), new Vector4(8, 9, -4, 9),
        new Vector4(-9, 9, 10, 9), new Vector4(1, 18, 5, 9), new Vector4(-4, 17.5f, -3, 8)
    };
    static readonly Vector4[] MeltingHeap =
    {
        new Vector4(-8, 0, 2, 10), new Vector4(5, 0, 6, 11), new Vector4(7, 0, -6, 9), new Vector4(-6, 0, -7, 9), new Vector4(-1, 9, 1, 9)
    };

    Action<float> Heating()
    {
        var inside = new Gauge[3];
        var outside = new Gauge[3];
        // Ice rests on the beaker floor around the thermometer bulb, as in the book.
        const float floor = 22.8f;
        IceHeap(root, "Solid ice", new Vector3(-57, floor, 0), FrozenHeap);
        var meltingIce = IceHeap(root, "Melting ice", new Vector3(0, floor, 0), MeltingHeap);
        var steam = Group(root, "Steam", new Vector3(57, 83, 0));
        for (int puff = 0; puff < 3; puff++)
            Shape(steam, "Vapour", PrimitiveType.Sphere, new Vector3((puff % 2) * 6, puff * 9, 0), new Vector3(5, 8, 5), Vapour);
        for (int i = 0; i < 3; i++)
        {
            int x = 57 * (i - 1);
            Tripod(x, 20, 22);
            Cup(root, x, 21, 23, 58, Glass);
            // The ice beaker holds only a little meltwater; the others are filled.
            if (i == 0) VesselWall(root, x, floor + 3, 21, 6, Blue, "Beaker water");
            else VesselWall(root, x, 46, 21, 43, Blue, "Beaker water");
            inside[i] = Thermometer(root, "Thermometer", x, 35, -16, 68);
            outside[i] = Thermometer(root, "Thermometer", x + 27, 25, -1, 55);
            Box(root, "Thermometer clip", new Vector3(x + 24.2f, 77.6f, -1), new Vector3(4.6f, 2, 3.6f), Steel);
        }
        Cylinder(root, "Burner base", new Vector3(57, 2, 0), 23, 4, Dark);
        Cylinder(root, "Burner tube", new Vector3(57, 7, 0), 6, 8, Steel);
        var flame = Flame(root, "Burner flame", new Vector3(57, 11, 0), 6.5f, 16);
        return t =>
        {
            float melted = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3, 6, t));
            float heated = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 10, t));
            // Ice warms to 0 °C, melting ice stays at 0 °C, then the water heats to 100 °C and boils.
            float[] reading = { Mathf.Lerp(-8, 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 3, t))), 0, 100 * heated };
            for (int i = 0; i < 3; i++) { inside[i].Set(reading[i]); outside[i].Set(reading[i]); }
            meltingIce.localScale = Vector3.one * Mathf.Max(.001f, 1 - melted);
            steam.localScale = Vector3.one * Mathf.Max(.001f, Mathf.InverseLerp(10, 12, t));
            flame.localScale = new Vector3(1, 1 + .12f * Mathf.Sin(t * 14), 1);
        };
    }

    Transform IceHeap(Transform parent, string name, Vector3 floor, Vector4[] cubes)
    {
        var heap = Group(parent, name, floor);
        for (int i = 0; i < cubes.Length; i++)
        {
            var c = cubes[i];
            var size = new Vector3(c.w, c.w * (.82f + .06f * (i % 3)), c.w * (.9f + .05f * (i % 4)));
            var piece = Box(heap, "Ice piece", new Vector3(c.x, c.y + size.y / 2, c.z), size, Ice);
            bool resting = c.y == 0;
            piece.localRotation = Quaternion.Euler(resting ? (i % 2 == 0 ? 2 : -2) : i * 23 % 30 - 15, i * 37 % 90 - 45, resting ? 0 : i * 17 % 24 - 12);
        }
        return heap;
    }

    /// Bunsen flame: a pale outer envelope around a brighter inner cone.
    Transform Flame(Transform parent, string name, Vector3 position, float radius, float height)
    {
        var flame = Group(parent, name, position);
        Part(flame, "Outer flame", Vector3.zero, FlameMesh("Outer flame", radius, height), FlameOuter);
        Part(flame, "Inner cone", Vector3.zero, FlameMesh("Inner cone", radius * .55f, height * .55f), FlameCore);
        return flame;

        Mesh FlameMesh(string meshName, float r, float h)
        {
            var profile = new Vector2[9];
            for (int i = 0; i < profile.Length; i++)
            {
                float t = i / (profile.Length - 1f);
                profile[i] = new Vector2(r * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .6f)) * (1 - t * .35f), h * t);
            }
            profile[profile.Length - 1] = new Vector2(0, h);
            return ApparatusMeshes.Lathe(meshName, profile, 32);
        }
    }

    void Tripod(float x, float height, float radius)
    {
        Part(root, "Stand top", new Vector3(x, height - .5f, 0), ApparatusMeshes.Torus(radius * .8f, 1.3f), Dark);
        // Wire gauze with a ceramic centre spreads the flame's heat.
        Box(root, "Wire gauze", new Vector3(x, height + 1.1f, 0), new Vector3(radius * 2.1f, .4f, radius * 2.1f), Steel, true);
        Cylinder(root, "Ceramic centre", new Vector3(x, height + 1.4f, 0), radius * 1.1f, .4f, White);
        for (int leg = 0; leg < 3; leg++)
        {
            float angle = leg * Mathf.PI * 2 / 3;
            Stretch(Rod(root, "Tripod leg", 2.6f, Steel),
                new Vector3(x + radius * Mathf.Cos(angle), 1, radius * Mathf.Sin(angle)),
                new Vector3(x + .8f * radius * Mathf.Cos(angle), height, .8f * radius * Mathf.Sin(angle)));
        }
    }

    void Caption(Transform parent, string value, Vector3 position, float height)
    {
        var text = new GameObject("Mark " + value).AddComponent<TMPro.TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.transform.localPosition = position;
        text.rectTransform.sizeDelta = new Vector2(height * 3, height * 1.5f);
        text.font = TMPro.TMP_Settings.defaultFontAsset;
        text.fontSize = height * 10;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = Dark;
        text.text = value;
        text.ForceMeshUpdate();
    }

    void Stand(float x, float height, float bossY)
    {
        Box(root, "Stand base", new Vector3(x + 19, 4, 0), new Vector3(67, 8, 54), Dark);
        foreach (int fx in new[] { -1, 1 })
            foreach (int fz in new[] { -1, 1 })
                Cylinder(root, "Stand foot", new Vector3(x + 19 + fx * 28, .4f, fz * 22), 7, 1.2f, Rubber);
        Cylinder(root, "Rod socket", new Vector3(x, 9.5f, 0), 9, 3, Steel);
        Cylinder(root, "Stand rod", new Vector3(x, height / 2, 0), 4, height, Steel);
        Sphere(root, "Rod end cap", new Vector3(x, height, 0), 4.4f, Steel);
        // Boss head clamping the arm to the rod.
        Box(root, "Boss head", new Vector3(x, bossY, 0), new Vector3(9, 10, 9), Dark);
        var screw = Cylinder(root, "Boss screw", new Vector3(x, bossY, -6.5f), 2, 5, Steel);
        screw.localRotation = Quaternion.Euler(90, 0, 0);
        Cylinder(root, "Boss screw knob", new Vector3(x, bossY, -9.5f), 6, 2, Dark).localRotation = Quaternion.Euler(90, 0, 0);
    }

    void Cup(Transform parent, float x, float bottom, float radius, float height, Color32 color)
    {
        // Clear glass shows the liquid and moving parts, so the vessel is a full beaker with a rolled lip.
        GlassVessel(parent, "Vessel base", new Vector3(x, bottom, 0), radius, height, color, color.Equals(Steel) ? .7f : 1.1f);
    }

    /// A liquid column, or a glass tube when the colour is glass.
    Transform VesselWall(Transform parent, float x, float centerY, float radius, float height, Color32 color, string name = "Vessel wall")
    {
        if (color.a == 255 && !color.Equals(Glass))
        {
            // Liquid inside a beaker: a solid column with a slight meniscus.
            var liquid = new[] { new Vector2(0, -height / 2), new Vector2(radius - 1.4f, -height / 2), new Vector2(radius - 1.2f, height / 2 - 1),
                new Vector2(radius - 2.2f, height / 2 - .2f), new Vector2(0, height / 2 - .5f) };
            return Lathe(parent, name, new Vector3(x, centerY, 0), liquid, Water);
        }
        var tube = new[] { new Vector2(radius, -height / 2), new Vector2(radius, height / 2), new Vector2(radius - 1, height / 2), new Vector2(radius - 1, -height / 2) };
        return Part(parent, name, new Vector3(x, centerY, 0), ApparatusMeshes.Lathe(name + " tube", tube, 48, true), color);
    }

    /// Reading of a laboratory thermometer: sets the red alcohol column to a temperature in °C.
    sealed class Gauge
    {
        public Transform Column;
        public float Zero, PerDegree, Low;

        public void Set(float celsius)
        {
            float top = Mathf.Max(1, Zero + Mathf.Max(celsius, Low - 2) * PerDegree);
            Column.localPosition = new Vector3(0, top / 2, 0);
            Column.localScale = new Vector3(.7f, top, .7f);
        }
    }

    /// Laboratory thermometer reading -10 to 110 °C with its bulb centre at (x, bottom, z): red alcohol in an elongated
    /// bulb, a 6 mm glass stem with a white enamel back strip, the capillary, 2° graduations numbered every 20° and a
    /// hanging ring at the top.
    Gauge Thermometer(Transform parent, string name, float x, float bottom, float z, float height)
    {
        const float low = -10, high = 110, stem = 3.1f;
        var body = Group(parent, name, new Vector3(x, bottom, z));
        Lathe(body, "Bulb liquid", Vector3.zero, new[] { new Vector2(0, -5.6f), new Vector2(1.5f, -5.4f), new Vector2(2.2f, -4.4f),
            new Vector2(2.3f, -3), new Vector2(2.3f, 3.6f), new Vector2(1.1f, 5.4f), new Vector2(.4f, 6.2f), new Vector2(0, 6.2f) }, Red, 24);
        Lathe(body, "Thermometer glass", Vector3.zero, new[] { new Vector2(0, -6.4f), new Vector2(1.8f, -6.2f), new Vector2(2.75f, -5),
            new Vector2(2.85f, -3), new Vector2(2.85f, 4), new Vector2(stem, 6.8f), new Vector2(stem, height - stem),
            new Vector2(stem * .72f, height - stem * .3f), new Vector2(0, height) }, Glass, 28);
        Part(body, "Thermometer ring", new Vector3(0, height + 1.5f, 0), ApparatusMeshes.Torus(1.8f, .5f), Glass).localRotation = Quaternion.Euler(90, 0, 0);
        float stripBottom = 7.5f, stripTop = height - 4.5f;
        Box(body, "Enamel strip", new Vector3(0, (stripBottom + stripTop) / 2, 1.1f), new Vector3(5, stripTop - stripBottom, .4f), White, true);
        Box(body, "Capillary", new Vector3(0, (6 + stripTop) / 2, .75f), new Vector3(.3f, stripTop - 6, .1f), new Color32(186, 196, 204, 255), true);
        float scaleBottom = stripBottom + 2.5f, perDegree = (stripTop - 2 - scaleBottom) / (high - low);
        Part(body, "Thermometer graduation", new Vector3(.45f, scaleBottom, .85f),
            ApparatusMeshes.Graduations((high - low) * perDegree, 2 * perDegree, new Vector3(.7f, 1.3f, 1.3f), .13f, .08f, 5, 5), Dark)
            .localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
        float zero = scaleBottom - low * perDegree;
        for (int c = 0; c <= 100; c += 20)
            Caption(body, c.ToString(), new Vector3(-1.45f, zero + c * perDegree, .8f), 1.1f);
        Caption(body, "°C", new Vector3(-1.2f, stripTop - .9f, .8f), 1);
        var gauge = new Gauge { Column = Box(body, "Thermometer column", Vector3.zero, Vector3.one, Red, true), Zero = zero, PerDegree = perDegree, Low = low };
        gauge.Set(20);
        return gauge;
    }

    Transform Wheel(Transform parent, string name, Vector3 position, float diameter, Color32 color)
    {
        var axle = Group(parent, name, position);
        float r = diameter / 2;
        // Turned pulley: flanged rims either side of a V groove, with a hub and axle.
        var wheel = new[] { new Vector2(r * .3f, -2), new Vector2(r, -2), new Vector2(r, -1.3f), new Vector2(r * .72f, 0),
            new Vector2(r, 1.3f), new Vector2(r, 2), new Vector2(r * .3f, 2), new Vector2(r * .3f, 2.4f), new Vector2(0, 2.4f) };
        Lathe(axle, "Wheel", Vector3.zero, wheel, color).localRotation = Quaternion.Euler(-90, 0, 0);
        Lathe(axle, "Wheel back", Vector3.zero, new[] { new Vector2(0, -2.4f), new Vector2(r * .3f, -2.4f), new Vector2(r * .3f, -2) }, color)
            .localRotation = Quaternion.Euler(-90, 0, 0);
        Cylinder(axle, "Axle", Vector3.zero, 1.4f, 7, Steel).localRotation = Quaternion.Euler(90, 0, 0);
        Box(axle, "Spoke", new Vector3(0, diameter * .2f, -2.5f), new Vector3(1.2f, diameter * .35f, 1), Dark, true);
        return axle;
    }

    Transform Rod(Transform parent, string name, float diameter, Color32 color) =>
        Cylinder(parent, name, Vector3.zero, diameter, 1, color, true);

    static void Stretch(Transform rod, Vector3 start, Vector3 end)
    {
        var axis = end - start;
        rod.localPosition = (start + end) * .5f;
        rod.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
        var scale = rod.localScale;
        scale.y = axis.magnitude * .5f;
        rod.localScale = scale;
    }

    // Parts thicker than this get softened edges; ticks and thin marks stay crisp and cheap.
    const float RoundedMinimum = 1.5f;

    /// Rounded box at real size. Pass unit = true for parts whose scale is animated.
    Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Color32 color, bool unit = false)
    {
        float smallest = Mathf.Min(size.x, size.y, size.z);
        if (unit || smallest < RoundedMinimum) return Shape(parent, name, PrimitiveType.Cube, position, size, color);
        return Part(parent, name, position, ApparatusMeshes.RoundedBox(size, Mathf.Min(smallest * .16f, 2.4f)), color);
    }

    /// Cylinder with rounded rims at real size. Pass unit = true for parts whose scale is animated.
    Transform Cylinder(Transform parent, string name, Vector3 position, float diameter, float height, Color32 color, bool unit = false)
    {
        if (unit || Mathf.Min(diameter, height) < .3f)
            return Shape(parent, name, PrimitiveType.Cylinder, position, new Vector3(diameter, height / 2, diameter), color);
        return Part(parent, name, position, ApparatusMeshes.Cylinder(diameter, height), color);
    }

    Transform Part(Transform parent, string name, Vector3 position, Mesh mesh, Color32 color)
    {
        var part = Group(parent, name, position);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material(color);
        return part;
    }

    Transform Lathe(Transform parent, string name, Vector3 position, Vector2[] profile, Color32 color, int sides = 48) =>
        Part(parent, name, position, ApparatusMeshes.Lathe(name, profile, sides), color);

    /// Open-topped glass vessel with a thick base, rolled lip and walls of real thickness.
    Transform GlassVessel(Transform parent, string name, Vector3 position, float radius, float height, Color32 color, float wall = 1.1f)
    {
        float r = radius, w = wall, lip = w * .7f;
        var profile = new[]
        {
            new Vector2(0, 0), new Vector2(r - 2.5f, 0), new Vector2(r - .6f, .5f), new Vector2(r, 2.5f),
            new Vector2(r, height - lip), new Vector2(r + lip * .5f, height - lip * .3f), new Vector2(r + lip * .2f, height + lip * .2f),
            new Vector2(r - w, height), new Vector2(r - w, w * 2.2f), new Vector2(r - w - 1.5f, w * 1.6f), new Vector2(0, w * 1.6f)
        };
        return Lathe(parent, name, position, profile, color, 56);
    }

    Transform Shape(Transform parent, string name, PrimitiveType primitive, Vector3 position, Vector3 size, Color32 color)
    {
        var shape = GameObject.CreatePrimitive(primitive);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = size;
        shape.GetComponent<Renderer>().sharedMaterial = material(color);
        var collider = shape.GetComponent<Collider>();
        UnityEngine.Object.DestroyImmediate(collider);
        return shape.transform;
    }

    Transform Sphere(Transform parent, string name, Vector3 position, float diameter, Color32 color) =>
        Shape(parent, name, PrimitiveType.Sphere, position, Vector3.one * diameter, color);

    static Transform Group(Transform parent, string name, Vector3 position)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    static float Cycle(float seconds) => (1 - Mathf.Cos(seconds * Mathf.PI / 2)) * .5f;
}
