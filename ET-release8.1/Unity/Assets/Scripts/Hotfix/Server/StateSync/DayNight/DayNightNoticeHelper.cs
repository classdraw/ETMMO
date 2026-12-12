namespace ET.Server
{
    [FriendOf(typeof(MapComponent))]
    public static class DayNightNoticeHelper
    {
        public static void SyncToUnit(Unit unit)
        {
            if (unit == null || unit.IsDisposed || unit.IsRobot())
            {
                return;
            }

            Scene scene = unit.Scene();
            MapComponent mapComponent = scene?.GetComponent<MapComponent>();
            if (mapComponent == null)
            {
                return;
            }

            SendToUnit(unit, mapComponent.DayNightValue);
        }

        public static void SendToUnit(Unit unit, int dayNightValue)
        {
            if (unit == null || unit.IsDisposed || unit.IsRobot() || dayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            M2C_SyncDayNight message = CreateSyncDayNightMessage(dayNightValue);
            MapMessageHelper.SendClient(unit, message, NoticeClientType.Self);
        }

        public static void BroadcastMap(Scene scene, int dayNightValue)
        {
            if (scene == null || scene.IsDisposed || dayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            MapComponent mapComponent = scene.GetComponent<MapComponent>();
            if (mapComponent != null)
            {
                mapComponent.DayNightValue = dayNightValue;
            }

            UnitComponent unitComponent = scene.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return;
            }

            M2C_SyncDayNight message = CreateSyncDayNightMessage(dayNightValue);
            (message as MessageObject).IsFromPool = false;

            MessageLocationSenderOneType gateSession =
                scene.Root().GetComponent<MessageLocationSenderComponent>()?.Get(LocationType.GateSession);

            if (gateSession == null)
            {
                return;
            }

            foreach (Entity entity in unitComponent.Children.Values)
            {
                if (entity is not Unit unit || !unit.IsPlayer())
                {
                    continue;
                }

                gateSession.Send(unit.Id, message).Coroutine();
            }
        }

        private static M2C_SyncDayNight CreateSyncDayNightMessage(int dayNightValue)
        {
            int totalCycleMs = DayNightCycleHelper.GetTotalCycleMilliseconds();
            int gameDayTimeSeconds = DayNightCycleHelper.ComputeGameDayTimeSeconds(TimeInfo.Instance.ServerNow());

            M2C_SyncDayNight message = M2C_SyncDayNight.Create();
            message.DayNightValue = dayNightValue;
            message.GameDayTimeSeconds = gameDayTimeSeconds;
            message.TotalCycleMilliseconds = totalCycleMs;
            return message;
        }
    }
}