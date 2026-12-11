using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The micrometer (2), inclined plane (3) and principle of moments (7) are imported .glb/.fbx models. Their
/// embedded materials came in with invalid values (smoothness above 1, no metallic) and the models faced away from
/// the viewer, so the printed scales showed their blank backs and left/right were swapped against the book.
/// This turns each model once to face the reader like the book's drawing and gives every part a real finish,
/// keeping the printed textures (scales, rule markings, labels).
public static class ImportedModelFinish
{
    const string Folder = "Assets/Experiments/Models/Imported Finishes";
    const string Marker = "Book orientation";
    static readonly string[] Scenes = { "Assets/Scenes/SampleScene.unity", MobileARSetup.ScenePath };

    [MenuItem("PhyXara/Finish Imported Class 9 Models")]
    public static void Apply()
    {
        Directory.CreateDirectory(Folder);
        var cache = new Dictionary<string, Material>();
        foreach (var path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var taps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExperimentTapAnimation>(true))
                .Where(t => t.referenceNumber == 2 || t.referenceNumber == 3 || t.referenceNumber == 7).ToArray();
            foreach (var tap in taps)
            {
                FaceReader(tap.transform);
                foreach (var renderer in tap.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.GetComponent<TMPro.TMP_Text>()) continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (materials[i]) materials[i] = Finish(tap.referenceNumber, materials[i], cache);
                    renderer.sharedMaterials = materials;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
            Debug.Log($"IMPORTED_FINISH_OK: {taps.Length} imported models finished in {path}");
        }
        AssetDatabase.SaveAssets();
    }

    /// An earlier pass turned these models 180°, which mirrored their own labels against the book. Turn them back.
    static void UndoTurn(Transform model)
    {
        var marker = model.Find(Marker);
        if (!marker) return;
        UnityEngine.Object.DestroyImmediate(marker.gameObject);
        FaceReader(model);
        UnityEngine.Object.DestroyImmediate(model.Find(Marker).gameObject);
    }

    /// Turns the model 180° about the page normal around its own centre, once.
    static void FaceReader(Transform model)
    {
        if (model.Find(Marker)) return;
        var renderers = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.GetComponent<TMPro.TMP_Text>()).ToArray();
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        var parent = model.parent;
        var center = parent ? parent.InverseTransformPoint(bounds.center) : bounds.center;
        var turn = Quaternion.Euler(0, 180, 0);
        var offset = model.localPosition - center;
        offset.y = 0;
        var turned = turn * offset;
        model.localPosition = new Vector3(center.x + turned.x, model.localPosition.y, center.z + turned.z);
        model.localRotation = turn * model.localRotation;
        new GameObject(Marker).transform.SetParent(model, false);
    }

    static Material Finish(int model, Material source, Dictionary<string, Material> cache)
    {
        string key = model + "/" + source.name;
        if (cache.TryGetValue(key, out var done)) return done;
        var texture = MainTexture(source);
        string name = source.name.ToLowerInvariant();
        Material result;
        switch (model)
        {
            case 2: // micrometer: satin steel frame, polished anvil and spindle, chrome sleeve and thimble
                if (name.Contains("steel")) result = Metal(key, new Color(.88f, .89f, .91f), 1, .86f);
                else if (name.Contains("ratchet")) result = Metal(key, new Color(.72f, .74f, .77f), 1, .6f);
                else if (name.Contains("barrel")) result = Metal(key, new Color(.62f, .64f, .68f), 1, .62f, texture);
                else if (name.Contains("sleeve") || name.Contains("scale") || name.Contains("label"))
                    result = Metal(key, new Color(.86f, .87f, .89f), .9f, .55f, texture);
                else result = Metal(key, new Color(.80f, .81f, .83f), .95f, .62f, texture);
                break;
            case 3: // inclined plane: gun-metal angle iron with its printed scale, dark polished iron ball
                if (name == "steel") result = Metal(key, new Color(.40f, .42f, .45f), 1, .55f);
                else if (name == "iron") result = Metal(key, new Color(.30f, .31f, .33f), 1, .9f);
                else if (name == "scale") result = Printed(key, texture, new Color(.88f, .89f, .9f), .5f, .45f);
                else if (name == "red") result = Paint(key, new Color(.85f, .2f, .18f));
                else if (name == "arrow") result = Paint(key, new Color(.2f, .2f, .22f));
                else return Keep(key, source, cache);
                break;
            case 7: // moments: pink printed metre rule, dark cast-iron weights, painted labels and lines
                if (name == "m_ruler") result = Printed(key, texture, Color.white, 0, .35f);
                else if (name == "m_metal") result = Metal(key, new Color(.36f, .39f, .39f), .85f, .5f, texture);
                else if (name.StartsWith("m_")) result = Paint(key, BaseColor(source));
                else return Keep(key, source, cache);
                break;
            default: return Keep(key, source, cache);
        }
        cache[key] = result;
        return result;
    }

    static Material Keep(string key, Material source, Dictionary<string, Material> cache)
    {
        cache[key] = source;
        return source;
    }

    static Material Asset(string key)
    {
        string path = $"{Folder}/{key.Replace('/', ' ')}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!material)
        {
            material = new Material(lit);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = lit;
        return material;
    }

    static Material Metal(string key, Color color, float metallic, float smoothness, Texture texture = null)
    {
        var m = Asset(key);
        ApparatusMaterials.BrushedMetal(m, color, metallic, smoothness);
        if (texture) { m.SetTexture("_BaseMap", texture); m.SetTextureScale("_BaseMap", Vector2.one); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Printed(string key, Texture texture, Color color, float metallic, float smoothness)
    {
        var m = Asset(key);
        m.SetTexture("_BaseMap", texture);
        m.SetTextureScale("_BaseMap", Vector2.one);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Paint(string key, Color color)
    {
        var m = Asset(key);
        m.SetTexture("_BaseMap", null);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", 0);
        m.SetFloat("_Smoothness", .55f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture MainTexture(Material m)
    {
        foreach (var property in new[] { "_BaseMap", "baseColorTexture", "_MainTex" })
            if (m.HasProperty(property) && m.GetTexture(property)) return m.GetTexture(property);
        return null;
    }

    static Color BaseColor(Material m)
    {
        foreach (var property in new[] { "_BaseColor", "baseColorFactor", "_Color" })
            if (m.HasProperty(property)) return m.GetColor(property);
        return Color.gray;
    }
}
