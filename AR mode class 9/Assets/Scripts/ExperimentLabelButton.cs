using System;
using System.Collections.Generic;
using System.Linq;
using PhyXara.Bridge;
using TMPro;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.Events;
using UnityEngine.UI;
using ImageTargetBehaviour = Vuforia.ImageTargetBehaviour;

/// Live AR controls, built at runtime in the safe area: Play/Stop/Replay, Voice, Details, then View in 3D, Quick check,
/// Try it yourself, Show labels and Reset view (bottom right, three to a row). One caption panel at the top, one card
/// above the toolbar (Details with Review a step, Quick check, Try it yourself or the 3D chooser), the scan frame while
/// searching, and the single Look here mark on the model.
[DefaultExecutionOrder(100)] // after the models' own LateUpdate pose, so the Look here mark sits on this frame's part
public sealed class ExperimentLabelButton : MonoBehaviour
{
    enum Card { None, Details, Quiz, Practice, Chooser }

    static readonly Color32 Idle = new Color32(24, 43, 58, 255), On = new Color32(0, 105, 99, 255);
    // Opaque: the project renders in Linear colour space, where uGUI blends alpha in linear light, so the old 92% panel
    // let far more of a bright page through than gamma maths predicted. Solid #0F1C26 keeps white text at 17:1.
    static readonly Color32 Backing = new Color32(15, 28, 38, 255);
    // Disabled controls keep a solid, darker fill with mid-grey text (#8C97A1 on #12202B, about 5.5:1), never a ghost.
    static readonly Color32 DisabledText = new Color32(140, 151, 161, 255);
    const float Margin = 36, Gap = 18, ButtonWidth = 315, ButtonHeight = 132, Pad = 32, PerRow = 3, QuizLook = 2.5f;
    const string VoiceOnText = "Voice on", VoiceOffText = "Voice off", Accent = "#9FD3FF";
    const string PracticeTask = "Add one weight. Let the spring settle. Add one more and compare how far the pointer moves.";

    readonly List<ExperimentTapAnimation> models = new List<ExperimentTapAnimation>();
    readonly List<GameObject> pages = new List<GameObject>();
    readonly Dictionary<Button, TextMeshProUGUI> buttonText = new Dictionary<Button, TextMeshProUGUI>();
    readonly Dictionary<ExperimentTapAnimation, int> lastStep = new Dictionary<ExperimentTapAnimation, int>();
    readonly HashSet<ExperimentTapAnimation> noPractice = new HashSet<ExperimentTapAnimation>();
    readonly List<Button> chips = new List<Button>(), cardButtons = new List<Button>();
    readonly List<RectTransform> cardRows = new List<RectTransform>();
    readonly UnityAction[] cardActions = new UnityAction[8];
    readonly LookHereSchedule look = new LookHereSchedule();
    readonly ScanHelp scan = new ScanHelp();
    readonly QuickCheckState quiz = new QuickCheckState();
    ExperimentTapAnimation activeModel, owner, stopped, pinned, lookModel, lastFound;
    Button button, reset, primary, voice, details, answer, close, quick, practice, view3D;
    Button[] flow;
    TextMeshProUGUI caption, primaryText, voiceText, answerText, captionText, detailsText, reviewText, sectionsText, cardText, cardNote;
    RectTransform toolbar, captionPanel, detailsPanel, cardPanel, chipRow, scanFrame;
    Image reviewImage;
    CanvasGroup frameGroup;
    ScrollRect scroll;
    Canvas canvas;
    NarrationPlayer narration;
    LookHereOverlay overlay;
    Transform lookPart;
    RNBridge bridge;
    HookePracticeRig rig;
    HookePractice practiceState;
    Sprite surface;
    RectTransform safeAreaRoot;
    Rect lastSafeArea;
    Vector2Int lastScreenSize;
    Card card;
    bool answerShown, layoutDirty = true, glyphs, lookFree, previews;
    string captionSpoken = "", detailsSpoken = "", cardSpoken = "";
    float lastScale, densityOverride; // densityOverride: px per dp for screenshot harnesses (batchmode reports no Screen.dpi)
    int reviewStep;
    (ExperimentTapAnimation, int, int, bool, bool, Card, string) captionKey;

    void Awake()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
            models.AddRange(root.GetComponentsInChildren<ExperimentTapAnimation>(true));
        foreach (var model in models)
        {
            var page = model.GetComponentInParent<ImageTargetBehaviour>(true);
            if (page) pages.Add(page.gameObject); // active pages = the AR session is scanning
        }
        narration = gameObject.AddComponent<NarrationPlayer>();
        bridge = FindAnyObjectByType<RNBridge>(FindObjectsInactive.Include);
        previews = bridge && bridge.Previews.Any();

