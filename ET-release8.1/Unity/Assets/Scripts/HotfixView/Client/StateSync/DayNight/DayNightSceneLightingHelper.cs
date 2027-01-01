using UnityEngine;
using UnityEngine.SceneManagement;

namespace ET.Client
{
    [FriendOf(typeof(DayNightSceneLightingStateComponent))]
    [FriendOf(typeof(DayNightPendingLightingComponent))]
    [FriendOf(typeof(DayNightClockComponent))]
    public static class DayNightSceneLightingHelper
    {
        private const int LightReadyPollIntervalMs = 50;
        private const int LightReadyMaxWaitMs = 8000;

        /// <summary>当前可用于套光的平行光：static Instance 且挂在活动 Unity 场景。</summary>
        public static bool TryResolveController(out SceneDirectionalLight controller)
        {
            controller = SceneDirectionalLight.Instance;
            if (controller == null)
            {
                return false;
            }

            GameObject go = controller.gameObject;
            if (go == null)
            {
                return false;
            }

            return go.scene == SceneManager.GetActiveScene();
        }

        public static async ETTask TryApplyWhenLightReady(Scene scene, int serverDayNightValue, bool forceSnap)
        {
            if (scene == null || scene.IsDisposed)
            {
                return;
            }

            if (TryApplyPendingOnScene(scene))
            {
                return;
            }

            TimerComponent timer = scene.Root().GetComponent<TimerComponent>();
            if (timer == null)
            {
                TryApplyForScene(scene, serverDayNightValue, forceSnap);
                return;
            }

            if (forceSnap)
            {
                await timer.WaitFrameAsync();
            }

            int waited = 0;
            while (waited < LightReadyMaxWaitMs)
            {
                if (scene.IsDisposed)
                {
                    return;
                }

                if (TryResolveController(out _))
                {
                    if (TryApplyPendingOnScene(scene))
                    {
                        return;
                    }

                    TryApplyForScene(scene, serverDayNightValue, forceSnap);
                    return;
                }

                await timer.WaitAsync(LightReadyPollIntervalMs);
                waited += LightReadyPollIntervalMs;
            }

            TrySavePendingTarget(scene, serverDayNightValue);
        }

