namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class M2M_SyncDayNightHandler : MessageHandler<Scene, M2M_SyncDayNight>
    {
        protected override async ETTask Run(Scene scene, M2M_SyncDayNight message)
        {
            DayNightNoticeHelper.BroadcastMap(scene, message.DayNightValue);
            await ETTask.CompletedTask;
        }
    }
}