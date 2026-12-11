using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Vuforia;
using PhyXara.Bridge;

public sealed class ExperimentTapAnimation : MonoBehaviour
{
    public int referenceNumber;
    public Animation animationPlayer;
    public MonoBehaviour driver;
    public TextMeshPro procedureLabel;
    public TextMeshPro[] labels;
    public Transform[] labelledParts;
    public LineRenderer[] leaderLines;
    public string[] procedureSteps;
    public float duration = 12;
    public bool IsPlaying { get; private set; }
    /// The run reached its end: final pose and takeaway stay up until Play, Stop or loss.
    public bool Completed { get; private set; }
    public float Elapsed { get; private set; }
    /// Current caption step (-1 when no run is showing), and a token that changes with every start, stop and end.
    public int Step => currentStep;
    public int Run { get; private set; }
    public NarrationCatalog.Record Narration => NarrationCatalog.Find(referenceNumber);
    public bool LabelsVisible { get; private set; }
    /// Try it yourself owns the model: Play, taps and bridge play requests are ignored until practice ends.
    public bool Practising { get; set; }
    public bool CanToggleLabels => ViewReady && labels != null && labels.Length > 2;
    public bool CanRotateView => ViewReady && revealRoot;
    /// Revealed and in view: Play may start a run.
    public bool IsReady => ViewReady;
    public bool IsTracked => !target || target.TargetStatus.Status == Status.TRACKED;
    bool ViewReady => isActiveAndEnabled && (!target || (!TrackingLost && revealElapsed >= RevealDuration));
    /// Really lost: not TRACKED for longer than the grace period. A shorter dropout keeps the model up in its last pose.
    public bool TrackingLost => !revealTracked && Time.unscaledTime - trackingLostAt >= TrackingLossGrace;

    /// Run lifecycle for narration and the AR controls. RunEnded fires for stop, completion and disable alike.
    public static event Action<ExperimentTapAnimation> RunStarted, RunEnded;
    public static event Action<ExperimentTapAnimation, int> CueStarted;
    static ExperimentTapAnimation running;
    static int runs;
    Func<string, bool> eventReached;

    ImageTargetBehaviour target;
    Vector2 pressStart, lastPointerPosition;
    Pointer capturedPointer;
    bool dragging;
    float pressTime;
    bool pressing;
    int currentStep = -1;
    Renderer[][] partRenderers;
    const float RevealDuration = 1.8f;
    const float TrackingLossGrace = .35f;
    const float LabelDuration = .5f;
    Transform revealRoot;
    BoxCollider viewBounds;
    Quaternion restRotation;
    Vector3 restPosition;
    bool revealTracked;
    float revealElapsed;
    // Book emergence: the model starts below the page and rises out of it. An invisible depth mask on the page
    // hides whatever is still "inside" the book, and a soft ring of light spreads where it comes through.
    Renderer pageMask;
    LineRenderer pageRing;
    float emergeDepth, footprint, ground, emerge = 1;
    const int RingSegments = 64;
    float trackingLostAt = float.NegativeInfinity;
    float labelProgress;
    Vector3[] labelPositions;
    // Upright staging: the apparatus stands on gravity and faces the viewer, whatever the page angle.
    Bounds localBounds;
    Vector3 smoothedUp = Vector3.zero;
    bool snapPose = true;
    const float PoseSmoothing = 10f;
    // After the rise the model can be spun 360 degrees with a finger. On a page held upright it floats just in front of
    // it (metres, page-scaled); on a page lying flat it stands planted on the paper with a soft contact shadow.
    const float HoverLift = .01f, HoverBob = .003f, HoverPeriod = 3.2f, HoverSettle = .9f, SpinDamping = 4f;
    float hoverTime, spin, spinVelocity, upright;
    Renderer contactShadow;
    const float ShadowAlpha = .42f;

