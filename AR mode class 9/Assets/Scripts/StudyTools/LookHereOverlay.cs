using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Draws the single "Look here" mark over the camera view: a thin outline around a compact part, or a small arrow at the
/// middle of a slender one (a ray, a rod), plus a name tag so the focus never depends on colour. Recomputed from the
/// part's renderers every frame, so it stays on the part as the model moves, spins or animates. Lives under the
/// controls canvas, below the caption, cards and toolbar, which always draw over it.
public sealed class LookHereOverlay
{
    static readonly Color Core = new Color32(255, 213, 74, 255), Halo = new Color32(10, 18, 24, 200);
    const float Pad = 14, MinBox = 96, ArrowSize = 46, TagGap = 10;

    readonly RectTransform layer, box, arrow, tag;
    readonly CanvasGroup group;
    readonly TextMeshProUGUI tagText;
    readonly List<Renderer> renderers = new List<Renderer>();
    readonly Texture2D ringTexture, arrowTexture;
    Transform part;
    bool slender;

    public LookHereOverlay(RectTransform parent, Sprite pill)
    {
        layer = new GameObject("Look Here", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        layer.SetParent(parent, false);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        group = layer.GetComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false; // a mark, never a touch target over the model

        box = Graphic("Outline", Ring(out ringTexture), Image.Type.Sliced);
        arrow = Graphic("Pointer", Arrow(out arrowTexture), Image.Type.Simple);
        arrow.sizeDelta = Vector2.one * ArrowSize;
        tag = Graphic("Tag", pill, Image.Type.Sliced);
        tag.GetComponent<Image>().color = new Color32(15, 28, 38, 255);
        tag.pivot = new Vector2(.5f, 0);
        tagText = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        tagText.rectTransform.SetParent(tag, false);
        tagText.rectTransform.anchorMin = Vector2.zero;
        tagText.rectTransform.anchorMax = Vector2.one;
        tagText.rectTransform.offsetMin = tagText.rectTransform.offsetMax = Vector2.zero;
        tagText.fontSize = 34;
        tagText.fontStyle = FontStyles.Bold;
        tagText.color = Color.white;
        tagText.alignment = TextAlignmentOptions.Center;
        tagText.raycastTarget = false;
        Hide();
    }

    RectTransform Graphic(string name, Sprite sprite, Image.Type type)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(layer, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
        image.sprite = sprite;
        image.type = type;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    public void Hide()
    {
        part = null;
        layer.gameObject.SetActive(false);
    }

    /// Draws the mark for <paramref name="focus"/> at <paramref name="alpha"/>. False (and nothing drawn) when the part
    /// is not visible on screen this frame, e.g. a ray that has not appeared yet.
    public bool Draw(Transform focus, string label, float alpha, Camera camera, Canvas canvas, float topLimit)
    {
        if (focus != part) Track(focus);
        if (!part || !camera || alpha <= 0 || !ScreenBounds(camera, out var min, out var max)) { layer.gameObject.SetActive(false); return false; }
        var ui = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, min, ui, out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, max, ui, out var b);
        layer.gameObject.SetActive(true);
        group.alpha = alpha;
        tagText.text = label;
        tag.sizeDelta = new Vector2(tagText.GetPreferredValues(label).x + 40, 56);
        float top;
        if (slender)
        {
            var point = (a + b) * .5f;
            box.gameObject.SetActive(false);
            arrow.gameObject.SetActive(true);
            arrow.anchoredPosition = point + Vector2.up * (ArrowSize * .5f + 8); // tip just above the ray, never on it
            top = arrow.anchoredPosition.y + ArrowSize * .5f;
            tag.anchoredPosition = new Vector2(point.x, top + TagGap);
        }
        else
        {
            var size = Vector2.Max(b - a + Vector2.one * Pad * 2, Vector2.one * MinBox);
            box.gameObject.SetActive(true);
            arrow.gameObject.SetActive(false);
            box.anchoredPosition = (a + b) * .5f;
            box.sizeDelta = size;
            top = box.anchoredPosition.y + size.y * .5f;
            tag.anchoredPosition = new Vector2(box.anchoredPosition.x, top + TagGap);
        }
        // Under the caption the tag would be hidden: put it below the mark instead.
        if (top + TagGap + tag.sizeDelta.y > topLimit)
        {
            float bottom = slender ? (a.y + b.y) * .5f - 8 : box.anchoredPosition.y - box.sizeDelta.y * .5f;
            tag.anchoredPosition = new Vector2(tag.anchoredPosition.x, bottom - TagGap - tag.sizeDelta.y);
        }
        float halfWidth = layer.rect.width * .5f - tag.sizeDelta.x * .5f - 8;
        tag.anchoredPosition = new Vector2(Mathf.Clamp(tag.anchoredPosition.x, -halfWidth, halfWidth), tag.anchoredPosition.y);
        return true;
    }

    void Track(Transform focus)
    {
        part = focus;
        renderers.Clear();
        if (part)
            foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                if (!(r is ParticleSystemRenderer)) renderers.Add(r);
        slender = false;
        if (renderers.Count == 1 && !(renderers[0] is LineRenderer))
        {
            var s = Vector3.Scale(renderers[0].localBounds.size, renderers[0].transform.lossyScale);
            float big = Mathf.Max(s.x, s.y, s.z), small = Mathf.Min(s.x, s.y, s.z), mid = s.x + s.y + s.z - big - small;
            slender = big > 6 * Mathf.Max(mid, 1e-6f);
        }
        else if (renderers.Count == 1) slender = true;
    }

    static readonly Vector3[] corners = new Vector3[8];

    bool ScreenBounds(Camera camera, out Vector2 min, out Vector2 max)
    {
        min = Vector2.positiveInfinity;
        max = Vector2.negativeInfinity;
        bool any = false;
        foreach (var r in renderers)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r.bounds.size.sqrMagnitude < 1e-10f) continue; // scaled to nothing (an unhung weight, a ray not drawn yet)
            bool world = r is LineRenderer || r is TrailRenderer;
            var b = world ? r.bounds : r.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                corners[i] = world ? p : r.transform.TransformPoint(p);
            }
            for (int i = 0; i < 8; i++)
            {
                var s = camera.WorldToScreenPoint(corners[i]);
                if (s.z <= camera.nearClipPlane) continue;
                any = true;
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
        }
        // A part scaled to nothing (hidden ray, unloaded weight) has no visible extent.
        return any && (max - min).magnitude >= 3;
    }

    // Rounded outline, 64 px: dark halo / bright core / dark halo, so it reads on a white page and on a dark desk.
    static Sprite Ring(out Texture2D texture)
    {
        const int size = 64, radius = 20;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));
                float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
                float inside = radius - Mathf.Sqrt(dx * dx + dy * dy); // distance in from the outer edge
                pixels[y * size + x] = inside < 0 ? Color.clear : inside < 2.5f ? Halo : inside < 6 ? Core : inside < 8.5f ? Halo : Color.clear;
            }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 24);
    }

    // Downward triangle, apex at the bottom middle, with the same halo.
    static Sprite Arrow(out Texture2D texture)
    {
        const int size = 48;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                float edge = Mathf.Min((v - 2 * Mathf.Abs(u - .5f)) / Mathf.Sqrt(5), 1 - v) * size; // px in from the nearest edge
                pixels[y * size + x] = edge < 0 ? Color.clear : edge < 3 ? Halo : Core;
            }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100);
    }

    public void Destroy()
    {
        Object.Destroy(ringTexture);
        Object.Destroy(arrowTexture);
    }
}
