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
                await ETTask.CompletedTask;
                return;
            }

            await DayNightSceneLightingHelper.TryApplyWhenLightReady(scene, args.DayNightValue, forceSnap: false);
        }
    }
}