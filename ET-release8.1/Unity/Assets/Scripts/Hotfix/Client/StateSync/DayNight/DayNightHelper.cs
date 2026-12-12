namespace ET.Client
{
    public static class DayNightHelper
    {
        public static async ETTask GMNextDayNight(Scene root)
        {
            C2M_GMNextDayNight request = C2M_GMNextDayNight.Create();
            M2C_GMNextDayNight response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMNextDayNight;

            if (response == null)
            {
                Log.Warning("[DayNight] GMNextDayNight 无响应");
                return;
            }

            if (response.Error != ErrorCode.ERR_Success)
            {
                Log.Warning($"[DayNight] GMNextDayNight 失败: {response.Message}");
                return;
            }

            Log.Info($"[DayNight] GMNextDayNight {response.Message}");

            // 与 M2C_SyncDayNight 双保险：RPC 已到则立刻驱动表现（避免消息路由异常时光照不更新）
            Scene currentScene = root.CurrentScene();
            if (currentScene != null && response.DayNightValue > (int)DayNightPhase.None)
            {
                int totalMs = DayNightCycleHelper.GetTotalCycleMilliseconds();
                int gameTime = DayNightCycleHelper.ComputeGameDayTimeSeconds(TimeInfo.Instance.ServerNow());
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