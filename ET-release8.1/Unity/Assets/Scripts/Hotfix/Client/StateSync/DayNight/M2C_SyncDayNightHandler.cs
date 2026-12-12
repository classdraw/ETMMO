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
                Log.Warning("[DayNight] 收到同步但 CurrentScene 为空，已忽略");
                await ETTask.CompletedTask;
                return;
            }

            Log.Info(
                $"[DayNight] 收到同步 phase={(DayNightPhase)message.DayNightValue} gameTime={DayNightCycleHelper.FormatGameTime(message.GameDayTimeSeconds)}");
            EventSystem.Instance.Publish(currentScene, new SyncDayNight
            {
                DayNightValue = message.DayNightValue,
                GameDayTimeSeconds = message.GameDayTimeSeconds,
                TotalCycleMilliseconds = message.TotalCycleMilliseconds,
            });
            await ETTask.CompletedTask;
        }
    }
}