    void Awake()
    {
        labelPositions = labels?.Select(label => label ? label.transform.localPosition : Vector3.zero).ToArray();
        target = GetComponentInParent<ImageTargetBehaviour>(true);
        if (referenceNumber >= 101 && referenceNumber <= 112)
        {
            viewBounds = GetComponent<BoxCollider>();
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }
        if (target)
        {
            // Moves along the page normal without changing the model's calibrated scale or pinch zoom.
            revealRoot = new GameObject("Image Reveal").transform;
            revealRoot.SetParent(transform.parent, false);
            transform.SetParent(revealRoot, false);
            localBounds = MeshBounds();
            CreatePageEffects();
            revealRoot.localPosition = Vector3.down * (ground + emergeDepth); // rest inside the book until the page is found
        }
        ResetLabels();
        // Narrated models caption on screen; a second, different 3D caption would compete with it.
        if (Narration != null && procedureLabel) procedureLabel.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (!target) target = GetComponentInParent<ImageTargetBehaviour>(true);
        if (target) target.OnTargetStatusChanged += TrackingChanged;
        SetRevealTracking(target && target.TargetStatus.Status == Status.TRACKED);
        SetCaption("Tap the model to start");
    }

    void OnDisable()
    {
        if (target) target.OnTargetStatusChanged -= TrackingChanged;
        SetRevealTracking(false);
        ResetLabels();
        ShowPageEffects(false, 1);
        if (contactShadow) contactShadow.enabled = false;
        StopAnimation();
    }

    void TrackingChanged(ObserverBehaviour observer, TargetStatus status)
    {
        // No stop here: a dropout shorter than the grace keeps playing; a real loss hides the model, and OnDisable stops it.
        SetRevealTracking(status.Status == Status.TRACKED);
    }

    void SetRevealTracking(bool tracked)
    {
        if (revealTracked != tracked)
        {
            revealTracked = tracked;
            if (!tracked) trackingLostAt = Time.unscaledTime;
            else if (Time.unscaledTime - trackingLostAt >= TrackingLossGrace)
            {
                revealElapsed = 0;
                if (revealRoot)
                {
                    emerge = 1;
                    hoverTime = 0;
                    spinVelocity = 0;
                    revealRoot.localScale = Vector3.one;
                    revealRoot.localPosition = Vector3.down * (ground + emergeDepth);
                    snapPose = true;
                    ShowPageEffects(true, 0);
                }
            }
        }
    }

    void AdvanceReveal(float deltaTime)
    {
        if (!revealRoot || !revealTracked || revealElapsed >= RevealDuration) return;
        // Cap the step so a hitch on the frame the page is found cannot jump the model halfway out.
        revealElapsed = Mathf.Clamp(revealElapsed + Mathf.Clamp(deltaTime, 0, 1 / 30f), 0, RevealDuration);
        float t = revealElapsed / RevealDuration;
        // Rise out of the page and come to rest flush on it: ease-out cubic, no overshoot above the paper.
        emerge = (1 - t) * (1 - t) * (1 - t);
        revealRoot.localScale = Vector3.one;
        revealRoot.localPosition = Vector3.down * (ground + emerge * emergeDepth);
        ShowPageEffects(revealElapsed < RevealDuration, t);
    }

    void CreatePageEffects()
    {
        // Model size in page space, measured before any reveal offset is applied.
        var bounds = new Bounds();
        bool first = true;
        float lowest = float.MaxValue;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer.GetComponent<TMP_Text>()) continue;
            bool solid = renderer is MeshRenderer && renderer.gameObject.activeInHierarchy;
            var b = renderer.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = target.transform.InverseTransformPoint(b.center + Vector3.Scale(b.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                if (first) { bounds = new Bounds(p, Vector3.zero); first = false; } else bounds.Encapsulate(p);
                if (solid) lowest = Mathf.Min(lowest, p.y);
            }
        }
        // Models authored with a gap under them are lowered onto the paper (never raised), so none hovers.
        ground = lowest == float.MaxValue ? 0 : Mathf.Max(0, lowest);
        emergeDepth = first ? .5f : Mathf.Max(bounds.max.y, .05f) * 1.05f + .02f;
        footprint = first ? .5f : Mathf.Max(.25f, Mathf.Max(bounds.extents.x, bounds.extents.z));

