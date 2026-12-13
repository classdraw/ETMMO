namespace ET.Client
{
    [EntitySystemOf(typeof(DayNightClockComponent))]
    [FriendOf(typeof(DayNightClockComponent))]
    public static partial class DayNightClockComponentSystem
    {
        [EntitySystem]
        private static void Awake(this DayNightClockComponent self)
        {
        }

        [EntitySystem]
        private static void Destroy(this DayNightClockComponent self)
        {
        }

        public static void ApplyServerSync(this DayNightClockComponent self, int gameDayTimeSeconds, int dayNightValue, int totalCycleMilliseconds)
        {
            self.SyncGameDayTimeSeconds = gameDayTimeSeconds;
            self.SyncClientNowMs = TimeInfo.Instance.ClientNow();
            self.DayNightValue = dayNightValue;
            self.TotalCycleMilliseconds = totalCycleMilliseconds > 0
                ? totalCycleMilliseconds
                : DayNightCycleHelper.GetTotalCycleMilliseconds();
            self.HasSync = self.TotalCycleMilliseconds > 0;
        }

        public static int GetCurrentGameDayTimeSeconds(this DayNightClockComponent self)
        {
            if (!self.HasSync)
            {
                return 0;
            }

            long deltaMs = TimeInfo.Instance.ClientNow() - self.SyncClientNowMs;
            return DayNightCycleHelper.AdvanceGameDayTimeSecondsInPhase(
                self.DayNightValue,
                self.SyncGameDayTimeSeconds,
                deltaMs,
                self.TotalCycleMilliseconds);
        }
    }
}