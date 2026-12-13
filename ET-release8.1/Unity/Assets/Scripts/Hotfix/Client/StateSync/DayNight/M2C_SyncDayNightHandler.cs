namespace ET.Client
{
    [MessageHandler(SceneType.StateSync)]
    public class M2C_SyncDayNightHandler : MessageHandler<Scene, M2C_SyncDayNight>
    {
        protected override async ETTask Run(Scene root, M2C_SyncDayNight message)
        {
            Scene currentScene = root.CurrentScene();
            if (currentScene == null)
            {
                Log.Warning("[DayNight] 收到同步但 CurrentScene 为空，已忽略（进图后服务端会再 SyncToUnit）");
                await ETTask.CompletedTask;
                return;
            }

            DayNightClientSyncPublisher.PublishToCurrentScene(currentScene, message);
            await ETTask.CompletedTask;
        }
    }
}