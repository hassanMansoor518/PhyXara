using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using Vuforia;

public sealed class ReferenceImageExperiments : MonoBehaviour
{
    // Kept for the editor setup scripts; at runtime every model on a page is found below.
    [SerializeField] List<Experiment> experiments = new List<Experiment>();

    [System.Serializable]
    sealed class Experiment
    {
        public int Number;
        public ImageTargetBehaviour Target;
        public Animation Model;
    }

    // One shared rule for all models: show on TRACKED, hide only once the model reports TrackingLost (past its grace).
    sealed class Page
    {
        public ImageTargetBehaviour Target;
        public ExperimentTapAnimation Model;
        public UnityEvent Found, Lost;
    }

    readonly List<Page> pages = new List<Page>();

    void Awake()
    {
        foreach (var model in FindObjectsByType<ExperimentTapAnimation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var target = model.GetComponentInParent<ImageTargetBehaviour>(true);
            if (!target) continue;
            var page = new Page { Target = target, Model = model };
            // Vuforia's default handler hides on the first non-TRACKED frame. Take over before its Start, keeping its events.
            var handler = target.GetComponent<DefaultObserverEventHandler>();
            if (handler)
            {
                page.Found = handler.OnTargetFound;
                page.Lost = handler.OnTargetLost;
                DestroyImmediate(handler);
            }
            pages.Add(page);
        }
    }

    void Start()
    {
        if (!GetComponent<ExperimentLabelButton>())
            gameObject.AddComponent<ExperimentLabelButton>();
    }

    void OnEnable()
    {
        Application.targetFrameRate = 60;
        foreach (var target in pages.Select(page => page.Target).Distinct())
            if (target)
                target.OnTargetStatusChanged += SetVisibility;

        foreach (var page in pages)
            if (page.Target)
                Show(page, page.Target.TargetStatus.Status == Status.TRACKED);
    }

    void OnDisable()
    {
        foreach (var target in pages.Select(page => page.Target).Distinct())
            if (target)
                target.OnTargetStatusChanged -= SetVisibility;
        foreach (var page in pages)
            Show(page, false);
    }

    void SetVisibility(ObserverBehaviour target, TargetStatus status)
    {
        if (status.Status != Status.TRACKED)
            return; // a dropout only hides the model once it outlasts the grace (Update)
        foreach (var page in pages)
            if (page.Target == target)
                Show(page, true);
    }

    void Update()
    {
        foreach (var page in pages)
            if (page.Model && page.Model.gameObject.activeSelf && page.Model.TrackingLost)
                Show(page, false);
    }

    static void Show(Page page, bool visible)
    {
        if (!page.Model || page.Model.gameObject.activeSelf == visible)
            return;
        page.Model.gameObject.SetActive(visible); // hiding runs the model's OnDisable, which stops its animation
        // Found is not invoked: its scene wiring auto-played refs 1 and 3; animations start only from the animation button.
        if (!visible) page.Lost?.Invoke();
    }
}
