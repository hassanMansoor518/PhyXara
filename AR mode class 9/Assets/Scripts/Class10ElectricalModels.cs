using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class Class10ExperimentModel
{
    Action<float> OhmsLaw()
    {
        EBench();
        var source = ESource(new Vector3(-55, 0, 35));
        var key = EKey("Main key", new Vector3(-9, 0, 36));
        var rheostat = ERheostat("Rheostat", new Vector3(46, 0, 35));
        var ammeter = EMeter("Ammeter", new Vector3(-47, 0, -36), "A", .5f);
        var voltmeter = EMeter("Voltmeter", new Vector3(44, 0, -36), "V", 3);
        var wire = Group(root, "Test wire", new Vector3(0, 0, -2));
        Box(wire, "Wire support", new Vector3(0, 4, 0), new Vector3(43, 3, 12), White);
        EPost(wire, new Vector3(-17, 6.5f, 0), Red);
        EPost(wire, new Vector3(17, 6.5f, 0), Dark);
        Rod(wire, "Conductor", new Vector3(-17, 8, 0), new Vector3(17, 8, 0), .8f, Steel);
        EText(wire, "6 ohm", new Vector3(0, 5.8f, -3), 22).localRotation = Quaternion.Euler(90, 0, 0);
        var left = new Vector3(-17, 8, -2);
        var right = new Vector3(17, 8, -2);
        // Series loop: source + -> key -> rheostat -> ammeter -> test wire -> source -. The voltmeter is across the wire.
        // Leads lie on the bench and rise to plugs pushed onto the terminals; none crosses another or a meter.
        var supply = ELead("Source to key", Red, source.positive, key.left);
        var feed = ELead("Key to rheostat", Red, key.right, rheostat.left);
        var toAmmeter = ELead("Rheostat to ammeter", Wire, rheostat.right, new Vector3(81, Bench, 26), new Vector3(81, Bench, -54),
            new Vector3(-70, Bench, -54), ammeter.positive);
        // Meter terminals sit on the front ledge, so their leads leave sideways and round the case, never back through it.
        var toWire = ELead("Ammeter to conductor", Red, ammeter.negative, new Vector3(-26, Bench, -47), new Vector3(-23, Bench, -32),
            new Vector3(-30, Bench, -8), left);
        var back = ELead("Conductor return", Wire, right, new Vector3(24, Bench, 12), new Vector3(-30, Bench, 12), source.negative);
        ELead("Voltage positive", Red, left, new Vector3(-8, Bench, -16), new Vector3(14, Bench, -28), new Vector3(24, Bench, -47), voltmeter.positive);
        ELead("Voltage negative", Wire, right, new Vector3(25, Bench, -12), new Vector3(66, Bench, -24), new Vector3(64, Bench, -47), voltmeter.negative);
        var flowPath = supply.Concat(feed).Concat(toAmmeter).Concat(toWire).Concat(back).ToArray();
        var flow = Sphere(root, "Conventional current", source.positive, Vector3.one * .001f, Yellow);
        Mark(source.body, "DC source"); Mark(key.body, "Circuit key"); Mark(rheostat.body, "Variable rheostat");
        Mark(rheostat.slider, "Rheostat slider"); Mark(wire, "Test wire: 6 ohm"); Mark(ammeter.body, "Ammeter in series"); Mark(voltmeter.body, "Voltmeter across the wire");
        // Current flows once the blade touches the far terminal (97% closed, 2.77 s); the rheostat then falls from 24 to 1.5 ohm.
        float Current(float s) => (EProgress(s, 1, 3) >= .97f ? 1 : 0) * 3 / (6 + Mathf.Lerp(24, 1.5f, EProgress(s, 3, 9)));
        return t =>
        {
            float closed = EProgress(t, 1, 3), change = EProgress(t, 3, 9);
            ECloseKey(key.blade, closed);
            rheostat.slider.localPosition = new Vector3(Mathf.Lerp(-14, 14, change), 0, 0);
            // I / 0.5 A on the ammeter and 6 ohm x I / 3 V on the voltmeter are the same fraction of full scale.
            float deflection = EPointer(s => Current(s) / .5f, t);
            ENeedle(ammeter.needle, deflection);
            ENeedle(voltmeter.needle, deflection);
            EFlow(flow, flowPath, t, 3, 10);
        };
    }

    Action<float> SeriesCircuit()
    {
        EBench();
        var source = ESource(new Vector3(-55, 0, 35));
        var key = EKey("Main key", new Vector3(-9, 0, 36));
        var rheostat = ERheostat("Rheostat", new Vector3(46, 0, 35));
        var ammeter = EMeter("Ammeter", new Vector3(-47, 0, -36), "A", .5f);
        var voltmeter = EMeter("Voltmeter", new Vector3(44, 0, -36), "V", 3);
        var first = EResistor("R1", new Vector3(-18, 8, -1), 2);
        var second = EResistor("R2", new Vector3(18, 8, -1), 4);
        var left = new Vector3(-33, 8, -1);
        var right = new Vector3(33, 8, -1);
        ELead("Source to key", Red, source.positive, key.left);
        ELead("Key to rheostat", Red, key.right, rheostat.left);
        ELead("Rheostat to ammeter", Wire, rheostat.right, new Vector3(81, Bench, 26), new Vector3(81, Bench, -54),
            new Vector3(-70, Bench, -54), ammeter.positive);
        ELead("Ammeter to R1", Red, ammeter.negative, new Vector3(-26, Bench, -47), new Vector3(-23, Bench, -32), new Vector3(-40, Bench, -12), left);
        ELead("Series junction", Wire, new Vector3(-3, 8, -1), new Vector3(3, 8, -1));
        ELead("R2 return", Wire, right, new Vector3(38, Bench, 14), new Vector3(-30, Bench, 14), source.negative);
        ELead("Voltage across series positive", Red, left, new Vector3(-22, Bench, -10), new Vector3(14, Bench, -28), new Vector3(24, Bench, -47),
            voltmeter.positive);
        ELead("Voltage across series negative", Wire, right, new Vector3(42, Bench, -10), new Vector3(66, Bench, -24), new Vector3(64, Bench, -47),
            voltmeter.negative);
        var path = new[] { left, new Vector3(-3, 8, -1), new Vector3(3, 8, -1), right };
        var flow = Sphere(root, "Same current through R1 and R2", left, Vector3.one * .001f, Yellow);
        Mark(source.body, "DC source"); Mark(key.body, "Circuit key"); Mark(rheostat.body, "Rheostat");
        Mark(first, "R1: 2 ohm"); Mark(second, "R2: 4 ohm"); Mark(ammeter.body, "Series-current ammeter"); Mark(voltmeter.body, "Voltage across R1 + R2");
        return t =>
        {
            float closed = EProgress(t, 1, 3), change = EProgress(t, 3, 9);
            ECloseKey(key.blade, closed);
            rheostat.slider.localPosition = new Vector3(Mathf.Lerp(-14, 14, change), 0, 0);
            float current = closed * 3 / (2 + 4 + Mathf.Lerp(24, 4, change));
            ENeedle(ammeter.needle, current / .5f);
            ENeedle(voltmeter.needle, current * (2 + 4) / 3);
            EFlow(flow, path, t, 3, 10);
        };
    }

    Action<float> ParallelCircuit()
    {
        EBench();
        var source = ESource(new Vector3(49, 0, 45), false);
        var key = EKey("Main key", new Vector3(-40, 0, 46));
        var ammeter = EMeter("Total-current ammeter", new Vector3(-65, 0, 2), "A", 3);
        var voltmeter = EMeter("Common-voltage voltmeter", new Vector3(0, 0, -45), "V", 3);
        var resistors = new Transform[3];
        var flows = new Transform[3];
        var branchPaths = new Vector3[3][];
        int[] resistance = { 2, 3, 4 };
        ELead("Positive rail", Red, new Vector3(-42, 8, -24), new Vector3(-42, 8, 24));
        ELead("Negative rail", Wire, new Vector3(42, 8, -24), new Vector3(42, 8, 24));
        for (int i = 0; i < 3; i++)
        {
            float z = 24 - i * 24;
            resistors[i] = EResistor("R" + (i + 1), new Vector3(0, 8, z), resistance[i]);
            branchPaths[i] = new[] { new Vector3(-42, 8, z), new Vector3(-15, 8, z), new Vector3(15, 8, z), new Vector3(42, 8, z) };
            ELead("Branch " + (i + 1) + " input", Red, branchPaths[i][0], branchPaths[i][1]);
            ELead("Branch " + (i + 1) + " return", Wire, branchPaths[i][2], branchPaths[i][3]);
            flows[i] = Sphere(root, "Branch " + (i + 1) + " current", branchPaths[i][0], Vector3.one * .001f, Yellow);
        }
        // The knife key is symmetric: the supply comes in on its right terminal and leaves for the ammeter on its left.
        ELead("Source to key", Red, source.positive, new Vector3(20, Bench, 30), new Vector3(-20, Bench, 36), key.right);
        ELead("Key to ammeter", Red, key.left, new Vector3(-80, Bench, 34), new Vector3(-83, Bench, -20), ammeter.positive);
        ELead("Ammeter to branch junction", Red, ammeter.negative, new Vector3(-42, 8, -6));
        ELead("Parallel return", Wire, new Vector3(42, 8, 24), new Vector3(70, Bench, 18), source.negative);
        ELead("Voltage positive", Red, new Vector3(-42, 8, -24), new Vector3(-42, Bench, -50), voltmeter.positive);
        ELead("Voltage negative", Wire, new Vector3(42, 8, -24), new Vector3(42, Bench, -50), voltmeter.negative);
        Mark(source.body, "DC source: 2 V example"); Mark(key.body, "Circuit key");
        for (int i = 0; i < 3; i++) Mark(resistors[i], "R" + (i + 1) + ": " + resistance[i] + " ohm");
        Mark(ammeter.body, "Total current: I1 + I2 + I3"); Mark(voltmeter.body, "Common branch voltage");
        return t =>
        {
            float closed = EProgress(t, 1, 3);
            ECloseKey(key.blade, closed);
            float voltage = 2 * closed;
            float totalCurrent = voltage / 2 + voltage / 3 + voltage / 4;
            ENeedle(ammeter.needle, totalCurrent / 3);
            ENeedle(voltmeter.needle, voltage / 3);
            for (int i = 0; i < flows.Length; i++) EFlow(flows[i], branchPaths[i], t, 3, 9);
        };
    }

    Action<float> Galvanometer()
    {
        EBench();
        var source = ESource(new Vector3(-55, 0, 40));
        var mainKey = EKey("Main key K1", new Vector3(-9, 0, 40));
        var shuntKey = EKey("Shunt key K2", new Vector3(48, 0, -44));
        var resistance = Group(root, "Series resistance R", new Vector3(47, 0, 35));
        Box(resistance, "Resistance box", new Vector3(0, 8, 0), new Vector3(36, 12, 22), Wood);
        Box(resistance, "Ebonite panel", new Vector3(0, 14.35f, 0), new Vector3(34, .7f, 20), Wire);
        for (int i = 0; i < 3; i++)
        {
            var plug = Group(resistance, "Resistance plug " + i, new Vector3(-10 + i * 10, 17, 0));
            Cylinder(plug, "Brass socket", Vector3.down * 1.6f, 6, 1.1f, Brass);
            Cylinder(plug, "Insulated grip", Vector3.up * 1.6f, 4.8f, 3.3f, Dark);
        }
        EPost(resistance, new Vector3(-21, 3.4f, 0), Red); EPost(resistance, new Vector3(21, 3.4f, 0), Dark);
        var galvanometer = EMeter("Galvanometer G", new Vector3(0, 0, -9), "G", 40);
        var shunt = ERheostat("Adjustable shunt S", new Vector3(0, 0, -44));
        ELead("Source to K1", Red, source.positive, mainKey.left);
        ELead("K1 to series resistance", Red, mainKey.right, new Vector3(26, 3.4f, 35));
        ELead("Resistance to G", Red, new Vector3(68, 3.4f, 35), new Vector3(80, Bench, 30), new Vector3(80, Bench, -56),
            new Vector3(-34, Bench, -56), new Vector3(-34, Bench, -24), galvanometer.positive);
        ELead("G return", Wire, galvanometer.negative, new Vector3(21, Bench, -19), new Vector3(20, Bench, -4), new Vector3(-38, Bench, 10), source.negative);
        ELead("Shunt input", Red, galvanometer.positive, new Vector3(-16, Bench, -30), new Vector3(-30, Bench, -40), shunt.left);
        var toShuntKey = ELead("Shunt to K2", Wire, shunt.right, shuntKey.left);
        var shuntReturn = ELead("Shunt return", Wire, shuntKey.right, new Vector3(74, Bench, -38), new Vector3(68, Bench, -26),
            new Vector3(24, Bench, -24), galvanometer.negative);
        var mainFlow = Sphere(root, "Galvanometer current", galvanometer.positive, Vector3.one * .001f, Yellow);
        var splitFlow = Sphere(root, "Diverted shunt current", shunt.left, Vector3.one * .001f, Green);
        var splitPath = new[] { shunt.left }.Concat(toShuntKey).Concat(shuntReturn).ToArray();
        Mark(source.body, "DC source"); Mark(mainKey.body, "Main key K1"); Mark(resistance, "High series resistance R");
        Mark(galvanometer.body, "Galvanometer G"); Mark(shunt.body, "Adjustable shunt S"); Mark(shuntKey.body, "Shunt key K2"); Mark(galvanometer.needle, "Deflection falls to one half");
        return t =>
        {
            float closed = EProgress(t, 1, 3), shunted = EProgress(t, 6, 9);
            ECloseKey(mainKey.blade, closed); ECloseKey(shuntKey.blade, EProgress(t, 5, 6));
            shunt.slider.localPosition = new Vector3(Mathf.Lerp(-14, 14, shunted), 0, 0);
            ENeedle(galvanometer.needle, .8f * closed * (1 - .5f * shunted));
            EFlow(mainFlow, new[] { galvanometer.positive, galvanometer.negative }, t, 3, 10);
            EFlow(splitFlow, splitPath, t, 6, 10);
        };
    }

    Action<float> MagneticField()
    {
        EBench();
        MillimetreScale(root, new Vector3(-70, 2.96f, -52), 140, 20, true);
        var magnet = Group(root, "Bar magnet", new Vector3(0, 9, 0));
        var south = Box(magnet, "South pole", new Vector3(-15, 0, 0), new Vector3(30, 12, 18), Blue);
        var north = Box(magnet, "North pole", new Vector3(15, 0, 0), new Vector3(30, 12, 18), Red);
        Box(magnet, "Magnet center seam", Vector3.zero, new Vector3(.8f, 12.15f, 18.1f), Steel);
        EText(magnet, "S", new Vector3(-17, 6.2f, 0), 45).localRotation = Quaternion.Euler(90, 0, 0);
        EText(magnet, "N", new Vector3(17, 6.2f, 0), 45).localRotation = Quaternion.Euler(90, 0, 0);
        Transform firstLine = null, outerLine = null;
        foreach (int side in new[] { -1, 1 })
            for (int curve = 0; curve < 3; curve++)
            {
                float reach = side * (26 + curve * 18);
                var line = new GameObject("External field " + side + " " + curve).AddComponent<LineRenderer>();
                line.transform.SetParent(root, false); line.useWorldSpace = false;
                line.positionCount = 25; line.startWidth = line.endWidth = .0007f;
                line.sharedMaterial = material(Blue);
                for (int i = 0; i < line.positionCount; i++) line.SetPosition(i, EFieldPoint(i / 24f, reach));
                for (int arrow = 1; arrow <= 3; arrow++)
                {
                    float u = arrow / 4f;
                    var point = EFieldPoint(u, reach);
                    var direction = (EFieldPoint(u + .01f, reach) - EFieldPoint(u - .01f, reach)).normalized;
                    var cross = Vector3.Cross(direction, Vector3.up);
                    Rod(root, "Field arrow " + side + " " + curve + " " + arrow + " a", point, point - direction * 3 + cross * 1.7f, .65f, Blue);
                    Rod(root, "Field arrow " + side + " " + curve + " " + arrow + " b", point, point - direction * 3 - cross * 1.7f, .65f, Blue);
                }
                if (!firstLine) firstLine = line.transform;
                outerLine = line.transform;
            }
        var compass = Group(root, "Tracing compass", Vector3.zero);
        Cylinder(compass, "Compass case", Vector3.zero, 15, 3, Brass);
        Cylinder(compass, "Compass dial", Vector3.up * 1.8f, 13, .5f, White);
        OpticsRing(compass, "Compass bezel", Vector3.up * 2.7f, 6.9f, .55f, Dark).localRotation = Quaternion.Euler(0, 0, 90);
        var compassScale = Group(compass, "Compass Scale", Vector3.zero);
        for (int degrees = 0; degrees < 360; degrees += 10)
        {
            var heading = Quaternion.Euler(0, degrees, 0);
            bool cardinal = degrees % 90 == 0;
            Box(compassScale, "Azimuth graduation", heading * (Vector3.forward * 5.7f) + Vector3.up * 2.08f,
                new Vector3(cardinal ? .24f : .14f, .08f, cardinal ? 1.1f : .5f), Dark).localRotation = heading;
            if (cardinal) PlateText(compassScale, "NESW"[degrees / 90].ToString(), heading * (Vector3.forward * 4.1f) + Vector3.up * 2.17f, 10);
        }
        var needle = Group(compass, "Compass needle", Vector3.up * 2.8f);
        Box(needle, "North seeking end", Vector3.right * 2.8f, new Vector3(6, .8f, 1.4f), Red);
        Box(needle, "South seeking end", Vector3.left * 2.8f, new Vector3(6, .8f, 1.4f), Blue);
        Sphere(needle, "Compass pivot", Vector3.up * .5f, Vector3.one * 1.5f, Dark);
        var marks = Group(root, "Traced field points", Vector3.zero);
        var dots = new Transform[9];
        for (int i = 0; i < dots.Length; i++) dots[i] = Sphere(marks, "Marked point " + i, EFieldPoint((i + 1) / 10f, 62), Vector3.one * .001f, Dark);
        Mark(north, "North pole N"); Mark(south, "South pole S"); Mark(compass, "Tracing compass");
        Mark(needle, "North-seeking compass needle"); Mark(firstLine, "External field: N to S"); Mark(outerLine, "Curved magnetic field line"); Mark(marks, "Compass trace marks");
        return t =>
        {
            float travel = Mathf.Lerp(.08f, .92f, EProgress(t, 3, 10));
            compass.localPosition = EFieldPoint(travel, 62) + Vector3.up;
            var direction = EFieldPoint(travel + .01f, 62) - EFieldPoint(travel - .01f, 62);
            needle.localRotation = Quaternion.Euler(0, -Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg, 0);
            for (int i = 0; i < dots.Length; i++) dots[i].localScale = Vector3.one * (t >= 3 && travel >= (i + 1) / 10f ? 1.5f : .001f);
        };
    }

    static readonly Color32 Constantan = new Color32(181, 160, 140, 255);
    static readonly Color32 Black = new Color32(28, 28, 30, 255);
    static readonly Color32 Gold = new Color32(228, 174, 73, 255);
    static readonly Color32 Mirror = new Color32(177, 193, 210, 255);
    static readonly Color32 MeterGlass = new Color32(200, 225, 235, 60);

    void EBench()
    {
        Box(root, "Laboratory board", new Vector3(0, 1.1f, 0), new Vector3(172, 1.8f, 120), Wood);
        Feet(root, 77, 53, 0);
        Box(root, "Insulated bench surface", new Vector3(0, 2.2f, 0), new Vector3(168, .4f, 116), Enamel);
    }

    /// Bench supply with its terminals standing on the bench in front of the face. The positive (red) terminal is on the
    /// right, towards the key, unless <paramref name="positiveRight"/> is false.
    (Transform body, Vector3 positive, Vector3 negative) ESource(Vector3 position, bool positiveRight = true)
    {
        var body = Group(root, "DC power supply", position);
        Box(body, "Power supply housing", new Vector3(0, 13, 0), new Vector3(32, 24, 24), Dark);
        Box(body, "Power supply face", new Vector3(0, 14, -12.6f), new Vector3(29, 18, 1), Steel);
        var control = Group(body, "Voltage control", new Vector3(-8, 14, -14));
        control.localRotation = Quaternion.Euler(-90, 0, 0);
        Cylinder(control, "Knob", Vector3.zero, 7, 3, Dark);
        Knurl(control, 3.5f, 1.4f);
        Box(control, "Setting index", new Vector3(0, 1.55f, 1.4f), new Vector3(.55f, .1f, 2.1f), White);
        for (int i = -4; i <= 4; i++)
            Box(body, "Supply ventilation", new Vector3(i * 2.8f, 25.04f, 3), new Vector3(.75f, .1f, 8), Wire);
        Screw(body, new Vector3(12, 21, -13.2f), 1.8f, true);
        var plus = new Vector3(positiveRight ? 13 : 6, 3.4f, -14);
        var minus = new Vector3(positiveRight ? 6 : 13, 3.4f, -14);
        EPost(body, plus, Red); EPost(body, minus, Dark);
        EText(body, "DC", new Vector3(9.5f, 20, -13.3f), 24);
        return (body, position + plus, position + minus);
    }

    (Transform body, Transform blade, Vector3 left, Vector3 right) EKey(string name, Vector3 position)
    {
        var body = Group(root, name, position);
        Box(body, "Key base", new Vector3(0, 4, 0), new Vector3(21, 5, 14), Wood);
        Box(body, "Key insulator", new Vector3(0, 6.6f, 0), new Vector3(19, .8f, 11), Dark);
        Screw(body, new Vector3(0, 7.05f, 3), 1.8f);
        EPost(body, new Vector3(-7, 7, 0), Brass); EPost(body, new Vector3(7, 7, 0), Brass);
        var blade = Group(body, "Knife lever", new Vector3(-7, 7, 0));
        Rod(blade, "Conducting blade", Vector3.zero, Vector3.right * 14, 1.4f, Brass);
        Box(blade, "Insulated handle", Vector3.right * 11, new Vector3(6, 4, 5), Dark);
        return (body, blade, position + new Vector3(-7, 7, 0), position + new Vector3(7, 7, 0));
    }

    (Transform body, Transform slider, Vector3 left, Vector3 right) ERheostat(string name, Vector3 position)
    {
        var body = Group(root, name, position);
        Box(body, "Rheostat base", new Vector3(0, 5, 0), new Vector3(49, 5, 17), Dark);
        Cylinder(body, "Ceramic winding core", new Vector3(0, 10, 0), 8, 38, White).localRotation = Quaternion.Euler(0, 0, 90);
        var winding = Part(body, "Resistance winding", new Vector3(-17.5f, 10, 0), ApparatusMeshes.Helix("Rheostat winding", 4.15f, .32f, 35, 32, 20), Constantan);
        winding.localRotation = Quaternion.Euler(0, 0, 90);
        // The slider wipes a bright track through the enamel along the top of the coil.
        Box(body, "Wiper contact track", new Vector3(0, 14.2f, 0), new Vector3(35, .25f, 1.2f), Brass);
        foreach (int side in new[] { -1, 1 })
            Box(body, "Ceramic end bracket", new Vector3(side * 20, 9, 0), new Vector3(3.4f, 8, 11), Enamel);
        Rod(body, "Slider rail", new Vector3(-23, 16, -3), new Vector3(23, 16, -3), 1.4f, Brass);
        var slider = Group(body, "Slider", Vector3.zero);
        Box(slider, "Slider contact", new Vector3(0, 13, -1.5f), new Vector3(5, 8, 8), Red);
        Screw(slider, new Vector3(0, 17.05f, -.8f), 2.5f);
        EPost(body, new Vector3(-23, 8, 0), Red); EPost(body, new Vector3(23, 16, -3), Dark);
        return (body, slider, position + new Vector3(-23, 8, 0), position + new Vector3(23, 16, -3));
    }

    /// Moving-coil meter on four rubber feet, with its terminals on a moulded ledge below the dial so the leads
    /// never cover the scale. Dial marks are sized to stay legible on a phone held at arm's length.
    (Transform body, Transform needle, Vector3 positive, Vector3 negative) EMeter(string name, Vector3 position, string symbol, float range)
    {
        const float lift = 3.3f; // rubber feet raise the case off the bench (top at 2.4 mm)
        var body = Group(root, name, position + Vector3.up * lift);
        Box(body, "Meter housing", new Vector3(0, 12, 0), new Vector3(31, 23, 12), Dark);
        Box(body, "Terminal ledge", new Vector3(0, 1.75f, -8.25f), new Vector3(31, 2.5f, 4.5f), Dark);
        foreach (int side in new[] { -1, 1 })
        foreach (float z in new[] { -8.8f, 4.2f })
            Cylinder(body, "Rubber foot", new Vector3(side * 12.5f, -.2f, z), 4.4f, 1.4f, Rubber);
        Box(body, "Inset ivory dial", new Vector3(0, 13, -6.6f), new Vector3(27, 19, 1), White);
        foreach (int side in new[] { -1, 1 })
        {
            Box(body, "Meter bezel", new Vector3(side * 13.2f, 13, -7.55f), new Vector3(1.5f, 19.5f, 1.1f), Steel);
            Box(body, "Meter bezel", new Vector3(0, 13 + side * 9.7f, -7.55f), new Vector3(27.8f, 1.3f, 1.1f), Steel);
            Screw(body, new Vector3(side * 13.1f, 21.5f, -8.18f), 1.25f, true);
        }
        var scale = Group(body, "Meter Scale", new Vector3(0, 8, -7.32f));
        int divisions = symbol == "G" ? 40 : range < 1 ? 25 : 30;
        int majorEvery = symbol == "G" ? 10 : 5;
        for (int tick = 0; tick <= divisions; tick++)
        {
            float fraction = tick / (float)divisions;
            float angle = Mathf.Lerp(-65, 65, fraction) * Mathf.Deg2Rad;
            var axis = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
            bool major = tick % majorEvery == 0;
            Rod(scale, "Scale tick", axis * (major ? 9.9f : 10.9f), axis * 12.1f, major ? .46f : .26f, Wire);
            if (major)
                EText(scale, (range * fraction).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), axis * 8.1f, 19);
        }
        // Anti-parallax mirror arc under the pointer, and a glass window over the whole dial.
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Lerp(-62, 62, i / 12f) * Mathf.Deg2Rad, b = Mathf.Lerp(-62, 62, (i + 1) / 12f) * Mathf.Deg2Rad;
            Rod(body, "Mirror strip", new Vector3(0, 8, -7.12f) + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * 9.4f,
                new Vector3(0, 8, -7.12f) + new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0) * 9.4f, .7f, Mirror);
        }
        Box(body, "Glass window", new Vector3(0, 13, -8.6f), new Vector3(26.4f, 18.4f, .5f), MeterGlass, .3f);
        var zero = Group(body, "Zero adjuster", new Vector3(0, 1.75f, -10.6f));
        zero.localRotation = Quaternion.Euler(-90, 0, 0);
        Cylinder(zero, "Adjuster head", Vector3.zero, 2.2f, 1, Dark);
        Box(zero, "Adjuster slot", Vector3.up * .52f, new Vector3(1.6f, .12f, .35f), Wire);
        var needle = Group(body, "Needle pivot", new Vector3(0, 8, -7.8f));
        Rod(needle, "Needle", Vector3.zero, Vector3.up * 10.5f, .6f, Red);
        Rod(needle, "Counterweight", Vector3.zero, Vector3.down * 2.1f, .9f, Wire);
        Sphere(needle, "Needle axle", Vector3.zero, Vector3.one * 2, Dark);
        var plus = new Vector3(-13.5f, 3, -8.25f);
        var minus = new Vector3(13.5f, 3, -8.25f);
        EPost(body, plus, Red); EPost(body, minus, Dark);
        EText(body, symbol, new Vector3(0, 5, -8.2f), 32);
        if (symbol == "G") EText(body, "divisions", new Vector3(0, 3.8f, -7.45f), 9);
        return (body, needle, body.localPosition + plus, body.localPosition + minus);
    }

    Transform EResistor(string name, Vector3 position, int value)
    {
        var resistor = Group(root, name, position);
        // Carbon-film resistor: bulged end caps, a slimmer waist and painted colour bands.
        var body = new[] { new Vector2(.45f, -9), new Vector2(2.2f, -8.6f), new Vector2(2.75f, -7.2f), new Vector2(2.7f, -4.8f),
            new Vector2(2.35f, -3.6f), new Vector2(2.35f, 3.6f), new Vector2(2.7f, 4.8f), new Vector2(2.75f, 7.2f), new Vector2(2.2f, 8.6f), new Vector2(.45f, 9) };
        Lathe(resistor, "Resistor body", Vector3.zero, body, new Color32(215, 193, 149, 255), 32).localRotation = Quaternion.Euler(0, 0, 90);
        var bands = new[] { value == 2 ? Red : value == 3 ? new Color32(230, 126, 34, 255) : Yellow, Black, Black, Gold };
        float[] at = { -6, -2.2f, 1.4f, 6 };
        for (int i = 0; i < bands.Length; i++)
        {
            float radius = Mathf.Abs(at[i]) > 4.5f ? 2.82f : 2.42f;
            Cylinder(resistor, "Resistor band " + i, new Vector3(at[i], 0, 0), radius * 2, 1.1f, bands[i]).localRotation = Quaternion.Euler(0, 0, 90);
        }
        Rod(resistor, "Left lead", Vector3.left * 15, Vector3.left * 9, .9f, Steel);
        Rod(resistor, "Right lead", Vector3.right * 9, Vector3.right * 15, .9f, Steel);
        EText(resistor, value + " ohm", new Vector3(0, -3, -6), 22).localRotation = Quaternion.Euler(90, 0, 0);
        return resistor;
    }

    void EPost(Transform parent, Vector3 position, Color32 color)
    {
        Cylinder(parent, "Terminal base " + position, position, 3.3f, 2, Dark);
        Cylinder(parent, "Insulated terminal collar", position + Vector3.up * 1.23f, 3.8f, 1.6f, color);
        Cylinder(parent, "Terminal conductor", position + Vector3.up * 2.12f, 1.85f, .6f, Brass);
        terminals.Add(root.InverseTransformPoint(parent.TransformPoint(position)));
    }

    Transform EText(Transform parent, string value, Vector3 position, float fontSize)
    {
        var text = new GameObject(value).AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false); text.transform.localPosition = position;
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value; text.fontSize = fontSize; text.color = Dark;
        text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(32, 7);
        text.ForceMeshUpdate();
        return text.transform;
    }

    /// Height of a lead's centre line when it lies on the insulated bench (surface at 2.4 mm, cable radius 0.62 mm).
    const float Bench = 3.05f;
    // Terminal bases (root-local) and how many plugs are already stacked on each.
    readonly List<Vector3> terminals = new List<Vector3>();
    readonly Dictionary<int, int> stacked = new Dictionary<int, int>();
    // 4 mm stackable plug shroud (radius, height) with two grip rings.
    static readonly Vector2[] PlugShroud = { new(0, 0), new(1.15f, 0), new(1.3f, .3f), new(1.3f, 1), new(1.45f, 1.2f), new(1.3f, 1.4f),
        new(1.3f, 2.1f), new(1.45f, 2.3f), new(1.3f, 2.5f), new(1.3f, 4.8f), new(1.1f, 5.4f), new(0, 5.6f) };

    /// Flexible lead between two points through bench waypoints. An end on a terminal gets a plug pushed onto it; the cable
    /// leaves the plug top and drapes to the bench. Returns the current path from the first point to the last.
    List<Vector3> ELead(string name, Color32 color, params Vector3[] points)
    {
        var lead = Group(root, name, Vector3.zero);
        var head = Plug(lead, points[0], points[1], color);
        var tail = Plug(lead, points[points.Length - 1], points[points.Length - 2], color);
        var route = new List<Vector3> { head != null ? head[head.Count - 1] : points[0] };
        for (int i = 1; i < points.Length - 1; i++) route.Add(points[i]);
        route.Add(tail != null ? tail[tail.Count - 1] : points[points.Length - 1]);
        var path = new List<Vector3>();
        if (head != null) path.AddRange(head.Take(head.Count - 1));
        path.AddRange(ApparatusMeshes.SmoothPath(route, 4.5f));
        if (tail != null) { tail.Reverse(); path.AddRange(tail.Skip(1)); }
        for (int i = path.Count - 1; i > 0; i--)
            if (Vector3.Distance(path[i], path[i - 1]) < .05f) path.RemoveAt(i);
        Part(lead, "Insulated cable", Vector3.zero, ApparatusMeshes.Tube("Cable " + name, path, .62f, 10), color);
        foreach (bool end in new[] { false, true })
        {
            if ((end ? tail : head) != null) continue;
            var tip = end ? points[points.Length - 1] : points[0];
            var toward = end ? points[points.Length - 2] : points[1];
            // Bare end (resistor lead or rail): moulded plug in line with the cable.
            Rod(lead, "Strain relief", tip, Vector3.MoveTowards(tip, toward, 3.2f), 2.1f, color);
            Rod(lead, "Plug grip ring", Vector3.MoveTowards(tip, toward, 1.6f), Vector3.MoveTowards(tip, toward, 2.1f), 2.4f, color);
            Rod(lead, "Brass plug contact", tip + Vector3.down * .2f, Vector3.MoveTowards(tip, toward, .4f) + Vector3.down * .2f, 1.1f, Brass);
        }
        path.Insert(0, points[0]);
        path.Add(points[points.Length - 1]);
        return path;
    }

    /// Plug pushed onto the terminal at <paramref name="end"/> (stacked on any plug already there): a brass contact shows the
    /// joint, then the shroud, and a strain relief leaving the top towards the next point. Returns the cable from the strain
    /// relief to where it lands on the bench (or at the next point's height); null when the end is not on a terminal.
    List<Vector3> Plug(Transform lead, Vector3 end, Vector3 toward, Color32 color)
    {
        int index = terminals.FindIndex(t => new Vector2(t.x - end.x, t.z - end.z).sqrMagnitude < .25f && Mathf.Abs(t.y - end.y) < 3);
        if (index < 0) return null;
        var post = terminals[index];
        stacked.TryGetValue(index, out int below);
        stacked[index] = below + 1;
        const float contact = .7f, shroud = 5.6f;
        var seat = post + Vector3.up * (2.42f + below * (contact + shroud));
        Cylinder(lead, "Plug contact", seat + Vector3.up * contact / 2, 1.3f, contact, Brass);
        Lathe(lead, "Plug shroud", seat + Vector3.up * contact, PlugShroud, color, 16);
        var flat = new Vector3(toward.x - post.x, 0, toward.z - post.z);
        var direction = flat.sqrMagnitude > .01f ? flat.normalized : Vector3.back;
        var exit = (direction * .87f + Vector3.down * .5f).normalized; // 30 degrees below horizontal
        var relief = seat + Vector3.up * (contact + shroud - 1) + direction * .8f;
        Rod(lead, "Strain relief", relief, relief + exit * 2.2f, 1.5f, color);
        bool onTerminal = terminals.Any(t => new Vector2(t.x - toward.x, t.z - toward.z).sqrMagnitude < .25f && Mathf.Abs(t.y - toward.y) < 3);
        var landing = new Vector3(post.x, onTerminal ? Bench : toward.y, post.z) + direction * Mathf.Min(9, flat.magnitude * .45f);
        Vector3 p0 = relief + exit * 2.2f, p1 = p0 + exit * 3, p2 = landing - direction * 4;
        var cable = new List<Vector3>();
        for (int i = 0; i <= 8; i++)
        {
            float u = i / 8f, v = 1 - u;
            cable.Add(v * v * v * p0 + 3 * v * v * u * p1 + 3 * v * u * u * p2 + u * u * u * landing);
        }
        return cable;
    }

    /// Moving-coil pointer: follows the reading like a lightly under-damped spring (damping ratio 0.65, about 7% overshoot,
    /// settled within 0.7 s), so it swings and settles instead of tracking the reading exactly.
    static float EPointer(Func<float, float> reading, float time)
    {
        const float step = 1 / 240f, omega = 9, zeta = .65f;
        float x = 0, v = 0;
        for (float s = 0; s < time; s += step)
        {
            v += (omega * omega * (reading(s) - x) - 2 * zeta * omega * v) * step;
            x += v * step;
        }
        return x;
    }

    static void ECloseKey(Transform blade, float closed) => blade.localRotation = Quaternion.Euler(0, 0, 38 * (1 - closed));
    static void ENeedle(Transform needle, float fraction) => needle.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(65, -65, Mathf.Clamp(fraction, 0, 1.04f)));
    static float EProgress(float time, float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

    static void EFlow(Transform marker, Vector3[] path, float time, float start, float end)
    {
        marker.localScale = Vector3.one * (time >= start ? 2.2f : .001f);
        float length = 0;
        for (int i = 1; i < path.Length; i++) length += Vector3.Distance(path[i - 1], path[i]);
        float remaining = length * EProgress(time, start, end);
        for (int i = 1; i < path.Length; i++)
        {
            float segment = Vector3.Distance(path[i - 1], path[i]);
            if (remaining <= segment) { marker.localPosition = Vector3.Lerp(path[i - 1], path[i], segment > .0001f ? remaining / segment : 0); return; }
            remaining -= segment;
        }
        marker.localPosition = path[path.Length - 1];
    }

    static Vector3 EFieldPoint(float t, float reach)
    {
        float u = 1 - t;
        return u * u * u * new Vector3(30, 4, 0) + 3 * u * u * t * new Vector3(90, 4, reach)
            + 3 * u * t * t * new Vector3(-90, 4, reach) + t * t * t * new Vector3(-30, 4, 0);
    }
}
