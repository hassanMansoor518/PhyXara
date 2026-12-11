using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Physically based finishes for the procedural apparatus. A colour picks the finish:
// metals are metallic and brushed, glass and water are clear and glossy, wood and paper are textured,
// dark parts get a cast/moulded texture, and saturated colours read as painted or moulded plastic.
public static class ApparatusMaterials
{
    const string Textures = "Assets/Experiments/Class10/Surface Textures/";
    const string WoodGrain = "Assets/Experiments/Models/WoodGrain.png";

    static readonly Color32[] Steels = { new Color32(177, 193, 210, 255) };
    static readonly Color32[] Brasses = { new Color32(228, 174, 73, 255), new Color32(238, 176, 69, 255) };
    static readonly Color32[] Alloys = { new Color32(181, 160, 140, 255), new Color32(112, 119, 113, 255), new Color32(150, 156, 160, 255) };
    // wood colour in the builders -> tint over the oak photo (white keeps the photo's light oak)
    static readonly Dictionary<Color32, Color> Woods = new()
    {
        [new Color32(172, 104, 62, 255)] = Color.white,
        [new Color32(137, 90, 53, 255)] = new Color(.74f, .68f, .62f), // light dark oak (model 4)
    };
    static readonly Color32[] Coppers = { new Color32(184, 115, 76, 255) };
    static readonly Color32[] Corks = { new Color32(190, 140, 96, 255) };
    static readonly Color32[] Ices = { new Color32(222, 238, 248, 170) };
    static readonly Color32[] Papers = { new Color32(235, 241, 245, 255), new Color32(235, 243, 246, 255), new Color32(224, 229, 218, 255) };

    public enum Finish { Alloy, BrushedSteel, Brass, Glass, Liquid, Wood, Paper, Cast, Rubber, Paint, Flame, Copper, Ice }