        var shader = Resources.Load<Shader>("PageDepthMask");
        if (shader)
        {
            var mask = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mask.name = "Page Reveal Mask";
            var collider = mask.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            mask.transform.SetParent(target.transform, false);
            mask.transform.localRotation = Quaternion.Euler(90, 0, 0); // lie in the page plane, facing up
            mask.transform.localPosition = new Vector3(bounds.center.x, 0, bounds.center.z);
            mask.transform.localScale = Vector3.one * Mathf.Max(3, footprint * 4);
            pageMask = mask.GetComponent<Renderer>();
            pageMask.sharedMaterial = new Material(shader) { name = "Page Reveal Mask" };
            pageMask.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pageMask.receiveShadows = false;
            pageMask.enabled = false;
        }

        var ring = new GameObject("Page Reveal Ring");
        ring.transform.SetParent(target.transform, false);
        ring.transform.localPosition = new Vector3(bounds.center.x, .002f, bounds.center.z);
        pageRing = ring.AddComponent<LineRenderer>();
        pageRing.useWorldSpace = false;
        pageRing.loop = true;
        pageRing.positionCount = RingSegments;
        pageRing.alignment = LineAlignment.TransformZ;
        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        pageRing.numCapVertices = 2;
        pageRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pageRing.receiveShadows = false;
        var sprite = Shader.Find("Sprites/Default");
        if (sprite) pageRing.sharedMaterial = new Material(sprite) { name = "Page Reveal Ring" };
        pageRing.enabled = false;

