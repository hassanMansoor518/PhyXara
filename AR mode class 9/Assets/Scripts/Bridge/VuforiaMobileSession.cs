using System;
using UnityEngine;
using Vuforia;

namespace PhyXara.Bridge
{
    public sealed class VuforiaMobileSession : MonoBehaviour
    {
        [SerializeField] VuforiaBehaviour engine;
        [SerializeField] Camera arCamera;
        [SerializeField] ImageTargetBehaviour[] targets;

        public event Action<string, bool, GameObject> TrackingChanged;
        public event Action<string> SessionStateChanged;
        public event Action<string, string> SessionError;
        public bool IsRunning { get; private set; }
        ImageTargetBehaviour current;
        string selectedExperimentId;
        VuforiaInitError lastInitError = VuforiaInitError.NONE;

        void Awake()
        {
            VuforiaApplication.Instance.OnVuforiaInitialized += OnInitialized;
            VuforiaApplication.Instance.OnVuforiaStarted += OnStarted;
            VuforiaApplication.Instance.OnVuforiaError += OnError;
        }

        void OnDestroy()
        {
            VuforiaApplication.Instance.OnVuforiaInitialized -= OnInitialized;
            VuforiaApplication.Instance.OnVuforiaStarted -= OnStarted;
            VuforiaApplication.Instance.OnVuforiaError -= OnError;
        }

        public bool SelectExperiment(string experimentId)
        {
            if (string.IsNullOrEmpty(experimentId))
            {
                SessionError?.Invoke("no_image_target", "No textbook diagram was selected.");
                return false;
            }
            if (targets == null || Array.Find(targets, target => target && ExperimentId(target.TargetName) == experimentId) == null)
            {
                SessionError?.Invoke("no_image_target", "No Vuforia image target is configured for " + experimentId + ".");
                return false;
            }
            selectedExperimentId = experimentId;
            return true;
        }

        public void SetRunning(bool running)
        {
            if (engine == null || arCamera == null || targets == null || targets.Length == 0)
            {
                IsRunning = false;
                if (running) SessionError?.Invoke("vuforia_configuration", "The Vuforia camera or image targets are missing from this build.");
                return;
            }
            IsRunning = running;
            if (!running)
                ClearTracking();
            foreach (var target in targets)
                if (target)
                    target.gameObject.SetActive(running && (string.IsNullOrEmpty(selectedExperimentId) || ExperimentId(target.TargetName) == selectedExperimentId));
            arCamera.enabled = running;
            engine.enabled = running;
            if (running)
            {
                SessionStateChanged?.Invoke(VuforiaApplication.Instance.IsRunning ? "scanning" : "initializing");
                if (lastInitError != VuforiaInitError.NONE) ReportInitializationError(lastInitError);
            }
        }

        void OnInitialized(VuforiaInitError error)
        {
            lastInitError = error;
            if (IsRunning && error != VuforiaInitError.NONE) ReportInitializationError(error);
        }

        void ReportInitializationError(VuforiaInitError error)
        {
            var code = error == VuforiaInitError.LICENSE_ERROR ? "vuforia_license" :
                error == VuforiaInitError.PERMISSION_ERROR ? "camera_denied" :
                error == VuforiaInitError.DEVICE_NOT_SUPPORTED ? "vuforia_device_unsupported" : "vuforia_initialization";
            SessionError?.Invoke(code, "Vuforia initialization failed: " + error);
        }

        void OnStarted()
        {
            if (IsRunning) SessionStateChanged?.Invoke("scanning");
        }

        void OnError(VuforiaEngineError error)
        {
            if (!IsRunning) return;
            SessionError?.Invoke(error == VuforiaEngineError.INVALID_LICENSE ? "vuforia_license" : "camera_unavailable",
                "Vuforia camera error: " + error);
        }

        void LateUpdate()
        {
            if (!IsRunning)
                return;

            ImageTargetBehaviour seen = null;
            foreach (var target in targets)
            {
                if (target && target.gameObject.activeInHierarchy && target.TargetStatus.Status == Status.TRACKED)
                {
                    seen = target;
                    break;
                }
            }
            if (seen == current)
                return;
            ClearTracking();
            current = seen;
            if (current)
                TrackingChanged?.Invoke(ExperimentId(current.TargetName), true, current.gameObject);
        }

        void ClearTracking()
        {
            if (!current)
                return;
            TrackingChanged?.Invoke(ExperimentId(current.TargetName), false, current.gameObject);
            current = null;
        }

        public static string ExperimentId(string targetName)
        {
            switch (targetName)
            {
                case "referencematerial_1": return "exp_vernier_caliper";
                case "referencematerial_2": return "exp3_micrometer";
                default: return targetName;
            }
        }
    }
}
