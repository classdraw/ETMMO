namespace ET.Client
{
    [Event(SceneType.Current)]
    public class SyncDayNight_ApplySceneLight : AEvent<Scene, SyncDayNight>
    {
        protected override async ETTask Run(Scene scene, SyncDayNight args)
        {
            MapConfig mapConfig = DayNightMapConfigHelper.TryGetByLogicName(scene.Name);
            if (!DayNightLightingHelper.ShouldApplySceneLighting(mapConfig))
            {
                Log.Info(
                    $"[DayNight] 模式3 不更新平行光（时间仍全服一致） map={scene.Name} server=({(DayNightPhase)args.DayNightValue})");
                await ETTask.CompletedTask;
                return;
            }

            int lightingDayNightValue =
                DayNightLightingHelper.ResolveLightingDayNightValue(args.DayNightValue, mapConfig);

            DayNightConfig config = FindConfigByValue(lightingDayNightValue);
            if (config == null)
            {
                Log.Warning(
                    $"[DayNight] 未找到光照 DayNightValue={lightingDayNightValue}（服务端时段={args.DayNightValue} map={scene.Name}）");
                await ETTask.CompletedTask;
                return;
            }

            float[] nodeParams = config.NodeParams;
            if (nodeParams.Length < 4)
            {
                Log.Warning($"[DayNight] 配表 Id={config.Id} NodeParams 不足 4 项");
                await ETTask.CompletedTask;
                return;
            }

            float transitionSeconds = DayNightConstantHelper.GetLightingTransitionSeconds();
            SceneDirectionalLight.TryApplyLighting(
                nodeParams[0], nodeParams[1], nodeParams[2], nodeParams[3], transitionSeconds);

            string mapInfo = mapConfig == null
                ? $"map={scene.Name}"
                : $"map={scene.Name} model={mapConfig.DayNightModel}";
            Log.Info(
                $"[DayNight] 平行光 server=({(DayNightPhase)args.DayNightValue}) light=({(DayNightPhase)lightingDayNightValue}) " +
                $"color=({nodeParams[0]:F2},{nodeParams[1]:F2},{nodeParams[2]:F2}) intensity={nodeParams[3]:F2} {mapInfo}");

            await ETTask.CompletedTask;
        }

        private static DayNightConfig FindConfigByValue(int dayNightValue)
        {
            foreach (DayNightConfig cfg in DayNightConfigCategory.Instance.GetAll().Values)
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