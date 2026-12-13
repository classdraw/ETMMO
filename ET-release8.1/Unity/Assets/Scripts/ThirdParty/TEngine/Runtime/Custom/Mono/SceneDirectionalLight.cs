using System.Collections;
using UnityEngine;

namespace ET
{
    /// <summary>
    /// 平行光执行层：维护全局 <see cref="Instance"/> 引用，读写颜色与强度；脏刷与昼夜业务在 HotfixView。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class SceneDirectionalLight : MonoBehaviour
    {
        [StaticField]
        private static SceneDirectionalLight instance;

        [StaticField]
        private static int instanceVersion;

        [SerializeField]
        [Tooltip("未传入 duration 时的回退过渡秒数")]
        private float fallbackTransitionSeconds = 2f;

        /// <summary><see cref="Instance"/> 重新赋值或置空时递增；昼夜侧版本不一致则标脏并刷新颜色/强度。</summary>
        public static int InstanceVersion => instanceVersion;

        public static SceneDirectionalLight Instance => instance;

        private Light directionalLight;
        private Coroutine transitionRoutine;

        private void Awake()
        {
            directionalLight = GetComponent<Light>();
            if (directionalLight.type != LightType.Directional)
            {
                directionalLight.type = LightType.Directional;
            }

            if (instance != this)
            {
                instance = this;
                BumpInstanceVersion();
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
                BumpInstanceVersion();
            }
        }

        private static void BumpInstanceVersion()
        {
            instanceVersion = instanceVersion == int.MaxValue ? 1 : instanceVersion + 1;
        }

        private Light GetDirectionalLight()
        {
            if (directionalLight == null)
            {
                directionalLight = GetComponent<Light>();
            }

            return directionalLight;
        }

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

            Vector4 from = PackLighting(light.color, light.intensity);
            Vector4 to = PackLighting(new Color(r, g, b, 1f), intensity);
            transitionRoutine = StartCoroutine(LerpLightingRoutine(from, to, seconds));
        }

        private static Vector4 PackLighting(Color color, float intensity)
        {
            return new Vector4(color.r, color.g, color.b, Mathf.Max(0f, intensity));
        }

        private static void ApplyPackedLighting(Light light, Vector4 packed)
        {
            light.color = new Color(packed.x, packed.y, packed.z, 1f);
            light.intensity = packed.w;
        }

        private static Vector3 ToFlux(Vector4 packed)
        {
            return new Vector3(packed.x * packed.w, packed.y * packed.w, packed.z * packed.w);
        }

        /// <summary>在 color×intensity 空间插值，避免换色相时中间帧比两端更黑。</summary>
        private static void ApplyFluxLighting(Light light, Vector3 flux)
        {
            float peak = Mathf.Max(flux.x, Mathf.Max(flux.y, flux.z));
            if (peak <= 1e-5f)
            {
                light.color = Color.black;
                light.intensity = 0f;
                return;
            }

            light.color = new Color(flux.x / peak, flux.y / peak, flux.z / peak, 1f);
            light.intensity = peak;
        }

        private IEnumerator LerpLightingRoutine(Vector4 fromPacked, Vector4 toPacked, float duration)
        {
            Light light = GetDirectionalLight();
            if (light == null)
            {
                transitionRoutine = null;
                yield break;
            }

            Vector3 fromFlux = ToFlux(fromPacked);
            Vector3 toFlux = ToFlux(toPacked);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                ApplyFluxLighting(light, Vector3.Lerp(fromFlux, toFlux, t));
                yield return null;
            }

            ApplyPackedLighting(light, toPacked);
            transitionRoutine = null;
        }

        public bool TryReadLightingValues(out float r, out float g, out float b, out float intensity)
        {
            r = g = b = 1f;
            intensity = 1f;
            Light light = GetDirectionalLight();
            if (light == null)
            {
                return false;
            }

            r = light.color.r;
            g = light.color.g;
            b = light.color.b;
            intensity = light.intensity;
            return true;
        }
    }
}