        if (!sprite) return;
        var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        shadow.name = "Contact Shadow";
        var shadowCollider = shadow.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(shadowCollider); else DestroyImmediate(shadowCollider);
        shadow.transform.SetParent(target.transform, false);
        contactShadow = shadow.GetComponent<Renderer>();
        contactShadow.sharedMaterial = new Material(sprite) { name = "Contact Shadow", mainTexture = ShadowTexture(), renderQueue = 2990 };
        contactShadow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        contactShadow.receiveShadows = false;
        contactShadow.enabled = false;
    }

    static Texture2D shadowTexture;

    // Rounded-box falloff (superellipse): darkest across the footprint's middle, fading to nothing at the quad's edge.
    static Texture2D ShadowTexture()
    {
        if (shadowTexture) return shadowTexture;
        const int size = 64;
        shadowTexture = new Texture2D(size, size, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp, name = "Contact Shadow" };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x + .5f) / size * 2 - 1), v = Mathf.Abs((y + .5f) / size * 2 - 1);
                float d = Mathf.Pow(Mathf.Pow(u, 4) + Mathf.Pow(v, 4), .25f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1, d)))));
            }
        shadowTexture.SetPixels32(pixels);
        shadowTexture.Apply();
        return shadowTexture;
    }

    void ShowPageEffects(bool visible, float t)
    {
        if (pageMask) pageMask.enabled = visible;
        if (!pageRing) return;
        pageRing.enabled = visible;
        if (!visible) return;
        // The ring opens from the centre to just beyond the model's footprint, then fades as the model settles.
        float radius = footprint * Mathf.Lerp(.2f, 1.25f, 1 - (1 - t) * (1 - t));
        for (int i = 0; i < RingSegments; i++)
        {
            float a = i * Mathf.PI * 2 / RingSegments;
            pageRing.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0));
        }
        float alpha = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * .85f;
        var glow = new Color(.55f, .9f, 1f, alpha);
        pageRing.startColor = pageRing.endColor = glow;
        pageRing.widthMultiplier = .004f * Mathf.Lerp(1.6f, .6f, t);
    }

    /// Stands the apparatus upright on real gravity, facing the viewer. A page lying on a desk keeps the
    /// original pose; an upright page (a screen, a held book) no longer shows the model from above.
    void StageUpright(float deltaTime, Camera camera)
    {
        if (!revealRoot || !target || !camera) return;
        var page = target.transform;
        if (!TryWorldUp(camera.transform, out var up))
        {
            // No gravity sensor: page-anchored pose, as AdvanceReveal places it.
            snapPose = true;
            upright = 0;
            stagedPosition = Vector3.down * (ground + emerge * emergeDepth);
            stagedRotation = Quaternion.identity;
            ApplyPose(deltaTime, page);
            return;
        }
        float blend = snapPose ? 1 : 1 - Mathf.Exp(-PoseSmoothing * Mathf.Max(0, deltaTime));
        smoothedUp = snapPose || smoothedUp == Vector3.zero ? up : Vector3.Slerp(smoothedUp, up, blend).normalized;
        // Facing: the page's "top" direction when it lies flat, and "into the page" when it stands up.
        // The more upright the page, the more the model is brought in front of it and centred on it. A page lying
        // roughly flat (within ~37 degrees of level) keeps the model glued to the paper: base flush, no gravity wobble.
        upright = Mathf.InverseLerp(.8f, .2f, Mathf.Abs(Vector3.Dot(page.up, smoothedUp)));
        var standUp = Vector3.Slerp(page.up, smoothedUp, upright).normalized;
        var forward = Vector3.ProjectOnPlane(page.forward, standUp) + Vector3.ProjectOnPlane(-page.up, standUp);
        if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(camera.transform.forward, standUp);
        if (forward.sqrMagnitude < 1e-6f) return;
        var rotation = Quaternion.LookRotation(forward.normalized, standUp);
        var scale = transform.lossyScale;
        var size = Vector3.Scale(localBounds.size, scale);
        // Still-emerging models sit below the page along its normal (into the book), whatever its angle.
        float depth = Mathf.Lerp(emergeDepth * page.lossyScale.y, size.z + .01f, upright);
        var position = page.position - page.up * (emerge * depth + (1 - upright) * ground * page.lossyScale.y)
            + upright * (page.up * (size.z * .5f + .01f) - smoothedUp * (localBounds.center.y * scale.y));
        // Smooth in page space so tracking jitter and the reveal lift do not fight each other.
        var localPosition = page.InverseTransformPoint(position);
        var localRotation = Quaternion.Inverse(page.rotation) * rotation;
        if (snapPose) { stagedPosition = localPosition; stagedRotation = localRotation; snapPose = false; }
        else
        {
            stagedPosition = Vector3.Lerp(stagedPosition, localPosition, blend);
            stagedRotation = Quaternion.Slerp(stagedRotation, localRotation, blend);
        }
        ApplyPose(deltaTime, page);
    }

    /// Writes the staged pose plus the hover (upright pages only, once the rise is done) and the finger spin about the
    /// model's own centre, then lays the contact shadow under it.
    void ApplyPose(float deltaTime, Transform page)
    {
        deltaTime = Mathf.Max(0, deltaTime);
        if (revealElapsed >= RevealDuration) hoverTime += deltaTime;
        // Settle eases in from zero speed, and the bob starts at sin(0) = 0, so the rise hands over without a snap.
        // A flat page (upright = 0) gets none: the apparatus stays planted on the paper, still relative to the target.
        float settle = Mathf.SmoothStep(0, 1, hoverTime / HoverSettle);
        float hover = upright * settle * (HoverLift + HoverBob * Mathf.Sin(hoverTime * Mathf.PI * 2 / HoverPeriod))
            / Mathf.Max(.0001f, page.lossyScale.y);
        if (!dragging)
        {
            spin += spinVelocity * deltaTime;
            spinVelocity *= Mathf.Exp(-SpinDamping * deltaTime);
        }
        spin = Mathf.Repeat(spin, 360);
        var turn = Quaternion.AngleAxis(spin, Vector3.up);
        var pivot = transform.localPosition + transform.localRotation * Vector3.Scale(localBounds.center, transform.localScale);
        pivot.y = 0;
        revealRoot.SetLocalPositionAndRotation(
            stagedPosition + stagedRotation * (Vector3.up * hover + pivot - turn * pivot), stagedRotation * turn);
        PlaceContactShadow(page);
    }

    /// Soft shadow in the page plane under the footprint: follows placement and spin, grows in as the model rises,
    /// and is absent on an upright page (no known desk there). Hidden with the model on loss (OnDisable).
    void PlaceContactShadow(Transform page)
    {
        if (!contactShadow) return;
        float alpha = ShadowAlpha * (1 - emerge) * (1 - upright);
        contactShadow.enabled = alpha > .01f;
        if (!contactShadow.enabled) return;
        var foot = transform.TransformPoint(new Vector3(localBounds.center.x, localBounds.min.y, localBounds.center.z));
        var local = page.InverseTransformPoint(foot);
        local.y = .001f;
        var heading = page.InverseTransformDirection(transform.forward);
        heading.y = 0;
        var shadow = contactShadow.transform;
        shadow.localPosition = local;
        shadow.localRotation = Quaternion.LookRotation(heading.sqrMagnitude > 1e-8f ? heading : Vector3.forward) * Quaternion.Euler(90, 0, 0);
        var size = Vector3.Scale(localBounds.size, transform.lossyScale);
        shadow.localScale = new Vector3(size.x * 1.12f / Mathf.Max(1e-6f, page.lossyScale.x), size.z * 1.12f / Mathf.Max(1e-6f, page.lossyScale.z), 1);
        contactShadow.sharedMaterial.color = new Color(0, 0, 0, alpha);
    }

    Vector3 lowPassGravity, stagedPosition;
    Quaternion stagedRotation = Quaternion.identity;

    // World "up" from the device gravity sensor, expressed in Unity's camera frame.
    bool TryWorldUp(Transform camera, out Vector3 up)
    {
        up = Vector3.up;
        Vector3 g;
        if (GravitySensor.current != null)
        {
            if (!GravitySensor.current.enabled) InputSystem.EnableDevice(GravitySensor.current);
            g = GravitySensor.current.gravity.ReadValue();
        }
        else if (Accelerometer.current != null)
        {
            if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
            lowPassGravity = Vector3.Lerp(lowPassGravity, Accelerometer.current.acceleration.ReadValue(), .15f);
            g = lowPassGravity;
        }
        else return false;
        if (g.sqrMagnitude < .01f) return false;
        g.Normalize();
        // Device axes: x = screen right, y = screen up, z = out of the screen toward the user.
        var down = camera.right * g.x + camera.up * g.y - camera.forward * g.z;
        // Guard against a flipped z convention: people do not look up at a page from underneath.
        if (Vector3.Dot(-down, camera.forward) > .35f) down = camera.right * g.x + camera.up * g.y + camera.forward * g.z;
        up = -down.normalized;
        return true;
    }

    Bounds MeshBounds()
    {
        var bounds = new Bounds();
        bool first = true;
        foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.sharedMesh || filter.GetComponent<TMP_Text>()) continue;
            var b = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                p = transform.InverseTransformPoint(filter.transform.TransformPoint(p));
                if (first) { bounds = new Bounds(p, Vector3.zero); first = false; } else bounds.Encapsulate(p);
            }
        }
        return bounds;
    }

    public void ToggleLabels() => SetLabelsVisible(!LabelsVisible);

    public void SetLabelsVisible(bool visible)
    {
        if (visible == LabelsVisible || (visible && !CanToggleLabels)) return;
        LabelsVisible = visible;
        if (!visible)
        {
            if (labelProgress == 0) ResetLabels();
            return;
        }
        for (int i = 2; i < labels.Length; i++)
        {
            if (!labels[i]) continue;
            labels[i].gameObject.SetActive(true);
            labels[i].GetComponent<Renderer>().enabled = true;
            labels[i].ForceMeshUpdate();
        }
        foreach (var line in leaderLines)
            if (line) { line.gameObject.SetActive(true); line.enabled = true; }
    }

    void AdvanceLabels(float deltaTime)
    {
        float goal = LabelsVisible ? 1 : 0;
        if (labelProgress == goal) return;
        labelProgress = Mathf.MoveTowards(labelProgress, goal, Mathf.Max(0, deltaTime) / LabelDuration);
        if (labelProgress == 0) ResetLabels();
    }

    void ResetLabels()
    {
        LabelsVisible = false;
        labelProgress = 0;
        for (int i = 2; labels != null && i < labels.Length; i++)
        {
            if (!labels[i]) continue;
            labels[i].alpha = 0;
            if (labelledParts != null && i - 2 < labelledParts.Length && labelledParts[i - 2])
                labels[i].transform.position = labelledParts[i - 2].position;
            labels[i].gameObject.SetActive(false);
        }
        for (int i = 0; leaderLines != null && i < leaderLines.Length; i++)
        {
            if (!leaderLines[i]) continue;
            var point = labelledParts[i] ? labelledParts[i].position : transform.position;
            leaderLines[i].SetPosition(0, point);
            leaderLines[i].SetPosition(1, point);
            leaderLines[i].gameObject.SetActive(false);
        }
    }

    public void PlayAnimation()
    {
        if (Practising) return;
        // One run at a time: the previous model (or this one's previous run) ends before anything new starts.
        if (running && running != this) running.StopAnimation();
        StopAnimation();
        if (animationPlayer && animationPlayer.clip)
        {
            var state = animationPlayer[animationPlayer.clip.name];
            state.time = 0;
            state.wrapMode = WrapMode.ClampForever;
            animationPlayer.Play(animationPlayer.clip.name);
        }
        else if (driver is MomentsAnimation moments) moments.PlayAnimation();
        else if (driver is InclinedPlaneController plane) { plane.StopAnimation(); plane.PlayAnimation(); }
        else if (driver is MicrometerController micrometer) { micrometer.ResetDemo(); micrometer.PlayAnimation(); }
        else if (driver is IExperimentController controller) controller.PlayAnimation();
        else { Debug.LogError("No animation assigned to " + name, this); return; }
        IsPlaying = true;
        Elapsed = 0;
        currentStep = -1;
        Run = ++runs;
        running = this;
        RunStarted?.Invoke(this);
        UpdateCaption();
    }

    public void StopAnimation()
    {
        bool wasRunning = IsPlaying || Completed || currentStep >= 0;
        IsPlaying = false;
        Completed = false;
        pressing = false;
        dragging = false;
        capturedPointer = null;
        Elapsed = 0;
        currentStep = -1;
        if (animationPlayer && animationPlayer.clip)
        {
            animationPlayer.Stop();
            animationPlayer.clip.SampleAnimation(gameObject, 0);
        }
        StopDriver();
        SetCaption("Tap the model to start");
        if (running == this) running = null;
        if (!wasRunning) return;
        Run = ++runs;
        RunEnded?.Invoke(this);
    }

    void StopDriver()
    {
        if (driver is MomentsAnimation moments) moments.StopAnimation();
        else if (driver is InclinedPlaneController plane) plane.StopAnimation();
        else if (driver is IExperimentController controller) controller.StopAnimation();
    }

    void SetCaption(string value)
    {
        if (procedureLabel) procedureLabel.text = value;
    }

    /// Number of caption steps and the text of the current one: authored narration cues, else the procedure steps.
    public int StepCount => Narration?.Cues.Length ?? procedureSteps?.Length ?? 0;
    public string StepCaption => currentStep < 0 ? null : Narration?.Cues[currentStep].Caption ?? procedureSteps[currentStep];

    void UpdateCaption()
    {
        var cues = Narration?.Cues;
        int step;
        if (cues != null) step = NarrationSchedule.Next(currentStep, cues, Elapsed, eventReached ??= EventReached);
        else if (procedureSteps == null || procedureSteps.Length == 0) return;
        else step = Mathf.Min(procedureSteps.Length - 1, Mathf.FloorToInt(Elapsed / duration * procedureSteps.Length)); // older data: equal division
        if (step == currentStep || step < 0) return;
        currentStep = step;
        if (cues == null) SetCaption($"{step + 1}/{procedureSteps.Length}  {procedureSteps[step]}");
        CueStarted?.Invoke(this, step); // once per boundary: currentStep only moves forward within a run
    }

    /// Driver states that gate a cue, for motion whose timing is not fixed by a clip.
    bool EventReached(string name) => name switch
    {
        NarrationCatalog.VernierClamped => driver is VernierCaliperController caliper && caliper.Clamped,
        NarrationCatalog.PlaneFinished => driver is InclinedPlaneController plane && plane.Current == InclinedPlaneController.State.Finished,
        _ => false
    };

    void Update()
    {
        if (target && target.TargetStatus.Status != Status.TRACKED) return;
        if (revealRoot && revealElapsed < RevealDuration) return;
        Advance(Time.deltaTime);
        var pointer = capturedPointer ?? Pointer.current;
        if (pointer == null) return;
        if (Touchscreen.current != null && Touchscreen.current.touches.Count(t => t.press.isPressed) > 1)
        {
            pressing = false;
            dragging = false;
            capturedPointer = null;
            return;
        }
        var position = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            if (OverUI(position)) return;
            var camera = ActiveCamera();
            if (camera && Physics.Raycast(camera.ScreenPointToRay(position), out var hit, 100f) &&
                hit.collider.GetComponentInParent<ExperimentTapAnimation>() == this)
            {
                pressing = true;
                dragging = false;
                capturedPointer = pointer;
                pressStart = lastPointerPosition = position;
                pressTime = Time.unscaledTime;
            }
        }
        if (!pressing) return;
        float threshold = CanRotateView ? Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .012f, 8, 20) : 20;
        bool moved = Vector2.Distance(position, pressStart) > threshold;
        if (PreviewOrbit.InputBlocked)
        {
            // An interactive part (vernier slider, Hooke's law load) owns this drag.
            pressing = dragging = false;
            capturedPointer = null;
            return;
        }
        if (CanRotateView && (dragging || moved))
        {
            RotateView(position - lastPointerPosition);
            dragging = true;
        }
        lastPointerPosition = position;
        if (pointer.press.wasReleasedThisFrame)
        {
            bool tapped = !dragging && !moved && Time.unscaledTime - pressTime <= .6f;
            pressing = dragging = false;
            capturedPointer = null;
            if (tapped) PlayAnimation();
        }
        else if (!pointer.press.isPressed || (!CanRotateView && (moved || Time.unscaledTime - pressTime > .6f)))
        {
            pressing = dragging = false;
            capturedPointer = null;
        }
    }

    static readonly System.Collections.Generic.List<RaycastResult> uiHits = new System.Collections.Generic.List<RaycastResult>();

    // Raycasts the UI at the press itself. IsPointerOverGameObject reports the UI module's last processed pointer,
    // which on the first frame of a touch can still be the previous one, letting a button tap reach the model.
    static bool OverUI(Vector2 position)
    {
        var events = EventSystem.current;
        if (!events) return false;
        uiHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = position }, uiHits);
        foreach (var hit in uiHits)
            if (hit.module is UnityEngine.UI.GraphicRaycaster) return true; // a physics raycaster would see the model itself
        return false;
    }

    // Horizontal drag spins the model about the page's up axis, a full turn per screen width; release keeps some inertia.
    void RotateView(Vector2 pixels)
    {
        float degrees = -pixels.x * 360f / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height));
        spin += degrees;
        spinVelocity = Mathf.Lerp(spinVelocity, degrees / Mathf.Max(Time.unscaledDeltaTime, .001f), .5f);
    }

    public void ResetView()
    {
        if (CanRotateView) spin = spinVelocity = 0;
    }

    Vector3 LabelHome(Transform label, int index)
    {
        var local = labelPositions[index];
        if (viewBounds && revealRoot)
            return revealRoot.TransformPoint(restPosition + restRotation * Vector3.Scale(local, transform.localScale));
        return label.parent.TransformPoint(local);
    }

    public void Advance(float deltaTime)
    {
        if (!IsPlaying) return;
        Elapsed = Mathf.Min(duration, Elapsed + Mathf.Max(0, deltaTime));
        UpdateCaption();
        // Keep the caliper closed on the workpiece once the first measurement is complete.
        if (driver is VernierCaliperController caliper && Elapsed > 2 && caliper.Clamped && caliper.Animating)
            caliper.StopAnimation();
        if (Elapsed < duration) return;
        IsPlaying = false;
        Completed = true;
        if (animationPlayer && animationPlayer.clip)
        {
            animationPlayer.Stop();
            animationPlayer.clip.SampleAnimation(gameObject, animationPlayer.clip.length);
        }
        if (driver is IExperimentController controller) controller.StopAnimation();
        SetCaption(procedureSteps.Last() + "\nTap the model to replay");
        if (running == this) running = null;
        Run = ++runs;
        RunEnded?.Invoke(this); // cuts any overrunning line: no speech after completion
    }

    public static Camera ActiveCamera()
    {
        var main = Camera.main;
        if (main && main.isActiveAndEnabled) return main;
        return Camera.allCameras.FirstOrDefault(c => c.isActiveAndEnabled);
    }

    void LateUpdate()
    {
        if (target && TrackingLost) return;
        AdvanceReveal(Time.unscaledDeltaTime);
        var camera = ActiveCamera();
        StageUpright(Time.unscaledDeltaTime, camera);
        AdvanceLabels(Time.unscaledDeltaTime);
        UpdateLabels(camera);
    }

    public void UpdateLabels(Camera camera)
    {
        if (!camera || labels == null) return;
        for (int i = 0; i < Mathf.Min(2, labels.Length); i++)
            if (labels[i])
            {
                if (viewBounds && revealRoot) labels[i].transform.position = LabelHome(labels[i].transform, i);
                labels[i].transform.rotation = camera.transform.rotation;
            }
        float progress = labelPositions == null ? 1 : Mathf.SmoothStep(0, 1, labelProgress);
        if (progress == 0) return;
        if (partRenderers == null || partRenderers.Length != labelledParts.Length)
            partRenderers = labelledParts.Select(p => p ? p.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>()).ToArray();
        for (int i = 0; leaderLines != null && i < leaderLines.Length; i++)
        {
            if (!leaderLines[i] || !labelledParts[i]) continue;
            var point = labelledParts[i].position;
            var renderers = partRenderers[i];
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) bounds.Encapsulate(renderers[r].bounds);
                point = bounds.center;
            }
            var label = labels[i + 2];
            if (labelPositions != null)
            {
                var home = LabelHome(label.transform, i + 2);
                label.transform.position = Vector3.Lerp(point, home, progress);
                label.alpha = progress;
            }
            label.transform.rotation = camera.transform.rotation;
            var direction = label.transform.InverseTransformPoint(point);
            var textBounds = label.textBounds;
            var edge = Mathf.Abs(direction.y) > Mathf.Abs(direction.x)
                ? Vector3.up * Mathf.Sign(direction.y) * textBounds.extents.y
                : Vector3.right * Mathf.Sign(direction.x) * textBounds.extents.x;
            leaderLines[i].SetPosition(0, Vector3.Lerp(point, label.transform.TransformPoint(textBounds.center + edge), progress));
            leaderLines[i].SetPosition(1, point);
        }
    }
}
