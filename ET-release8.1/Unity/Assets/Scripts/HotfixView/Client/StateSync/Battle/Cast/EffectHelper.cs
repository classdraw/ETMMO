using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 特效管理，外部统一入口，内部委托 PoolComponent。
    /// </summary>
    public static class EffectHelper
    {
        private const string EffectBundlePathPrefix = "Assets/Bundles/Effect/";

        public static string GetEffectAssetPath(int effectConfigId)
        {
            if (!EffectConfigCategory.Instance.Contain(effectConfigId))
            {
                Log.Error($"EffectHelper GetEffectAssetPath failed, EffectConfig not found: {effectConfigId}");
                return null;
            }

            EffectConfig effectConfig = EffectConfigCategory.Instance.Get(effectConfigId);
            if (string.IsNullOrEmpty(effectConfig.Model))
            {
                Log.Error($"EffectHelper GetEffectAssetPath failed, effect model is empty, effectConfigId={effectConfigId}");
                return null;
            }

            return $"{EffectBundlePathPrefix}{effectConfig.Model}.prefab";
        }

        public static async ETTask<GameObject> GetEffect(Scene scene, string key)
        {
            PoolComponent poolComponent = GetPoolComponent(scene);
            if (poolComponent == null)
            {
                Log.Error($"EffectHelper GetEffect failed, PoolComponent is null, key={key}");
                return null;
            }

            return await poolComponent.GetEffect(key);
        }

        public static async ETTask<GameObject> GetEffect(Scene scene, int effectConfigId)
        {
            string assetPath = GetEffectAssetPath(effectConfigId);
            if (string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            return await GetEffect(scene, assetPath);
        }

        public static void ReturnEffect(Scene scene, string key, GameObject go)
        {
            if (go == null)
            {
                return;
            }

            PoolComponent poolComponent = GetPoolComponent(scene);
            if (poolComponent == null)
            {
                Log.Error($"EffectHelper ReturnEffect failed, PoolComponent is null, key={key}");
                UnityEngine.Object.Destroy(go);
                return;
            }

            poolComponent.ReturnEffect(key, go);
        }

        public static void ReturnEffect(Scene scene, int effectConfigId, GameObject go)
        {
            string assetPath = GetEffectAssetPath(effectConfigId);
            if (string.IsNullOrEmpty(assetPath))
            {
                UnityEngine.Object.Destroy(go);
                return;
            }

            ReturnEffect(scene, assetPath, go);
        }

        /// <summary>在地面世界坐标播放一次性特效（不挂单位）。</summary>
        public static async ETTask PlayWorldEffectAsync(Scene scene, int effectConfigId, float3 worldPos)
        {
            if (scene == null || effectConfigId == 0 || !EffectConfigCategory.Instance.Contain(effectConfigId))
            {
                return;
            }

            EffectConfig effectConfig = EffectConfigCategory.Instance.Get(effectConfigId);
            GameObject effectGo = await GetEffect(scene, effectConfigId);
            if (effectGo == null)
            {
                return;
            }

            GlobalComponent global = scene.Root().GetComponent<GlobalComponent>();
            if (global?.Unit != null)
            {
                effectGo.transform.SetParent(global.Unit, true);
            }

            effectGo.transform.position = new Vector3(worldPos.x, worldPos.y, worldPos.z);
            effectGo.transform.localScale = new Vector3(effectConfig.Scale[0], effectConfig.Scale[1], effectConfig.Scale[2]);
            ReferenceParticleCollector collector = effectGo.GetComponent<ReferenceParticleCollector>();
            collector?.PlayAll();

            int destroyMs = effectConfig.DestroyTime > 0 ? effectConfig.DestroyTime : 1500;
            ReturnWorldEffectDelayed(scene, effectConfigId, effectGo, destroyMs).Coroutine();
        }

        private static async ETTask ReturnWorldEffectDelayed(Scene scene, int effectConfigId, GameObject effectGo, int destroyMs)
        {
            await scene.Root().GetComponent<TimerComponent>().WaitAsync(destroyMs);
            if (effectGo != null)
            {
                ReturnEffect(scene, effectConfigId, effectGo);
            }
        }

        private static PoolComponent GetPoolComponent(Scene scene)
        {
            if (scene == null)
            {
                return null;
            }

            PoolComponent poolComponent = scene.GetComponent<PoolComponent>();
            if (poolComponent != null)
            {
                return poolComponent;
            }

            return scene.Root().GetComponent<PoolComponent>();
        }
    }
}
