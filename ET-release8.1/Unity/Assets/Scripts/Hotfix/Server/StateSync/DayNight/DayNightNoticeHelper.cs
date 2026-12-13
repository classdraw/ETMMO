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

            SendToUnit(unit, mapComponent);
        }

        public static void SendToUnit(Unit unit, MapComponent mapComponent)
        {
            if (unit == null || unit.IsDisposed || unit.IsRobot() || mapComponent == null)
            {
                return;
            }

            if (mapComponent.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            M2C_SyncDayNight message = CreateSyncDayNightMessage(mapComponent);
            MapMessageHelper.SendClient(unit, message, NoticeClientType.Self);
        }

        public static void BroadcastMap(Scene scene, M2M_SyncDayNight sync)
        {
            if (scene == null || scene.IsDisposed || sync == null || sync.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            MapComponent mapComponent = scene.GetComponent<MapComponent>();
            if (mapComponent != null)
            {
                mapComponent.DayNightValue = sync.DayNightValue;
                mapComponent.SyncGameDayTimeSeconds = sync.GameDayTimeSeconds;
                mapComponent.SyncGameDayTimeServerMs = TimeInfo.Instance.ServerNow();
                mapComponent.TotalCycleMilliseconds = sync.TotalCycleMilliseconds;
            }

            UnitComponent unitComponent = scene.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return;
            }

            M2C_SyncDayNight message = M2C_SyncDayNight.Create();
            message.DayNightValue = sync.DayNightValue;
            message.GameDayTimeSeconds = sync.GameDayTimeSeconds;
            message.TotalCycleMilliseconds = sync.TotalCycleMilliseconds;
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

        private static M2C_SyncDayNight CreateSyncDayNightMessage(MapComponent mapComponent)
        {
            int totalCycleMs = mapComponent.TotalCycleMilliseconds > 0
                ? mapComponent.TotalCycleMilliseconds
                : DayNightCycleHelper.GetTotalCycleMilliseconds();
            int gameDayTimeSeconds = ResolveMapGameDayTimeSeconds(mapComponent, totalCycleMs);

            M2C_SyncDayNight message = M2C_SyncDayNight.Create();
            message.DayNightValue = mapComponent.DayNightValue;
            message.GameDayTimeSeconds = gameDayTimeSeconds;
            message.TotalCycleMilliseconds = totalCycleMs;
            return message;
        }

        private static int ResolveMapGameDayTimeSeconds(MapComponent mapComponent, int totalCycleMs)
        {
            if (mapComponent.SyncGameDayTimeServerMs <= 0 || totalCycleMs <= 0)
            {
                return DayNightCycleHelper.ComputeGameDayTimeSeconds(TimeInfo.Instance.ServerNow(), totalCycleMs);
            }

            long deltaMs = TimeInfo.Instance.ServerNow() - mapComponent.SyncGameDayTimeServerMs;
            return DayNightCycleHelper.AdvanceGameDayTimeSecondsInPhase(
                mapComponent.DayNightValue,
                mapComponent.SyncGameDayTimeSeconds,
                deltaMs,
                totalCycleMs);
        }
    }
}