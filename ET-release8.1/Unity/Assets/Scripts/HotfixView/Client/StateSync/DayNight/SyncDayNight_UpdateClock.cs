namespace ET.Client
{
    /// <summary>
    /// 全地图统一虚拟时间：不读 DayNightModel，收到同步即对齐锚点并由本地计时器推进。
    /// </summary>
    [Event(SceneType.Current)]
    public class SyncDayNight_UpdateClock : AEvent<Scene, SyncDayNight>
    {
        protected override async ETTask Run(Scene scene, SyncDayNight args)
        {
            DayNightClockComponent clock = scene.GetComponent<DayNightClockComponent>() ?? scene.AddComponent<DayNightClockComponent>();
            clock.ApplyServerSync(args.GameDayTimeSeconds, args.DayNightValue, args.TotalCycleMilliseconds);
            await ETTask.CompletedTask;
        }
    }
}