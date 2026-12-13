namespace ET.Client
{
    /// <summary>Unity 场景加载完成后，按已同步的时段立即刷一次平行光（首刷不经 2 秒过渡）。</summary>
    [Event(SceneType.Current)]
    [FriendOfAttribute(typeof(ET.Client.DayNightClockComponent))]
    public class SceneChangeFinish_ApplyDayNightSceneLight : AEvent<Scene, SceneChangeFinish>
    {
        protected override async ETTask Run(Scene scene, SceneChangeFinish args)
        {
            DayNightClockComponent clock = scene.GetComponent<DayNightClockComponent>();
            if (clock == null || !clock.HasSync || clock.DayNightValue <= (int)DayNightPhase.None)
            {
                await ETTask.CompletedTask;
                return;
            }

            await DayNightSceneLightingHelper.TryApplyWhenLightReady(scene, clock.DayNightValue, forceSnap: true);
        }
    }
}