    public static Finish Classify(Color32 c)
    {
        if (Steels.Contains(c)) return Finish.BrushedSteel;
        if (Brasses.Contains(c)) return Finish.Brass;
        if (Alloys.Contains(c)) return Finish.Alloy;
        if (Woods.ContainsKey(c)) return Finish.Wood;
        if (Coppers.Contains(c)) return Finish.Copper;
        if (Corks.Contains(c)) return Finish.Rubber; // matte, finely pitted cork
        if (Ices.Contains(c)) return Finish.Ice;
        if (Papers.Contains(c)) return Finish.Paper;
        if (c.a < 255 && c.r > c.b + 80) return Finish.Flame;
        if (c.a < 255) return c.a <= 100 && c.b > c.r + 60 && c.g < 200 ? Finish.Liquid : Finish.Glass;
        float luminance = .2126f * c.r + .7152f * c.g + .0722f * c.b;
        if (luminance < 45 && Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b) < 12) return Finish.Rubber;
        if (luminance < 80) return Finish.Cast;
        return Finish.Paint;
    }

    /// Returns a cached material factory that writes materials into <paramref name="folder"/>.
    public static Func<Color32, Material> Factory(string folder, string prefix = "")
    {
        var cache = new Dictionary<Color32, Material>();
        return color =>
        {
            if (cache.TryGetValue(color, out var cached)) return cached;
            var material = Create(folder, prefix, color, Classify(color));
            cache.Add(color, material);
            return material;
        };
    }

    public static Material Create(string folder, string prefix, Color32 color, Finish finish)
    {
        EnsureNormalMap();
        string path = $"{folder}/{prefix}{ColorUtility.ToHtmlStringRGBA(color)}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!lit) throw new InvalidOperationException("URP Lit shader is missing.");
        bool created = !material;
        if (created) material = new Material(lit);
        else if (material.shader != lit) material.shader = lit;
        material.name = System.IO.Path.GetFileNameWithoutExtension(path);
        Reset(material);
        material.color = color;
        switch (finish)
        {
            case Finish.BrushedSteel:
                material.SetTexture("_BaseMap", Texture("Brushed alloy"));
                material.color = new Color32(206, 212, 220, 255);
                // Fine, shallow machining lines and a slightly rougher lobe: one broad highlight instead of hard streaks.
                Detail(material, "Brushed normal", .16f, MetalMask(.92f), .62f);
                material.SetTextureScale("_BaseMap", new Vector2(1, 2.5f));
                break;
            case Finish.Alloy:
                material.SetTexture("_BaseMap", Texture("Brushed alloy"));
                Detail(material, "Brushed normal", .25f, MetalMask(.85f), .55f);
                material.SetTextureScale("_BaseMap", new Vector2(1, 2.5f));
                break;
            case Finish.Brass:
                material.SetTexture("_BaseMap", Texture("Brushed alloy"));
                material.color = new Color32(232, 184, 92, 255);
                Detail(material, "Brushed normal", .2f, MetalMask(1), .76f);
                break;
            case Finish.Copper:
                // Lab copper (hypsometer, calorimeter): warm, polished but softly worn.
                material.SetTexture("_BaseMap", Texture("Brushed alloy"));
                material.color = new Color32(246, 172, 130, 255);
                Detail(material, "Brushed normal", .2f, MetalMask(.9f), .82f);
                break;
            case Finish.Ice:
                // Frosty, nearly opaque cubes; back faces culled so each cube reads as a solid block.
                Transparent(material, .8f, CullMode.Back, true);
                material.SetFloat("_Smoothness", .9f); material.SetFloat("_Metallic", 0);
                Detail(material, "Glass ripple normal", .6f);
                break;
            case Finish.Glass:
                Transparent(material, color.a < 255 ? Mathf.Min(color.a, (byte)120) / 255f : .32f, CullMode.Back, true); // front faces only: URP does not flip back-face normals, so they would mirror the room
                material.SetFloat("_Smoothness", .96f); material.SetFloat("_Metallic", 0);
                material.SetFloat("_SpecularHighlights", 1); material.SetFloat("_EnvironmentReflections", 1);
                Detail(material, "Glass ripple normal", .12f); // faint draw waviness catches highlights like real glass
                break;
            case Finish.Liquid:
                Transparent(material, Mathf.Max(color.a, (byte)180) / 255f, CullMode.Back, true); // book water reads as clear vivid blue
                material.SetFloat("_Smoothness", .9f); material.SetFloat("_Metallic", 0);
                Detail(material, "Glass ripple normal", .3f);
                break;
            case Finish.Wood:
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WoodGrain));
                material.color = Woods[color]; // the grain photo carries its own colour; the tint only darkens it
                Detail(material, "Wood grain normal", .55f, VarnishMask(), .42f); // varnished, slightly uneven sheen
                material.SetTextureScale("_BaseMap", Vector2.one * .5f); // one grain tile per 200 mm, so boards do not repeat
                break;
            case Finish.Paper:
                material.SetTexture("_BaseMap", Texture("Paper fibre"));
                Detail(material, "Paper fibre normal", .3f);
                material.SetFloat("_Smoothness", .16f);
                break;
            case Finish.Cast:
                material.SetTexture("_BaseMap", Texture("Cast instrument finish"));
                NormalMap(material, .45f);
                material.SetFloat("_Smoothness", .42f);
                break;
            case Finish.Rubber:
                Detail(material, "Rubber grain normal", .45f);
                material.SetFloat("_Smoothness", .08f); // matte: no sheen on feet, plugs' grips or cork
                material.SetTextureScale("_BaseMap", Vector2.one * 6);
                break;
            case Finish.Paint:
                // Glossy enamel / moulded plastic: fine orange-peel texture and a gently uneven gloss.
                Detail(material, "Orange peel normal", .16f, PaintMask(), .72f);
                material.SetTextureScale("_BaseMap", Vector2.one * 3);
                break;
            case Finish.Flame:
                Transparent(material, .55f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", (Color)color * 2.2f);
                material.SetFloat("_Smoothness", .2f);
                break;
        }
        if (created) AssetDatabase.CreateAsset(material, path);
        EditorUtility.SetDirty(material);
        return material;
    }

    // shortcut: the older "Studio Reflection.exr" beside it is no longer referenced; delete it once nothing points at it.
    const string Studio = "Assets/Experiments/Classroom Reflection.exr";

    /// Gives the active scene fixed indoor surroundings to reflect: a pale classroom with broad ceiling panels, one
    /// window wall and a dark board behind. Glass and polished metal look flat without something to reflect, and the
    /// default skybox reflection is never baked in these scenes. Save the scene afterwards.
    public static void StudioReflections()
    {
        if (!System.IO.File.Exists(Studio))
        {
            // Latitude-longitude panorama (row 0 = straight down). Soft-edged light sources give metal one broad,
            // gentle highlight instead of hard studio streaks; the board and desk give it the contrast to read as metal.
            const int w = 512, h = 256;
            var pixels = new Color[w * h];
            static float Edge(float from, float to, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, v));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float lat = ((y + .5f) / h - .5f) * Mathf.PI, lon = ((x + .5f) / w * 2 - 1) * Mathf.PI, up = Mathf.Sin(lat);
                    var c = up >= 0 ? Color.Lerp(new Color(.74f, .73f, .7f), new Color(.92f, .92f, .9f), up) // painted walls to ceiling
                        : Color.Lerp(new Color(.4f, .37f, .33f), new Color(.2f, .18f, .16f), Mathf.SmoothStep(0, 1, -up / .35f)); // desk and floor
                    float panels = Edge(.62f, .8f, up) * Edge(.55f, .25f, Mathf.Abs(Mathf.Sin(lon * 1.5f)));
                    c = Color.Lerp(c, new Color(2.6f, 2.6f, 2.5f), panels); // broad ceiling light panels
                    float window = Edge(.32f, .2f, Mathf.Abs(lon - 1.25f)) * Edge(-.02f, .08f, lat) * Edge(.62f, .5f, lat);
                    c = Color.Lerp(c, new Color(1.9f, 1.95f, 2.05f), window); // daylight from one window wall
                    float board = Edge(.45f, .35f, Mathf.Abs(Mathf.Abs(lon) - Mathf.PI)) * Edge(.02f, .1f, lat) * Edge(.55f, .45f, lat);
                    c = Color.Lerp(c, new Color(.11f, .13f, .12f), board); // dark board behind the viewer
                    pixels[y * w + x] = c;
                }
            var panorama = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true);
            panorama.SetPixels(pixels);
            System.IO.File.WriteAllBytes(Studio, panorama.EncodeToEXR());
            UnityEngine.Object.DestroyImmediate(panorama);
            AssetDatabase.ImportAsset(Studio);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Studio);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.TextureCube;
            settings.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular; // blurred mips for rougher surfaces
            settings.mipmapEnabled = true;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = 128; // 128 px faces: blurred indoor surroundings need no more, and it keeps phone memory low
            importer.SaveAndReimport();
        }
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Studio);
        if (!cube) throw new InvalidOperationException("Studio reflection cubemap failed to import: " + Studio);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = cube;
        RenderSettings.reflectionIntensity = 1;
    }

    /// Shared lighting for the AR scenes, applied to the active scene: the indoor reflection above, a three-colour ambient
    /// (ceiling, walls, desk) as a soft fill that is computed on device without baked data, and one broad key light from
    /// above the viewer's shoulder. No extra lights or reflection probes, so the phone cost is unchanged.
    [MenuItem("PhyXara/Apply Classroom Lighting To Open Scene")]
    public static void ClassroomLighting()
    {
        StudioReflections();
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.5f, .51f, .53f);
        RenderSettings.ambientEquatorColor = new Color(.42f, .41f, .39f);
        RenderSettings.ambientGroundColor = new Color(.23f, .21f, .19f);
        RenderSettings.ambientIntensity = 1;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var key = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Apparatus Lighting")?.GetComponent<Light>();
        if (!key)
        {
            key = new GameObject("Apparatus Lighting").AddComponent<Light>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(key.gameObject, scene);
            key.type = LightType.Directional;
            key.shadows = LightShadows.None;
        }
        key.intensity = 1.05f;
        key.color = new Color(1, .97f, .93f); // warm-neutral indoor light
        key.transform.rotation = Quaternion.Euler(52, -30, 0); // high and to one side: meter faces lit, no glare straight back
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    }

    static void Reset(Material m)
    {
        m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetTexture("_MetallicGlossMap", null);
        m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_EMISSION"); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_SmoothnessTextureChannel", 0); m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        m.SetColor("_EmissionColor", Color.black);
        m.SetFloat("_Surface", 0); m.SetFloat("_ZWrite", 1); m.SetFloat("_Cull", (float)CullMode.Back);
        m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetFloat("_BlendModePreserveSpecular", 0);
        m.SetOverrideTag("RenderType", "Opaque");
        m.renderQueue = -1;
        m.SetFloat("_Metallic", 0);
        m.SetTextureScale("_BaseMap", Vector2.one);
    }

    /// Brushed, polished metal for hand-built models (e.g. the vernier caliper): brushed albedo, polishing-line
    /// normals and a gloss mask with fine scratches. UVs are expected at about one tile per 100 mm.
    public static void BrushedMetal(Material m, Color color, float metallic, float smoothness)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (m.shader != lit) m.shader = lit;
        Reset(m);
        m.color = color;
        m.SetTexture("_BaseMap", Texture("Brushed alloy"));
        Detail(m, "Brushed normal", .07f, MetalMask(metallic), smoothness);
        m.SetTextureScale("_BaseMap", new Vector2(1, 7)); // fine, soft polishing lines along the part, not heavy streaks
        m.SetFloat("_SpecularHighlights", 1); m.SetFloat("_EnvironmentReflections", 1);
    }

    /// Adds a surface normal map and, optionally, a metallic/smoothness mask whose alpha varies the gloss.
    static void Detail(Material m, string normal, float strength, Texture2D mask = null, float smoothness = -1)
    {
        m.SetTexture("_BumpMap", Generated(normal));
        m.SetFloat("_BumpScale", strength);
        m.EnableKeyword("_NORMALMAP");
        if (!mask) return;
        m.SetTexture("_MetallicGlossMap", mask);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        // With a mask, URP reads metallic from R and multiplies the mask alpha by _Smoothness.
        m.SetFloat("_Smoothness", smoothness);
    }

    // ---------- Procedural surface detail ----------
    // Tileable textures are baked once into the Surface Textures folder and reused by every model.

    const int DetailSize = 512;

    static Texture2D Generated(string name)
    {
        string path = Textures + name + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing) return existing;
        float[] height; int width, rows;
        switch (name)
        {
            case "Brushed normal":
            {
                height = Luminance("Brushed alloy", out width, out rows);
                // Fine directional polishing lines along U on top of the brushed albedo.
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < width; x++)
                    height[y * width + x] = height[y * width + x] * .35f + .65f * Noise(x / (float)width * 2, y / (float)rows * 512, 2, 512, 11);
                break;
            }
            case "Wood grain normal": height = Luminance(WoodGrain, out width, out rows, true); break;
            case "Paper fibre normal": height = Luminance("Paper fibre", out width, out rows); break;
            case "Rubber grain normal": height = Field(out width, out rows, (u, v) => Fbm(u, v, 48, 3, 21) * .6f + Fbm(u, v, 160, 2, 22) * .4f); break;
            case "Orange peel normal": height = Field(out width, out rows, (u, v) => Fbm(u, v, 14, 3, 31)); break;
            case "Glass ripple normal": height = Field(out width, out rows, (u, v) => Fbm(u, v, 3, 2, 41)); break;
            default: throw new ArgumentOutOfRangeException(nameof(name), name);
        }
        return Save(path, NormalsFromHeight(height, width, rows), width, rows, true);
    }

    /// Metal mask: constant metallic in R; alpha is gloss with polishing streaks, faint smudges and fine scratches.
    static Texture2D MetalMask(float metallic)
    {
        string path = Textures + "Metal mask " + Mathf.RoundToInt(metallic * 100) + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing) return existing;
        int n = DetailSize;
        var gloss = Field(out _, out _, (u, v) =>
            .84f + .1f * Noise(u * 4, v * 256, 4, 256, 51) + .06f * Fbm(u, v, 5, 3, 52) - .12f * Mathf.Clamp01(Fbm(u, v, 3, 2, 53) * 2 - 1.1f));
        var random = new System.Random(54);
        for (int s = 0; s < 70; s++)
        {
            // Short, mostly horizontal hairline scratches that dull the gloss a little.
            float x = random.Next(n), y = random.Next(n), length = 15 + random.Next(110);
            float angle = (float)(random.NextDouble() - .5) * .6f + (random.Next(5) == 0 ? Mathf.PI / 2 : 0);
            for (float t = 0; t < length; t += .5f)
            {
                int px = ((int)(x + Mathf.Cos(angle) * t) % n + n) % n, py = ((int)(y + Mathf.Sin(angle) * t) % n + n) % n;
                gloss[py * n + px] *= .9f;
            }
        }
        var pixels = gloss.Select(a => new Color(metallic, 0, 0, Mathf.Clamp01(a))).ToArray();
        return Save(path, pixels, n, n, false);
    }

    /// Varnish mask: non-metallic, with broad worn patches where the varnish is duller.
    static Texture2D VarnishMask() => Mask("Varnish mask", (u, v) => .7f + .3f * Fbm(u, v, 4, 3, 61));

    /// Paint mask: non-metallic, gloss gently uneven with a sprinkle of dust specks.
    static Texture2D PaintMask() => Mask("Paint mask", (u, v) =>
        .88f + .12f * Fbm(u, v, 6, 3, 71) - (Hash((int)(u * 384), (int)(v * 384), 72) > .996f ? .35f : 0));

    static Texture2D Mask(string name, Func<float, float, float> gloss)
    {
        string path = Textures + name + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing) return existing;
        var values = Field(out int w, out int h, gloss);
        return Save(path, values.Select(a => new Color(0, 0, 0, Mathf.Clamp01(a))).ToArray(), w, h, false);
    }

    static float[] Field(out int width, out int rows, Func<float, float, float> f)
    {
        width = rows = DetailSize;
        var values = new float[DetailSize * DetailSize];
        for (int y = 0; y < DetailSize; y++)
        for (int x = 0; x < DetailSize; x++)
            values[y * DetailSize + x] = f(x / (float)DetailSize, y / (float)DetailSize);
        return values;
    }

    static float[] Luminance(string textureName, out int width, out int rows, bool fullPath = false)
    {
        string path = fullPath ? textureName : Textures + textureName + ".png";
        var image = new Texture2D(2, 2);
        if (!image.LoadImage(System.IO.File.ReadAllBytes(path))) throw new InvalidOperationException("Unreadable texture: " + path);
        width = image.width; rows = image.height;
        var values = image.GetPixels().Select(c => c.grayscale).ToArray();
        UnityEngine.Object.DestroyImmediate(image);
        return values;
    }

    /// Wrapping central differences, auto-scaled so the steepest slope is about 30°; _BumpScale then sets strength.
    /// Kept gentle: real polished or painted surfaces only scatter highlights slightly.
    static Color[] NormalsFromHeight(float[] h, int w, int rows)
    {
        var dx = new float[h.Length]; var dy = new float[h.Length];
        float max = 1e-6f;
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * w + x;
            dx[i] = h[y * w + (x + 1) % w] - h[y * w + (x - 1 + w) % w];
            dy[i] = h[(y + 1) % rows * w + x] - h[(y - 1 + rows) % rows * w + x];
            max = Mathf.Max(max, Mathf.Abs(dx[i]), Mathf.Abs(dy[i]));
        }
        float gain = .6f / max;
        var pixels = new Color[h.Length];
        for (int i = 0; i < h.Length; i++)
        {
            var n = new Vector3(-dx[i] * gain, -dy[i] * gain, 1).normalized;
            pixels[i] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
        }
        return pixels;
    }

    static Texture2D Save(string path, Color[] pixels, int width, int rows, bool normalMap)
    {
        var texture = new Texture2D(width, rows, TextureFormat.RGBA32, false, true);
        texture.SetPixels(pixels);
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.alphaSource = normalMap ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 4;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Tileable value noise: lattice coordinates wrap at the given periods so every texture repeats seamlessly.
    static float Noise(float x, float y, int periodX, int periodY, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float Corner(int ix, int iy) => Hash(((ix % periodX) + periodX) % periodX, ((iy % periodY) + periodY) % periodY, seed);
        return Mathf.Lerp(Mathf.Lerp(Corner(x0, y0), Corner(x0 + 1, y0), fx), Mathf.Lerp(Corner(x0, y0 + 1), Corner(x0 + 1, y0 + 1), fx), fy);
    }

    static float Fbm(float u, float v, int frequency, int octaves, int seed)
    {
        float sum = 0, amplitude = 1, total = 0;
        for (int o = 0; o < octaves; o++, frequency *= 2, amplitude *= .5f)
        {
            sum += amplitude * Noise(u * frequency, v * frequency, frequency, frequency, seed + o * 101);
            total += amplitude;
        }
        return sum / total;
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 73856093 ^ y * 19349663 ^ seed * 83492791;
            h = (h << 13) ^ h;
            return ((h * (h * h * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f;
        }
    }

    // clear: alpha fades only the body colour, so reflections and highlights stay full strength (URP "preserve specular")
    static void Transparent(Material m, float alpha, CullMode cull = CullMode.Off, bool clear = false)
    {
        var c = m.color; c.a = alpha; m.color = c;
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", 0);
        m.SetFloat("_BlendModePreserveSpecular", clear ? 1 : 0);
        m.SetFloat("_SrcBlend", (float)(clear ? BlendMode.One : BlendMode.SrcAlpha));
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        if (clear) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetFloat("_ZWrite", 0);
        m.SetFloat("_Cull", (float)cull);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static void NormalMap(Material m, float strength)
    {
        m.SetTexture("_BumpMap", Texture("Cast instrument normal"));
        m.SetFloat("_BumpScale", strength);
        m.EnableKeyword("_NORMALMAP");
    }

    static Texture2D Texture(string name)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".png");
        if (!texture) throw new InvalidOperationException("Missing surface texture: " + name);
        return texture;
    }

    static void EnsureNormalMap()
    {
        if (AssetImporter.GetAtPath(Textures + "Cast instrument normal.png") is TextureImporter normal && normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
    }

    /// Saves every generated mesh under <paramref name="model"/> into one container asset, keeping shared meshes shared.
    /// Existing sub-assets are updated in place by name so other scenes that reference them stay valid.
    public static void SaveMeshes(Transform model, string containerPath)
    {
        var meshes = new List<Mesh>();
        var filters = model.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.sharedMesh && !f.GetComponent<TMP_Text>() && !AssetDatabase.Contains(f.sharedMesh)).ToArray();
        foreach (var filter in filters)
            if (!meshes.Contains(filter.sharedMesh)) meshes.Add(filter.sharedMesh);
        if (meshes.Count == 0) return;
        var names = new HashSet<string>();
        foreach (var mesh in meshes)
        {
            string original = mesh.name;
            for (int i = 2; !names.Add(mesh.name); i++) mesh.name = original + " " + i;
        }
        var existing = AssetDatabase.LoadAllAssetsAtPath(containerPath).OfType<Mesh>().ToDictionary(m => m.name);
        var replacement = new Dictionary<Mesh, Mesh>();
        foreach (var mesh in meshes)
        {
            if (existing.TryGetValue(mesh.name, out var saved))
            {
                string name = mesh.name;
                EditorUtility.CopySerialized(mesh, saved);
                saved.name = name;
                replacement[mesh] = saved;
                existing.Remove(name);
            }
            else if (!AssetDatabase.LoadMainAssetAtPath(containerPath))
                AssetDatabase.CreateAsset(mesh, containerPath);
            else AssetDatabase.AddObjectToAsset(mesh, containerPath);
        }
        foreach (var filter in filters)
            if (replacement.TryGetValue(filter.sharedMesh, out var saved)) filter.sharedMesh = saved;
        foreach (var mesh in replacement.Keys) UnityEngine.Object.DestroyImmediate(mesh);
        // Leftover meshes from an older layout of this model are no longer referenced by the new build.
        var main = AssetDatabase.LoadMainAssetAtPath(containerPath);
        foreach (var stale in existing.Values)
            if (stale != main) UnityEngine.Object.DestroyImmediate(stale, true);
        AssetDatabase.SaveAssets();
    }
}