        /// <summary>脏数据或活动场景平行光版本变化时，每帧尝试瞬时同步颜色与强度。</summary>
        public static void TryRefreshIfDirty(Scene scene)
        {
            if (scene == null || scene.IsDisposed)
            {
                return;
            }

            MapConfig mapConfig = DayNightMapConfigHelper.TryGetByLogicName(scene.Name);
            if (!DayNightLightingHelper.ShouldApplySceneLighting(mapConfig))
            {
                return;
            }

            DayNightSceneLightingStateComponent state = scene.GetComponent<DayNightSceneLightingStateComponent>();
            if (state == null)
            {
                return;
            }

            DayNightPendingLightingComponent pending = scene.GetComponent<DayNightPendingLightingComponent>();
            bool hasPending = pending != null && pending.HasPending;
            if (!LightingNeedsResync(state) && !hasPending)
            {
                return;
            }

            if (!TryResolveController(out _))
            {
                return;
            }

            if (hasPending && TryApplyPendingOnScene(scene))
            {
                return;
            }

            DayNightClockComponent clock = scene.GetComponent<DayNightClockComponent>();
            if (clock == null || !clock.HasSync || clock.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            bool forceSnap = LightingNeedsResync(state) || hasPending;
            TryApplyForScene(scene, clock.DayNightValue, forceSnap);
        }

        public static void TryApplyForScene(Scene scene, int serverDayNightValue, bool forceSnap)
        {
            if (scene == null || scene.IsDisposed)
            {
                return;
            }

            MapConfig mapConfig = DayNightMapConfigHelper.TryGetByLogicName(scene.Name);
            if (!DayNightLightingHelper.ShouldApplySceneLighting(mapConfig))
            {
                return;
            }

            if (!TryResolveTarget(scene, serverDayNightValue, mapConfig, out float toR, out float toG, out float toB, out float toIntensity))
            {
                return;
            }

            if (!TryResolveController(out _))
            {
                WritePending(scene, toR, toG, toB, toIntensity);
                return;
            }

            ApplyToLight(scene, serverDayNightValue, forceSnap, toR, toG, toB, toIntensity);
        }

        /// <summary>若场景上记过待补光，且平行光已就绪，则套用并打一条日志。</summary>
        public static bool TryApplyPendingOnScene(Scene scene)
        {
            DayNightPendingLightingComponent pending = scene.GetComponent<DayNightPendingLightingComponent>();
            if (pending == null || !pending.HasPending)
            {
                return false;
            }

            if (!TryResolveController(out _))
            {
                return false;
            }

            DayNightClockComponent clock = scene.GetComponent<DayNightClockComponent>();
            int serverPhase = clock != null && clock.DayNightValue > (int)DayNightPhase.None
                ? clock.DayNightValue
                : (int)DayNightPhase.None;

            if (serverPhase <= (int)DayNightPhase.None)
            {
                return false;
            }

            bool ok = ApplyToLight(scene, serverPhase, true, pending.ToR, pending.ToG, pending.ToB, pending.ToIntensity);
            if (ok)
            {
                pending.ClearPending();
            }

            return ok;
        }

        private static void TrySavePendingTarget(Scene scene, int serverDayNightValue)
        {
            MapConfig mapConfig = DayNightMapConfigHelper.TryGetByLogicName(scene.Name);
            if (!DayNightLightingHelper.ShouldApplySceneLighting(mapConfig))
            {
                return;
            }

            if (!TryResolveTarget(scene, serverDayNightValue, mapConfig, out float toR, out float toG, out float toB, out float toIntensity))
            {
                return;
            }

            WritePending(scene, toR, toG, toB, toIntensity);
        }

        private static void WritePending(Scene scene, float toR, float toG, float toB, float toIntensity)
        {
            DayNightPendingLightingComponent pending =
                scene.GetComponent<DayNightPendingLightingComponent>() ?? scene.AddComponent<DayNightPendingLightingComponent>();
            pending.SavePending(toR, toG, toB, toIntensity);
            MarkLightingDirty(scene);
        }

        private static void MarkLightingDirty(Scene scene)
        {
            DayNightSceneLightingStateComponent state =
                scene.GetComponent<DayNightSceneLightingStateComponent>() ?? scene.AddComponent<DayNightSceneLightingStateComponent>();
            SetLightingDirty(state);
        }

        private static bool LightingNeedsResync(DayNightSceneLightingStateComponent state)
        {
            if (state.LightingDirty)
            {
                return true;
            }

            if (!state.HasApplied)
            {
                return true;
            }

            return state.AppliedInstanceVersion != SceneDirectionalLight.InstanceVersion;
        }

        private static void SetLightingDirty(DayNightSceneLightingStateComponent state)
        {
            state.LightingDirty = true;
            state.HasApplied = false;
            state.AppliedInstanceVersion = 0;
        }

        private static bool ApplyToLight(Scene scene, int serverDayNightValue, bool forceSnap, float toR, float toG, float toB,
            float toIntensity)
        {
            if (!TryResolveController(out SceneDirectionalLight controller))
            {
                WritePending(scene, toR, toG, toB, toIntensity);
                return false;
            }

            float fromR = 1f;
            float fromG = 1f;
            float fromB = 1f;
            float fromIntensity = 1f;
            controller.TryReadLightingValues(out fromR, out fromG, out fromB, out fromIntensity);

            DayNightSceneLightingStateComponent state =
                scene.GetComponent<DayNightSceneLightingStateComponent>() ?? scene.AddComponent<DayNightSceneLightingStateComponent>();

            if (IsSameLighting(fromR, fromG, fromB, fromIntensity, toR, toG, toB, toIntensity))
            {
                scene.GetComponent<DayNightPendingLightingComponent>()?.ClearPending();
                state.AppliedInstanceVersion = SceneDirectionalLight.InstanceVersion;
                state.LightingDirty = false;
                state.HasApplied = true;
                return true;
            }

            bool instanceChanged = state.AppliedInstanceVersion != SceneDirectionalLight.InstanceVersion;
            bool snap = forceSnap || !state.HasApplied || state.LightingDirty || instanceChanged;
            float transitionSec = snap ? 0f : DayNightConstantHelper.GetLightingTransitionSeconds();

            controller.ApplyLighting(toR, toG, toB, toIntensity, transitionSec);

            if (snap && !VerifyApplied(controller, toR, toG, toB, toIntensity))
            {
                SetLightingDirty(state);
                return false;
            }

            int gameSecNow = scene.GetComponent<DayNightClockComponent>()?.GetCurrentGameDayTimeSeconds() ?? 0;
            DayNightTraceLog.ClientLightingChange(
                serverDayNightValue, gameSecNow, fromR, fromG, fromB, fromIntensity, toR, toG, toB, toIntensity);
            state.HasApplied = true;
            state.LightingDirty = false;
            state.AppliedInstanceVersion = SceneDirectionalLight.InstanceVersion;
            scene.GetComponent<DayNightPendingLightingComponent>()?.ClearPending();
            return true;
        }

        private static bool VerifyApplied(SceneDirectionalLight controller, float toR, float toG, float toB, float toIntensity)
        {
            if (controller == null)
            {
                return false;
            }

            controller.TryReadLightingValues(out float r, out float g, out float b, out float intensity);
            return IsSameLighting(r, g, b, intensity, toR, toG, toB, toIntensity);
        }

        private static bool TryResolveTarget(Scene scene, int serverDayNightValue, MapConfig mapConfig, out float toR, out float toG,
            out float toB, out float toIntensity)
        {
            toR = toG = toB = 1f;
            toIntensity = 1f;

            int lightingDayNightValue =
                DayNightLightingHelper.ResolveLightingDayNightValue(serverDayNightValue, mapConfig);

            DayNightConfig config = FindConfigByValue(lightingDayNightValue);
            if (config == null)
            {
                return false;
            }

            float[] nodeParams = config.NodeParams;
            if (nodeParams == null || nodeParams.Length < 4)
            {
                return false;
            }

            toR = nodeParams[0];
            toG = nodeParams[1];
            toB = nodeParams[2];
            toIntensity = nodeParams[3];
            return true;
        }

        private static bool IsSameLighting(float ar, float ag, float ab, float ai, float br, float bg, float bb, float bi)
        {
            const float eps = 0.02f;
            return Mathf.Abs(ar - br) < eps && Mathf.Abs(ag - bg) < eps && Mathf.Abs(ab - bb) < eps && Mathf.Abs(ai - bi) < eps;
        }

        private static DayNightConfig FindConfigByValue(int dayNightValue)
        {
            DayNightConfigCategory category = DayNightConfigCategory.Instance;
            if (category == null)
            {
                return null;
            }

            foreach (DayNightConfig cfg in category.GetAll().Values)
            {
                if (cfg.DayNightValue == dayNightValue)
                {
                    return cfg;
                }
            }

            return null;
        }
    }
}