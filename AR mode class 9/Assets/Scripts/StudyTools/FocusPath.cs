using System.Collections.Generic;
using UnityEngine;

/// Finds a named part inside a model. "Ammeter/Needle pivot" = the shallowest "Ammeter" below the root, then the
/// shallowest "Needle pivot" below that; segments need not be direct children. Null when any segment is missing.
/// A segment with no exact match also matches the bake's de-duplicated names ("Dial face" -> "Dial face 1").
public static class FocusPath
{
    static readonly Queue<Transform> queue = new Queue<Transform>();

    public static Transform Find(Transform root, string path)
    {
        if (!root || string.IsNullOrEmpty(path)) return null;
        var at = root;
        foreach (var name in path.Split('/'))
            if (!(at = Shallowest(at, name, false) ?? Shallowest(at, name, true))) return null;
        return at;
    }

    static Transform Shallowest(Transform root, string name, bool numbered)
    {
        queue.Clear();
        foreach (Transform child in root) queue.Enqueue(child);
        while (queue.Count > 0)
        {
            var next = queue.Dequeue();
            if (numbered ? IsNumbered(next.name, name) : next.name == name) { queue.Clear(); return next; }
            foreach (Transform child in next) queue.Enqueue(child);
        }
        return null;
    }

    static bool IsNumbered(string candidate, string name)
    {
        if (candidate.Length <= name.Length + 1 || !candidate.StartsWith(name + " ")) return false;
        for (int i = name.Length + 1; i < candidate.Length; i++)
            if (!char.IsDigit(candidate[i])) return false;
        return true;
    }

    /// Full path below the root, for authoring dumps.
    public static string Of(Transform root, Transform part)
    {
        var names = new List<string>();
        for (var t = part; t && t != root; t = t.parent) names.Add(t.name);
        names.Reverse();
        return string.Join("/", names);
    }
}
