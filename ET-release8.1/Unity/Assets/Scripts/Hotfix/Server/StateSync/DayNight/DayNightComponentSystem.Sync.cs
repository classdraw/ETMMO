namespace ET.Server
{
    public static partial class DayNightComponentSystem
    {
        /// <summary>将虚拟时钟锚定到指定游戏内秒数（自 00:00），一般由切时段或启动时调用。</summary>
        public static void SyncAnchorGameTime(this DayNightComponent self, int gameDayTimeSeconds)
        {
            self.SyncAnchorGameDayTimeSeconds = gameDayTimeSeconds;
            self.SyncAnchorServerMs = TimeInfo.Instance.ServerNow();
        }

        /// <summary>当前游戏内秒数（自虚拟 00:00），由锚点按真实毫秒推进。</summary>
        public static int GetCurrentGameDayTimeSeconds(this DayNightComponent self)
        {
            if (self.TotalCycleMilliseconds <= 0)
            {
                return 0;
            }

            long deltaMs = TimeInfo.Instance.ServerNow() - self.SyncAnchorServerMs;
            return DayNightCycleHelper.AdvanceGameDayTimeSecondsInPhase(
                self.DayNightValue,
                self.SyncAnchorGameDayTimeSeconds,
                deltaMs,
                self.TotalCycleMilliseconds);
        }

        private static void InitSyncAnchorFromWallClock(this DayNightComponent self)
        {
            int gameSec = DayNightCycleHelper.ComputeGameDayTimeSeconds(
                TimeInfo.Instance.ServerNow(), self.TotalCycleMilliseconds);
            self.SyncAnchorGameTime(gameSec);
        }

        /// <summary>大时段切换：虚拟时间推进到下一段在配表中的起始时刻。</summary>
        private static void SyncAnchorToCurrentPhaseStart(this DayNightComponent self)
        {
            int phaseStart = DayNightCycleHelper.ComputeGameDayTimeSecondsAtPhaseStart(self.DayNightValue);
            self.SyncAnchorGameTime(phaseStart);
        }
    }
}