        var canvasObject = new GameObject("Experiment Controls", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = .5f;

        surface = RoundedSurface();
        overlay = new LookHereOverlay((RectTransform)canvas.transform, surface); // before the safe area: every panel draws over it
        safeAreaRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRoot.SetParent(canvas.transform, false);
        scanFrame = ScanFrame();
        float textScale = Application.isMobilePlatform ? Mathf.Clamp(AccessibilitySettings.fontScale, 1, 1.5f) : 1;

        captionPanel = Panel("Narration Caption");
        captionPanel.anchorMin = new Vector2(0, 1);
        captionPanel.anchorMax = Vector2.one;
        captionPanel.pivot = new Vector2(.5f, 1);
        captionPanel.sizeDelta = new Vector2(-2 * Margin, 0);
        var stack = captionPanel.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.padding = new RectOffset((int)Pad, (int)Pad, 24, 24);
        stack.childControlHeight = stack.childControlWidth = true;
        stack.childForceExpandHeight = false;
        captionPanel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        captionText = Label(captionPanel, 46 * textScale, TextAlignmentOptions.Left);

        toolbar = new GameObject("Model Actions", typeof(RectTransform)).GetComponent<RectTransform>();
        toolbar.SetParent(safeAreaRoot, false);
        toolbar.anchorMin = Vector2.zero;
        toolbar.anchorMax = Vector2.right;
        toolbar.pivot = Vector2.one;
        toolbar.offsetMin = new Vector2(Margin, Margin);
        toolbar.offsetMax = new Vector2(-Margin, Margin);
        primary = MakeButton("Play", toolbar, out primaryText);
        voice = MakeButton(VoiceOnText, toolbar, out voiceText);
        details = MakeButton("Details", toolbar, out _);
        view3D = MakeButton("View in 3D", toolbar, out _);
        quick = MakeButton("Quick check", toolbar, out _);
        practice = MakeButton("Try it yourself", toolbar, out _);
        button = MakeButton("Show labels", toolbar, out caption);
        reset = MakeButton("Reset view", toolbar, out _);
        // Play keeps the corner with Voice and Details beside it; the rest wrap into the row above.
        flow = new[] { primary, voice, details, view3D, quick, practice, button, reset };
        primary.onClick.AddListener(PlayOrStop);
        voice.onClick.AddListener(ToggleVoice);
        details.onClick.AddListener(() => { if (card == Card.Details) CloseCard(); else OpenDetails(); });
        view3D.onClick.AddListener(ViewIn3D);
        quick.onClick.AddListener(() => { if (card == Card.Quiz) CloseCard(); else OpenQuiz(); });
        practice.onClick.AddListener(() => { if (card == Card.Practice) CloseCard(); else StartPractice(); });
        button.onClick.AddListener(ToggleLabels);
        reset.onClick.AddListener(() => { if (activeModel) activeModel.ResetView(); });
        var font = voiceText.font;
        glyphs = font && font.HasCharacters("\U0001F50A\U0001F507", out uint[] _, true, true); // speaker icons only if the font can draw them

        BuildDetails(textScale);
        BuildCard(textScale);

        if (!UnityEngine.EventSystems.EventSystem.current)
        {
            var events = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
        CreateAccessibility();
        ApplySafeArea();
        RefreshState();
    }

    void BuildDetails(float textScale)
    {
        detailsPanel = Panel("Details");
        detailsPanel.anchorMin = Vector2.zero;
        detailsPanel.anchorMax = Vector2.right;
        detailsPanel.pivot = new Vector2(.5f, 0);
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image)).GetComponent<RectTransform>();
        viewport.SetParent(detailsPanel, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.GetComponent<Image>().color = Color.clear; // catches drags between lines
        var content = Stack("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1);
        content.sizeDelta = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        detailsText = Label(content, 40 * textScale, TextAlignmentOptions.TopLeft);
        // Review a step: one chip per cue, then that step's still and its one or two sentences.
        chipRow = Row(content);
        for (int i = 0; i < 6; i++)
        {
            int step = i;
            var chip = MakeButton("Step " + (i + 1), chipRow, out var label);
            label.fontSizeMax = 34;
            chip.onClick.AddListener(() => ShowStep(step));
            chips.Add(chip);
        }
        reviewImage = new GameObject("Step Still", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
        reviewImage.rectTransform.SetParent(content, false);
        reviewImage.preserveAspect = true;
        reviewImage.raycastTarget = false;
        reviewImage.GetComponent<LayoutElement>().preferredHeight = 340;
        reviewText = Label(content, 40 * textScale, TextAlignmentOptions.TopLeft);
        sectionsText = Label(content, 40 * textScale, TextAlignmentOptions.TopLeft);
        scroll = detailsPanel.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;
        answer = MakeButton("Show answer", detailsPanel, out answerText);
        close = MakeButton("Close", detailsPanel, out _);
        answer.onClick.AddListener(() => { answerShown = !answerShown; ShowDetailsText(); });
        close.onClick.AddListener(CloseCard);
        detailsPanel.gameObject.SetActive(false);
    }

    /// One card for Quick check, Try it yourself and the 3D chooser: text, up to four rows of two buttons, and a note
    /// that can sit between rows.
    void BuildCard(float textScale)
    {
        cardPanel = Panel("Study Card");
        cardPanel.anchorMin = Vector2.zero;
        cardPanel.anchorMax = Vector2.right;
        cardPanel.pivot = new Vector2(.5f, 0);
        cardPanel.sizeDelta = new Vector2(-2 * Margin, 0);
        var layout = cardPanel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset((int)Pad, (int)Pad, (int)Pad, (int)Pad);
        layout.spacing = Gap;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        cardPanel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        cardText = Label(cardPanel, 40 * textScale, TextAlignmentOptions.TopLeft);
        for (int r = 0; r < 4; r++)
        {
            cardRows.Add(Row(cardPanel));
            for (int i = 0; i < 2; i++)
            {
                int index = cardButtons.Count;
                var control = MakeButton("Card action", cardRows[r], out _);
                control.onClick.AddListener(() => cardActions[index]?.Invoke());
                cardButtons.Add(control);
            }
        }
        cardNote = Label(cardPanel, 38 * textScale, TextAlignmentOptions.TopLeft);
        cardPanel.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        ExperimentTapAnimation.RunStarted += OnRunStarted;
        ExperimentTapAnimation.RunEnded += OnRunEnded;
        ExperimentTapAnimation.CueStarted += OnCue;
    }

    void OnDisable()
    {
        ExperimentTapAnimation.RunStarted -= OnRunStarted;
        ExperimentTapAnimation.RunEnded -= OnRunEnded;
        ExperimentTapAnimation.CueStarted -= OnCue;
    }

    RectTransform Panel(string title)
    {
        var panel = new GameObject(title, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        panel.SetParent(safeAreaRoot, false);
        var image = panel.GetComponent<Image>();
        image.sprite = surface;
        image.type = Image.Type.Sliced;
        image.color = Backing; // also keeps taps, drags and pinches on the panel from reaching the model behind it
        return panel;
    }

    static RectTransform Stack(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 24;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    static RectTransform Row(Transform parent)
    {
        var rect = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Gap;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    static TextMeshProUGUI Label(Transform parent, float size, TextAlignmentOptions alignment)
    {
        var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(parent, false);
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    Button MakeButton(string title, Transform parent, out TextMeshProUGUI text)
    {
        var control = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)).GetComponent<Button>();
        var rect = (RectTransform)control.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
        rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        var element = control.GetComponent<LayoutElement>(); // used when the button sits in a card row
        element.flexibleWidth = 1;
        element.preferredHeight = ButtonHeight;
        var image = control.GetComponent<Image>();
        image.sprite = surface;
        image.type = Image.Type.Sliced;
        control.targetGraphic = image;
        var colors = control.colors;
        colors.highlightedColor = new Color(.93f, .97f, 1);
        colors.pressedColor = new Color(.77f, .85f, .91f);
        colors.disabledColor = new Color(.75f, .75f, .75f, 1); // solid and darker; the label also turns grey
        control.colors = colors;
        image.color = Idle;
        text = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(16, 8);
        text.rectTransform.offsetMax = new Vector2(-16, -8);
        text.text = title;
        text.enableAutoSizing = true; // three to a row on narrow phones: long labels shrink a little instead of clipping
        text.fontSizeMin = 26;
        text.fontSizeMax = 42;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        buttonText[control] = text;
        return control;
    }

    /// Corner brackets that show where the diagram should sit while the camera searches. Never a touch target.
    RectTransform ScanFrame()
    {
        var frame = new GameObject("Scan Frame", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        frame.SetParent(safeAreaRoot, false);
        frame.anchorMin = frame.anchorMax = new Vector2(.5f, 0);
        frameGroup = frame.GetComponent<CanvasGroup>();
        frameGroup.blocksRaycasts = frameGroup.interactable = false;
        frameGroup.alpha = 0;
        for (int corner = 0; corner < 4; corner++)
            for (int bar = 0; bar < 2; bar++)
            {
                var image = new GameObject("Bracket", typeof(RectTransform), typeof(Image), typeof(Outline)).GetComponent<Image>();
                image.raycastTarget = false;
                var outline = image.GetComponent<Outline>(); // dark edge: the white bracket reads on a white page too
                outline.effectColor = new Color(0, 0, 0, .7f);
                outline.effectDistance = new Vector2(3, -3);
                var r = image.rectTransform;
                r.SetParent(frame, false);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(corner & 1, corner >> 1);
                r.sizeDelta = bar == 0 ? new Vector2(110, 10) : new Vector2(10, 110);
            }
        return frame;
    }

    static Sprite RoundedSurface()
    {
        const int size = 64, radius = 24;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));
                float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
                byte alpha = (byte)(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
            SpriteMeshType.FullRect, Vector4.one * radius);
    }

    void OnDestroy()
    {
        if (card == Card.Practice && pinned) pinned.Practising = false;
        if (hierarchy != null)
        {
            AssistiveSupport.screenReaderStatusChanged -= OnScreenReader;
            if (AssistiveSupport.activeHierarchy == hierarchy) AssistiveSupport.activeHierarchy = null;
        }
        overlay?.Destroy();
        if (!surface) return;
        if (Application.isPlaying)
        {
            Destroy(surface.texture);
            Destroy(surface);
        }
        else
        {
            DestroyImmediate(surface.texture);
            DestroyImmediate(surface);
        }
    }

    void Update()
    {
        if (lastSafeArea != Screen.safeArea || lastScreenSize != new Vector2Int(Screen.width, Screen.height))
            ApplySafeArea();
        RefreshState();
    }

    void LateUpdate()
    {
        // Look here: one mark, only on the owner while it is in view (silently nothing if the part is missing).
        float alpha = 0;
        if (canvas.enabled && lookModel && lookModel == owner && lookPart && owner.IsReady && owner.IsTracked && card != Card.Practice)
            alpha = lookFree ? look.Alpha(0, Time.unscaledTime) : look.Alpha(owner.Run, owner.Elapsed);
        if (alpha > 0) overlay.Draw(lookPart, look.Label, alpha, ExperimentTapAnimation.ActiveCamera(), canvas, CaptionBottom());
        else overlay.Hide();
        bool searching = canvas.enabled && !scan.Found && !(owner && owner.IsReady);
        frameGroup.alpha = Mathf.MoveTowards(frameGroup.alpha, searching ? 1 : 0, Time.unscaledDeltaTime / .3f);
    }

    float CaptionBottom()
    {
        captionPanel.GetWorldCorners(corners);
        return canvas.transform.InverseTransformPoint(corners[0]).y;
    }

    void RefreshState()
    {
        bool scanning = false;
        foreach (var page in pages)
            if (page && page.activeInHierarchy) { scanning = true; break; }
        if (!scanning)
        {
            // Session closed (bridge stop, background, preview): leave nothing behind for the next visit.
            if (canvas.enabled)
            {
                CloseCard();
                owner = stopped = lastFound = null;
                scan.Reset();
                look.Clear();
                canvas.enabled = false;
                SyncAccessibility();
            }
            return;
        }
        if (!canvas.enabled) { canvas.enabled = true; layoutDirty = true; }

        bool seen = false;
        foreach (var model in models)
            if (model && model.isActiveAndEnabled)
            {
                narration.Prepare(model); // every model in view, so whichever one is tapped speaks its first line at once
                seen |= model.IsTracked;
            }
        scan.Update(seen, Time.unscaledTime);

        owner = ResolveOwner();
        bool ready = owner && owner.IsReady;
        if (ready && owner.IsTracked) lastFound = owner;
        if (card == Card.Practice) UpdatePractice();

        // Labels and Reset view keep their own rule (first model that can show labels), preferring the owner.
        activeModel = owner && owner.CanToggleLabels ? owner : null;
        if (!activeModel)
            foreach (var model in models)
                if (model && model.CanToggleLabels) { activeModel = model; break; }
        bool labelsOn = activeModel && activeModel.LabelsVisible;
        Show(button, activeModel);
        Show(reset, activeModel && activeModel.CanRotateView);
        button.image.color = labelsOn ? On : Idle;
        caption.text = labelsOn ? "Hide labels" : "Show labels";

        primaryText.text = !owner ? "Play" : owner.IsPlaying ? "Stop" : owner.Completed ? "Replay"
            : stopped == owner ? "Play\n<size=60%>Stopped</size>" : "Play";
        primary.interactable = owner && card != Card.Practice && (owner.IsPlaying || ready);
        bool voiceOn = NarrationPlayer.Voice;
        voiceText.text = voiceOn ? (glyphs ? "\U0001F50A " + VoiceOnText : VoiceOnText) : (glyphs ? "\U0001F507 " + VoiceOffText : VoiceOffText);
        voice.image.color = voiceOn ? On : Idle;
        details.interactable = owner && card != Card.Practice;
        details.image.color = card == Card.Details ? On : Idle;
        Show(quick, owner && owner.Completed && owner.Narration?.Quiz != null);
        quick.image.color = card == Card.Quiz ? On : Idle;
        Show(practice, owner && owner.referenceNumber == HookePracticeRig.Reference && !noPractice.Contains(owner));
        practice.interactable = card == Card.Practice || (ready && !owner.IsPlaying); // never while the demo runs
        practice.image.color = card == Card.Practice ? On : Idle;
        Show(view3D, previews && !ready && scan.OfferPreview);
        Show(detailsPanel, card == Card.Details);
        Show(cardPanel, card >= Card.Quiz);
        foreach (var pair in buttonText) pair.Value.color = pair.Key.interactable ? Color.white : (Color)DisabledText;

        var key = (owner, owner ? owner.Run : 0, owner ? owner.Step : -1, ready, owner && owner.isActiveAndEnabled, card, scan.Hint);
        if (!key.Equals(captionKey))
        {
            captionKey = key;
            captionText.text = CaptionText(ready);
            captionSpoken = Plain(captionText.text);
        }
        if (layoutDirty || lastScale != canvas.scaleFactor) Layout();
        SyncAccessibility();
    }

    /// The playing model owns the controls, then the model an open card belongs to (while it is ready, or while nothing
    /// else is), then the last owner while it is ready, then the ready model with the lowest reference. A lost owner is
    /// kept (not ready) so the caption can guide the student back.
    ExperimentTapAnimation ResolveOwner()
    {
        ExperimentTapAnimation lowest = null;
        foreach (var model in models)
        {
            if (!model) continue;
            if (model.IsPlaying) return model;
            if (model.IsReady && (!lowest || model.referenceNumber < lowest.referenceNumber)) lowest = model;
        }
        if (pinned)
        {
            if (pinned.IsReady || !lowest) return pinned;
            CloseCard(); // the student has moved to another diagram that is ready: it takes over, the old card closes
        }
        if (owner && owner.IsReady) return owner; // a second page coming into view does not take over
        return lowest ? lowest : owner;
    }

    string CaptionText(bool ready)
    {
        string hint = scan.Hint == null ? null : $"\n<color={Accent}>{scan.Hint}</color>";
        if (!owner) return "Point at an experiment diagram" + hint;
        string title = $"<size=40><b>{owner.Narration?.Title ?? owner.name}</b></size>";
        if (card == Card.Practice) return title + "\nTry it yourself";
        if ((owner.IsPlaying || owner.Completed) && owner.Step >= 0)
            return $"{title}\n<color={Accent}>Step {owner.Step + 1}/{owner.StepCount}</color>  {owner.StepCaption}";
        if (ready) return title + "\nTap Play or the model to start";
        if (owner.isActiveAndEnabled) return title; // still rising out of the page
        return title + (hint ?? (card != Card.None ? "\nPoint at the diagram to play" : "\nPoint back at the diagram"));
    }

    void OnRunStarted(ExperimentTapAnimation model)
    {
        // A deliberate start on another model takes the controls and closes its card; any start closes a quick check.
        if ((pinned && pinned != model) || card == Card.Quiz || card == Card.Chooser) CloseCard();
        owner = model;
        stopped = null;
        look.Clear();
        lookFree = false;
    }

    void OnRunEnded(ExperimentTapAnimation model)
    {
        if (!lookFree) look.Clear(); // Stop, loss and completion end the run's mark
    }

    void OnCue(ExperimentTapAnimation model, int step)
    {
        lastStep[model] = step;
        var cues = model.Narration?.Cues;
        if (cues == null || step >= cues.Length) return;
        var cue = cues[step];
        lookFree = false;
        if (cue.Focus == null) { look.Clear(); return; }
        float next = step + 1 < cues.Length ? cues[step + 1].Time : model.duration;
        look.Show(model.Run, cue.Focus, cue.FocusLabel, model.Elapsed, LookHereSchedule.HoldFor(cue, next));
        lookModel = model;
        lookPart = FocusPath.Find(model.transform, cue.Focus);
    }

    void PlayOrStop()
    {
        if (!owner) return;
        if (owner.IsPlaying) { owner.StopAnimation(); stopped = owner; }
        else if (owner.IsReady) owner.PlayAnimation();
    }

    void ToggleVoice()
    {
        NarrationPlayer.Voice = !NarrationPlayer.Voice;
        Announce(NarrationPlayer.Voice ? "Voice on" : "Voice off");
    }

    /// Closes whichever card is open. Leaving Try it yourself hands the model back to its own clip at the start pose.
    void CloseCard()
    {
        if (card == Card.Practice && pinned)
        {
            pinned.Practising = false;
            pinned.StopAnimation();
        }
        if (card == Card.Quiz && lookFree) look.Clear();
        card = Card.None;
        pinned = null;
        rig = null;
        practiceState = null;
    }

    // ---------------------------------------------------------------- Details and Review a step

    void OpenDetails()
    {
        if (!owner) return;
        CloseCard();
        pinned = owner;
        card = Card.Details;
        answerShown = false;
        int count = owner.Narration?.Cues.Length ?? 0;
        // Open at the step on screen, else the last step this model showed, else the first.
        int step = owner.Step >= 0 ? owner.Step : lastStep.TryGetValue(owner, out var seen) ? seen : 0;
        reviewStep = Mathf.Clamp(step, 0, Mathf.Max(0, count - 1));
        ShowDetailsText();
        scroll.verticalNormalizedPosition = 1;
        Announce("Details opened");
    }

    void ShowStep(int step)
    {
        reviewStep = step;
        ShowDetailsText();
        var cue = pinned ? pinned.Narration?.Cues[step] : null;
        Announce($"Step {step + 1}{(cue?.StepTitle != null ? ", " + cue.StepTitle : "")}");
    }

    void ShowDetailsText()
    {
        var record = pinned ? pinned.Narration : null;
        answerText.text = answerShown ? "Hide answer" : "Show answer";
        int count = record?.Cues.Length ?? 0;
        chipRow.gameObject.SetActive(count > 0);
        for (int i = 0; i < chips.Count; i++)
        {
            chips[i].gameObject.SetActive(i < count);
            if (i >= count) continue;
            buttonText[chips[i]].text = $"{i + 1}\n<size=75%>{record.Cues[i].StepTitle ?? "Step"}</size>";
            chips[i].image.color = i == reviewStep ? On : Idle;
        }
        if (record == null)
        {
            detailsText.text = detailsSpoken = pinned ? pinned.name : "";
            reviewText.text = sectionsText.text = "";
            reviewImage.gameObject.SetActive(false);
            return;
        }
        var cue = record.Cues[reviewStep];
        detailsText.text = $"<size=48><b>{record.Title}</b></size>\n\n<b>Review a step</b>";
        var still = Resources.Load<Sprite>($"StepStills/{record.Id}_{reviewStep + 1}");
        reviewImage.sprite = still;
        reviewImage.gameObject.SetActive(still);
        reviewText.text = $"<color={Accent}>Step {reviewStep + 1} of {count}: {cue.StepTitle ?? cue.Caption}</color>\n{cue.StepText ?? cue.Caption}";
        sectionsText.text = $"<b>What to watch</b>\n{record.Watch}\n\n<b>Why it happens</b>\n{record.Why}\n\n" +
            $"<b>Reading the result</b>\n{record.Reading}\n\n<b>Check</b>\n{record.Check}" +
            (answerShown ? $"\n<color={Accent}>{record.Answer}</color>" : "");
        detailsSpoken = Plain(detailsText.text + "\n" + reviewText.text + "\n" + sectionsText.text);
    }

    // ---------------------------------------------------------------- study card

    void ClearCardButtons()
    {
        foreach (var row in cardRows) row.gameObject.SetActive(false);
        foreach (var control in cardButtons) control.gameObject.SetActive(false);
    }

    void CardButton(int row, int column, string label, UnityAction action, bool on = false, bool enabled = true)
    {
        int index = row * 2 + column;
        var control = cardButtons[index];
        cardRows[row].gameObject.SetActive(true);
        control.gameObject.SetActive(true);
        buttonText[control].text = label;
        control.image.color = on ? On : Idle;
        control.interactable = enabled;
        cardActions[index] = action;
    }

    void SetCard(string text, string note, int noteAfterRows)
    {
        cardText.text = text;
        cardNote.text = note ?? "";
        cardNote.gameObject.SetActive(!string.IsNullOrEmpty(note));
        if (cardNote.transform.GetSiblingIndex() != 1 + noteAfterRows) cardNote.transform.SetSiblingIndex(1 + noteAfterRows);
        if (hierarchy != null) cardSpoken = Plain(string.IsNullOrEmpty(note) ? text : text + "\n" + note);
    }

    // ---------------------------------------------------------------- Quick check

    void OpenQuiz()
    {
        var question = owner ? owner.Narration?.Quiz : null;
        if (question == null) return;
        CloseCard();
        pinned = owner;
        card = Card.Quiz;
        quiz.Open(question);
        ShowQuiz();
        Announce("Quick check. " + question.Question);
    }

    void ShowQuiz()
    {
        var q = quiz.Quiz;
        ClearCardButtons();
        for (int i = 0; i < q.Options.Length; i++)
        {
            int option = i;
            string label = q.Options[i] + (!quiz.Answered ? "" : i == q.Correct ? "  (correct)" : i == quiz.Chosen ? "  (your answer)" : "");
            CardButton(i, 0, label, () => AnswerQuiz(option), quiz.Answered && i == q.Correct);
        }
        int actions = q.Options.Length;
        if (quiz.Answered) CardButton(actions, 0, "Try again", RetryQuiz);
        CardButton(actions, 1, "Close", CloseCard);
        SetCard($"<b>Quick check</b>\n{q.Question}", quiz.Feedback, actions);
    }

    void AnswerQuiz(int option)
    {
        if (!quiz.Answer(option)) return;
        ShowQuiz();
        Announce(quiz.Feedback);
        // Briefly outline the part the answer is about, if the model is in view; text only when it is lost.
        var q = quiz.Quiz;
        if (pinned && pinned.IsReady && q.Focus != null)
        {
            look.Show(0, q.Focus, q.FocusLabel, Time.unscaledTime, QuizLook);
            lookFree = true;
            lookModel = pinned;
            lookPart = FocusPath.Find(pinned.transform, q.Focus);
        }
    }

    void RetryQuiz()
    {
        quiz.Retry();
        if (lookFree) look.Clear();
        ShowQuiz();
        Announce("Try again. " + quiz.Quiz.Question);
    }

    // ---------------------------------------------------------------- Try it yourself (Hooke's law, ref 09)

    void StartPractice()
    {
        if (!owner || !owner.IsReady || owner.IsPlaying) return;
        var model = owner;
        var created = HookePracticeRig.Create(model);
        if (created == null) { noPractice.Add(model); return; } // model lacks the parts: the button goes away
        CloseCard();
        model.StopAnimation(); // a finished run's pose clears; practice starts from the unloaded spring
        pinned = model;
        card = Card.Practice;
        rig = created;
        practiceState = new HookePractice(rig.MaxWeights);
        model.Practising = true;
        rig.Apply(0, 0);
        ShowPractice();
        Announce("Try it yourself. " + PracticeTask);
    }

    void UpdatePractice()
    {
        if (!pinned || !pinned.IsReady) { CloseCard(); return; } // diagram lost: practice ends, the model resets
        practiceState.Tick(Time.deltaTime);
        rig.Apply(practiceState.Position, practiceState.Weights);
        ShowPractice();
    }

    void ShowPractice()
    {
        var state = practiceState;
        string reading = state.Settled
            ? $"Start mark: {rig.StartMarkMm / 10:0.00} cm   Extension: {(rig.StartMarkMm - rig.ReadingFor(state.Weights)) / 10:0.00} cm"
            : "The spring is still moving. Wait for it to settle.";
        ClearCardButtons();
        CardButton(0, 0, "Remove weight", () => { if (practiceState.Remove()) Announce(WeightsSpoken()); }, enabled: state.Weights > 0);
        CardButton(0, 1, "Add weight", () => { if (practiceState.Add()) Announce(WeightsSpoken()); }, enabled: state.Weights < state.MaxWeights);
        CardButton(1, 0, "Reset", () => { practiceState.Reset(); Announce("Reset. No weights added."); });
        CardButton(1, 1, "Exit", CloseCard);
        SetCard($"<b>Try it yourself</b>\n{PracticeTask}\n\n<b>{reading}</b>\nWeights added: {state.Weights} of {state.MaxWeights}", PracticeNote(), 2);
    }

    string WeightsSpoken() => $"{practiceState.Weights} of {practiceState.MaxWeights} weights added";

    string PracticeNote()
    {
        float scale = rig.Enlargement;
        if (scale <= 0) return null;
        return Mathf.Abs(scale - 1) < .1f
            ? "The spring and scale are drawn at real size, so these are the centimetres a real metre rule would show."
            : $"The pointer and scale are drawn {scale:0.#} times larger than real; the readings are real centimetres.";
    }

    // ---------------------------------------------------------------- View in 3D (scan help)

    /// The last diagram identified opens straight in the 3D preview when it has one; otherwise a short chooser of the
    /// models that do, so the offer is never a dead end. The switch goes through RNBridge's own open path.
    void ViewIn3D()
    {
        if (!bridge) return;
        string id = PageId(lastFound);
        CloseCard();
        if (id != null && bridge.HasPreview(id)) { bridge.OpenPreview(id); return; }
        card = Card.Chooser;
        ClearCardButtons();
        int row = 0;
        // shortcut: room for three preview models; the registry holds two (Vernier caliper, micrometer). Add rows if it grows.
        foreach (var entry in bridge.Previews.Take(cardRows.Count - 1))
        {
            string target = entry.experimentId;
            CardButton(row++, 0, PreviewTitle(target), () => { CloseCard(); bridge.OpenPreview(target); });
        }
        CardButton(row, 1, "Close", CloseCard);
        SetCard("<b>View in 3D</b>\nThe camera cannot find a diagram right now. Explore one of these models on screen instead; the back button brings you out.", null, row + 1);
        Announce("View in 3D. Choose a model.");
    }

    static string PageId(ExperimentTapAnimation model)
    {
        var page = model ? model.GetComponentInParent<ImageTargetBehaviour>(true) : null;
        return page ? VuforiaMobileSession.ExperimentId(page.TargetName) : null;
    }

    string PreviewTitle(string id)
    {
        foreach (var model in models)
            if (model && PageId(model) == id) return model.Narration?.Title ?? model.name;
        return id;
    }

    // ----------------------------------------------------------------

    static string Plain(string rich) =>
        rich.IndexOf('<') < 0 ? rich : System.Text.RegularExpressions.Regex.Replace(rich, "<[^>]+>", "");

    void ToggleLabels()
    {
        if (activeModel && activeModel.CanToggleLabels) activeModel.ToggleLabels();
        RefreshState();
    }

    void Show(Component part, bool visible)
    {
        if (part.gameObject.activeSelf == visible) return;
        part.gameObject.SetActive(visible);
        layoutDirty = true;
    }

    /// Controls flow right to left, three to a row (narrower on small canvases, never wider than 315 units), and wrap
    /// upwards. The height never drops below 48 dp (Android's minimum touch target) whatever the density and scale.
    void Layout()
    {
        layoutDirty = false;
        lastScale = canvas.scaleFactor;
        float density = densityOverride > 0 ? densityOverride : (Screen.dpi > 0 ? Screen.dpi : 160) / 160;
        float dp = density / Mathf.Max(.01f, canvas.scaleFactor); // canvas units per dp
        float width = toolbar.rect.width, x = 0, y = 0;
        var size = new Vector2(Mathf.Min(ButtonWidth, (width - Gap * (PerRow - 1)) / PerRow), Mathf.Max(ButtonHeight, 48 * dp));
        foreach (var control in flow)
        {
            if (!control.gameObject.activeSelf) continue;
            if (x > 0 && x + size.x > width + .5f) { x = 0; y += size.y + Gap; }
            var rect = (RectTransform)control.transform;
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(-x, y);
            x += size.x + Gap;
        }
        foreach (var control in chips.Concat(cardButtons)) control.GetComponent<LayoutElement>().preferredHeight = size.y;
        // The host app's round back button sits 16-60 dp below the top edge on the left; start the caption under it.
        float top = Mathf.Max(Margin, 68 * dp);
        captionPanel.anchoredPosition = new Vector2(0, -top);
        float bottom = Margin + y + size.y + Gap;
        float height = safeAreaRoot.rect.height;
        float room = height - bottom - top - captionPanel.rect.height - Gap;
        // Details stays under ~58% of the safe height so the model keeps the upper part of the screen.
        detailsPanel.offsetMin = new Vector2(Margin, bottom);
        detailsPanel.offsetMax = new Vector2(-Margin, bottom + Mathf.Clamp(Mathf.Min(room, height * .58f), size.y * 2 + Pad * 3, 980));
        cardPanel.anchoredPosition = new Vector2(0, bottom);
        foreach (var control in new[] { close, answer })
            ((RectTransform)control.transform).sizeDelta = new Vector2(ButtonWidth, size.y);
        ((RectTransform)close.transform).anchoredPosition = new Vector2(-Pad, Pad);
        ((RectTransform)answer.transform).anchoredPosition = new Vector2(-Pad - ButtonWidth - Gap, Pad);
        var viewport = scroll.viewport;
        viewport.offsetMin = new Vector2(Pad, size.y + Pad * 2);
        viewport.offsetMax = new Vector2(-Pad, -Pad);
        // Scan frame: a landscape page shape centred between the caption and the toolbar.
        float frameTop = height - top - captionPanel.rect.height - Gap, frameBottom = bottom + Gap;
        float frameHeight = Mathf.Max(0, Mathf.Min((safeAreaRoot.rect.width - 4 * Margin) * .75f, frameTop - frameBottom));
        scanFrame.sizeDelta = new Vector2(frameHeight / .75f, frameHeight);
        scanFrame.anchoredPosition = new Vector2(0, (frameTop + frameBottom) / 2);
        if (hierarchy != null) hierarchy.RefreshNodeFrames();
    }

    /// Unity embedded in the host app can report a safe area that is empty or does not fit its view, which squeezes every
    /// panel into a sliver (one letter per line). Clip it to the view and fall back to the full view when under half of it is left.
    public static Rect UsableSafeArea(Rect safe, Vector2 size)
    {
        var clipped = Rect.MinMaxRect(Mathf.Max(0, safe.xMin), Mathf.Max(0, safe.yMin), Mathf.Min(size.x, safe.xMax), Mathf.Min(size.y, safe.yMax));
        return clipped.width >= size.x * .5f && clipped.height >= size.y * .5f ? clipped : new Rect(Vector2.zero, size);
    }

    void ApplySafeArea()
    {
        lastSafeArea = Screen.safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        var size = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        var safe = UsableSafeArea(lastSafeArea, size);
        if (safe != lastSafeArea)
            Debug.LogWarning($"[ExperimentLabelButton] Ignoring unusable safe area {lastSafeArea} for screen {size}; using the full view.");
        safeAreaRoot.anchorMin = safe.min / size;
        safeAreaRoot.anchorMax = safe.max / size;
        safeAreaRoot.offsetMin = safeAreaRoot.offsetMax = Vector2.zero;
        layoutDirty = true;
    }

    // ---------------------------------------------------------------- screen reader (Unity mobile accessibility)

    AccessibilityHierarchy hierarchy;
    readonly List<(AccessibilityNode node, Component part, Func<string> label, Func<bool> enabled)> nodes =
        new List<(AccessibilityNode, Component, Func<string>, Func<bool>)>();

    // shortcut: built only on phones (TalkBack/VoiceOver); frames assume a top-left origin and need a TalkBack check on device.
    void CreateAccessibility()
    {
        if (!Application.isMobilePlatform) return;
        hierarchy = new AccessibilityHierarchy();
        Track(captionPanel, null, () => captionSpoken);
        Track(primary, () => owner && owner.IsPlaying ? "Stop" : owner && owner.Completed ? "Replay" : "Play");
        Track(voice, () => NarrationPlayer.Voice ? "Voice, on" : "Voice, off");
        foreach (var control in new[] { details, view3D, quick, practice, button, reset }) Track(control);
        Track(scroll.viewport, null, () => detailsSpoken);
        foreach (var chip in chips) Track(chip, () => "Review step " + Plain(buttonText[chip].text).Replace("\n", ", "));
        Track(answer);
        Track(close, () => "Close details");
        Track(cardText.rectTransform, null, () => cardSpoken);
        foreach (var control in cardButtons) Track(control);
        AssistiveSupport.screenReaderStatusChanged += OnScreenReader;
        OnScreenReader(AssistiveSupport.isScreenReaderEnabled);
    }

    void Track(Button control, Func<string> label = null) =>
        Track(control.transform, control, label ?? (() => Plain(buttonText[control].text)));

    void Track(Transform part, Button control, Func<string> label)
    {
        var node = hierarchy.AddNode(part.name, null);
        node.role = control ? AccessibilityRole.Button : AccessibilityRole.StaticText;
        var rect = (RectTransform)part;
        node.frameGetter = () => ScreenRect(rect);
        if (control)
            node.selected += () =>
            {
                if (!control.IsInteractable() || !control.gameObject.activeInHierarchy) return false;
                control.onClick.Invoke();
                return true;
            };
        nodes.Add((node, part, label, control ? () => control.interactable : (Func<bool>)(() => true)));
    }

    void OnScreenReader(bool enabled)
    {
        if (enabled) AssistiveSupport.activeHierarchy = hierarchy;
    }

    static readonly Vector3[] corners = new Vector3[4];

    static Rect ScreenRect(RectTransform rect)
    {
        rect.GetWorldCorners(corners); // overlay canvas: world space is screen pixels, origin bottom-left
        return Rect.MinMaxRect(corners[0].x, Screen.height - corners[2].y, corners[2].x, Screen.height - corners[0].y);
    }

    void SyncAccessibility()
    {
        if (hierarchy == null || !AssistiveSupport.isScreenReaderEnabled) return;
        bool changed = false;
        foreach (var (node, part, label, enabled) in nodes) changed |= Sync(node, part, label(), enabled());
        if (changed && AssistiveSupport.activeHierarchy == hierarchy)
        {
            hierarchy.RefreshNodeFrames();
            AssistiveSupport.notificationDispatcher.SendLayoutChanged(null);
        }
    }

    bool Sync(AccessibilityNode node, Component part, string label, bool enabled)
    {
        bool active = canvas.enabled && part.gameObject.activeInHierarchy;
        var state = enabled ? AccessibilityState.None : AccessibilityState.Disabled;
        bool changed = node.isActive != active;
        if (changed) node.isActive = active;
        if (node.label != label) node.label = label; // label and state changes are read on focus, not announced
        if (node.state != state) node.state = state;
        return changed;
    }

    // Only changes the learner makes are announced; timed captions and scan hints never are.
    void Announce(string message)
    {
        if (hierarchy != null && AssistiveSupport.isScreenReaderEnabled)
            AssistiveSupport.notificationDispatcher.SendAnnouncement(message);
    }
}
