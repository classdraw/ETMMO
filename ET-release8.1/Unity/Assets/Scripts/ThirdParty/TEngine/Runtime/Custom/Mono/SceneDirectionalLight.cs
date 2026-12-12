using System.Collections;
using UnityEngine;

namespace ET
{
    /// <summary>
    /// 场景唯一平行光：挂到 Directional Light 上，通过 <see cref="Instance"/> 静态访问并设置颜色与强度。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class SceneDirectionalLight : MonoBehaviour
    {
        [StaticField]
        private static SceneDirectionalLight instance;

        [SerializeField]
        [Tooltip("未传入 duration 时的回退过渡秒数")]
        private float fallbackTransitionSeconds = 2f;

        public static SceneDirectionalLight Instance => instance;

        private Light directionalLight;
        private Coroutine transitionRoutine;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Log.Error($"[SceneDirectionalLight] 场景内只能存在一个平行光控制器，重复对象: {name}");
                enabled = false;
                return;
            }

            instance = this;
            directionalLight = GetComponent<Light>();
            if (directionalLight.type != LightType.Directional)
            {
                directionalLight.type = LightType.Directional;
            }
        }

        private void OnDestroy()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }

            if (instance == this)
            {
                instance = null;
            }
        }

        private Light GetDirectionalLight()
        {
            if (directionalLight == null)
            {
                directionalLight = GetComponent<Light>();
            }

            return directionalLight;
        }

        /// <summary>在 <paramref name="duration"/> 秒内插值到目标颜色与强度。</summary>
        public void ApplyLighting(float r, float g, float b, float intensity, float? duration = null)
        {
            Light light = GetDirectionalLight();
            if (light == null)
            {
                return;
            }

            float seconds = duration ?? fallbackTransitionSeconds;
            if (seconds <= 0f)
            {
                light.color = new Color(r, g, b, 1f);
                light.intensity = Mathf.Max(0f, intensity);
                return;
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            Color fromColor = light.color;
            float fromIntensity = light.intensity;
            Color toColor = new Color(r, g, b, 1f);
            float toIntensity = Mathf.Max(0f, intensity);
            transitionRoutine = StartCoroutine(LerpLightingRoutine(fromColor, fromIntensity, toColor, toIntensity, seconds));
        }

        private IEnumerator LerpLightingRoutine(Color fromColor, float fromIntensity, Color toColor, float toIntensity, float duration)
        {
            Light light = GetDirectionalLight();
            if (light == null)
            {
                transitionRoutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                light.color = Color.Lerp(fromColor, toColor, t);
                light.intensity = Mathf.Lerp(fromIntensity, toIntensity, t);
                yield return null;
            }

            light.color = toColor;
            light.intensity = toIntensity;
            transitionRoutine = null;
        }

        public static void TryApplyLighting(float r, float g, float b, float intensity, float? duration = null)
        {
            if (instance == null)
            {
                Log.Warning("[SceneDirectionalLight] 未找到实例，请确认场景 Directional Light 已挂 SceneDirectionalLight");
                return;
            }

            instance.ApplyLighting(r, g, b, intensity, duration);
        }
    }
}