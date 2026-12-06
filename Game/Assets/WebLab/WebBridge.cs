using System;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace WebLab
{
    [Preserve]
    public sealed class WebBridge : MonoBehaviour
    {
        private static WebBridge instance;
        private WebDemo demo;
        private string requestedMechanic;
        private bool loading;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void WebLabReady();
        [DllImport("__Internal")] private static extern void WebLabParameters(string json);
        [DllImport("__Internal")] private static extern void WebLabParameterChanged(string json);
        [DllImport("__Internal")] private static extern void WebLabMetrics(string json);
#endif

        internal static WebBridge Attach(WebDemo webDemo)
        {
            bool firstScene = instance == null;
            if (firstScene)
            {
                var root = new GameObject("WebBridge");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<WebBridge>();
            }

            instance.demo = webDemo;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (firstScene)
            {
                WebLabReady();
            }
#endif
            return instance;
        }

        [Preserve]
        public void LoadMechanic(string mechanic)
        {
            if (SceneFor(mechanic) == null)
            {
                return;
            }

            requestedMechanic = mechanic;
            if (demo != null)
            {
                demo.SetActive(false);
            }
            if (!loading)
            {
                loading = true;
                StartCoroutine(ApplyMechanic());
            }
        }

        private IEnumerator ApplyMechanic()
        {
            while (true)
            {
                string scene = SceneFor(requestedMechanic);
                if (demo != null && demo.gameObject.scene.name == scene)
                {
                    bool loaded = demo.Load(requestedMechanic);
                    loading = false;
                    if (loaded)
                    {
                        RequestParameters();
                        SendMetrics();
                    }
                    yield break;
                }

                demo = null;
                yield return SceneManager.LoadSceneAsync(scene);
                if (demo == null)
                {
                    // The new scene registers its controller in Start.
                    yield return null;
                    if (demo == null)
                    {
                        loading = false;
                        Debug.LogError($"Scene {scene} has no active WebDemo.");
                        yield break;
                    }
                }
            }
        }

        private static string SceneFor(string mechanic) => mechanic switch
        {
            "movement" or "dash" => "SandBox",
            "jump" or "polish" => "JumpScene",
            _ => null
        };

        [Preserve]
        public void RequestParameters()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (demo != null && demo.Mechanic != null && !loading)
            {
                var response = new ParametersMessage
                {
                    mechanic = demo.Mechanic,
                    parameters = demo.ActiveParameters.Select(parameter => parameter.Describe()).ToArray()
                };
                WebLabParameters(JsonUtility.ToJson(response));
            }
#endif
        }

        [Preserve]
        public void SetParameter(string json)
        {
            if (demo == null || loading || string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            try
            {
                var change = JsonUtility.FromJson<ParameterMessage>(json);
                if (change == null || change.mechanic != demo.Mechanic)
                {
                    return;
                }

                var parameter = demo.ActiveParameters.FirstOrDefault(candidate => candidate.Id == change.id);
                if (parameter == null || !TryReadValue(json, parameter.Type, out float value))
                {
                    return;
                }

                parameter.Set(value);

#if UNITY_WEBGL && !UNITY_EDITOR
                WebLabParameterChanged(JsonUtility.ToJson(new ChangedMessage
                {
                    mechanic = demo.Mechanic, id = parameter.Id, type = parameter.Type, value = parameter.Value
                }));
#endif
            }
            catch (ArgumentException)
            {
                // JsonUtility rejects malformed messages from the page.
            }
        }

        [Preserve]
        public void ResetParameters()
        {
            if (demo == null || loading)
            {
                return;
            }
            demo.RestoreDefaults();
            RequestParameters();
        }

        [Preserve]
        public void RestartDemo()
        {
            if (demo == null || loading)
            {
                return;
            }
            demo.Restart();
            SendMetrics();
        }

        [Preserve]
        public void SetDemoActive(float active)
        {
            if (demo != null && !loading)
            {
                demo.SetActive(active == 1f);
            }
        }

        [Preserve]
        public void SetMovement(float movement)
        {
            if (demo != null && demo.IsActive && !float.IsNaN(movement) && !float.IsInfinity(movement))
            {
                demo.SetHorizontalInput(movement);
            }
        }

        [Preserve]
        public void SetJumpHeld(float held)
        {
            if (demo != null && demo.IsActive)
            {
                demo.SetJumpInput(held == 1f);
            }
        }

        [Preserve]
        public void Dash()
        {
            if (demo != null && demo.IsActive)
            {
                demo.RequestDash();
            }
        }

        [Preserve]
        public void ResetInput()
        {
            if (demo != null)
            {
                demo.ClearInput();
            }
        }

        internal void SendMetrics()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebLabMetrics(JsonUtility.ToJson(new MetricsMessage { mechanic = demo.Mechanic, metrics = demo.Metrics }));
#endif
        }

        private static bool TryReadValue(string json, string type, out float value)
        {
            if (type == "number")
            {
                var number = new NumberValue { value = float.NaN };
                JsonUtility.FromJsonOverwrite(json, number);
                value = number.value;
                return !float.IsNaN(value) && !float.IsInfinity(value);
            }

            // A missing boolean leaves its destination unchanged.
            var toggle = new ToggleValue();
            var opposite = new ToggleValue { value = true };
            JsonUtility.FromJsonOverwrite(json, toggle);
            JsonUtility.FromJsonOverwrite(json, opposite);
            value = toggle.value ? 1f : 0f;
            return toggle.value == opposite.value;
        }

        [Serializable] private class NumberValue { public float value; }
        [Serializable] private class ToggleValue { public bool value; }

        [Serializable]
        private class ParameterMessage
        {
            public string mechanic;
            public string id;
        }

        [Serializable]
        private sealed class ChangedMessage : ParameterMessage
        {
            public string type;
            public float value;
        }

        [Serializable]
        private sealed class ParametersMessage
        {
            public string mechanic;
            public DemoParameters.ParameterData[] parameters;
        }

        [Serializable]
        private sealed class MetricsMessage
        {
            public string mechanic;
            public DemoMetrics.Values metrics;
        }
    }
}
