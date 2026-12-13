namespace ET.Client
{
    public static class DayNightClientSyncPublisher
    {
        public static void PublishToCurrentScene(Scene currentScene, M2C_SyncDayNight message)
        {
            if (currentScene == null || currentScene.IsDisposed || message == null)
            {
                return;
            }

            if (message.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            EventSystem.Instance.Publish(currentScene, new SyncDayNight
            {
                DayNightValue = message.DayNightValue,
                GameDayTimeSeconds = message.GameDayTimeSeconds,
                TotalCycleMilliseconds = message.TotalCycleMilliseconds,
            });
        }
    }
}