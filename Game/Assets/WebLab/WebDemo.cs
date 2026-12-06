using Player;
using UnityEngine;

namespace WebLab
{
    [DefaultExecutionOrder(200)]
    public sealed class WebDemo : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform spawnPoint;

        private DemoParameters parameters;
        private DemoMetrics metrics;
        private WebBridge bridge;
        private float nextMetricsTime;

        internal string Mechanic { get; private set; }
        internal bool IsActive { get; private set; }
        internal DemoParameters.Parameter[] ActiveParameters => parameters.For(Mechanic);
        internal DemoMetrics.Values Metrics => metrics.Current;

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
            player.ConfigureWebInput(false, false);
#endif
        }

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerSettings settings = player.GetComponent<PlayerScope>().Settings;
            parameters = new DemoParameters(settings, player);
            metrics = new DemoMetrics(player, settings);
            SetActive(false);
            bridge = WebBridge.Attach(this);
#endif
        }

        private void FixedUpdate()
        {
            if (!IsActive)
            {
                return;
            }

            metrics.Sample();
            if (metrics.HasNewResult || Time.fixedTime >= nextMetricsTime)
            {
                metrics.HasNewResult = false;
                nextMetricsTime = Time.fixedTime + .1f;
                bridge.SendMetrics();
            }
        }

        private void OnDestroy() => metrics?.Unsubscribe();

        internal bool Load(string mechanic)
        {
            if (parameters.For(mechanic).Length == 0)
            {
                return false;
            }

            SetActive(false);
            Mechanic = mechanic;
            parameters.ResetAll();
            player.ConfigureWebInput(mechanic != "movement", mechanic == "dash" || mechanic == "polish");
            Restart();
            return true;
        }

        internal void RestoreDefaults()
        {
            foreach (DemoParameters.Parameter parameter in ActiveParameters)
            {
                parameter.Reset();
            }
        }

        internal void Restart()
        {
            ClearInput();
            player.RespawnAt(spawnPoint.position);
            metrics.Reset();
        }

        internal void SetActive(bool active)
        {
            IsActive = active && Mechanic != null;
            Time.timeScale = IsActive ? 1f : 0f;
            if (!IsActive)
            {
                ClearInput();
            }
        }

        internal void SetHorizontalInput(float value) => player.SetWebMovement(value);

        internal void SetJumpInput(bool held) => player.SetWebJumpHeld(held);

        internal void RequestDash() => player.QueueWebDash();

        internal void ClearInput() => player.ResetWebInput();
    }
}
