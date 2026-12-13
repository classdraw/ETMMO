namespace ET.Client
{
    public static class DayNightHelper
    {
        public static async ETTask GMNextDayNight(Scene root)
        {
            C2M_GMNextDayNight request = C2M_GMNextDayNight.Create();
            M2C_GMNextDayNight response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMNextDayNight;

            if (response == null || response.Error != ErrorCode.ERR_Success)
            {
                return;
            }

            Scene currentScene = root.CurrentScene();
            if (currentScene != null && response.DayNightValue > (int)DayNightPhase.None)
            {
                int totalMs = response.TotalCycleMilliseconds > 0
                    ? response.TotalCycleMilliseconds
                    : DayNightCycleHelper.GetTotalCycleMilliseconds();
                int gameTime = response.GameDayTimeSeconds;
                EventSystem.Instance.Publish(currentScene, new SyncDayNight
                {
                    DayNightValue = response.DayNightValue,
                    GameDayTimeSeconds = gameTime,
                    TotalCycleMilliseconds = totalMs,
                });
            }
        }
    }
}