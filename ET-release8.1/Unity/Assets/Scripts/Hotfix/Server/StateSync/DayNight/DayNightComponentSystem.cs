using System.Collections.Generic;

namespace ET.Server
{
    [Invoke(TimerInvokeType.DayNightPhaseTimer)]
    public class DayNightPhaseTimerHandler : ATimer<DayNightComponent>
    {
        protected override void Run(DayNightComponent self)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            self.AdvancePhase("定时器");
        }
    }

    [EntitySystemOf(typeof(DayNightComponent))]
    [FriendOf(typeof(DayNightComponent))]
    [FriendOf(typeof(MapManagerComponent))]
    [FriendOf(typeof(MapUnit))]
    public static partial class DayNightComponentSystem
    {
        private const int MinSegmentMs = 1;

        [EntitySystem]
        private static void Awake(this DayNightComponent self)
        {
            self.InitFromConfigAndWallClock();
            self.ScheduleCurrentPhaseTimer();
        }

        [EntitySystem]
        private static void Destroy(this DayNightComponent self)
        {
            self.Root().GetComponent<TimerComponent>()?.Remove(ref self.PhaseTimer);
        }

        private static void InitFromConfigAndWallClock(this DayNightComponent self)
        {
            List<DayNightConfig> ordered = DayNightCycleHelper.GetOrderedConfigs();
            if (ordered.Count == 0)
            {
                self.CurrentConfigId = 0;
                self.DayNightValue = (int)DayNightPhase.None;
                self.TotalCycleMilliseconds = 0;
                Log.Error("[DayNight] DayNightConfig 为空");
                return;
            }

            int totalMs = DayNightCycleHelper.GetTotalCycleMilliseconds();
            if (totalMs <= 0)
            {
                DayNightConfig first = ordered[0];
                self.CurrentConfigId = first.Id;
                self.DayNightValue = first.DayNightValue;
                self.TotalCycleMilliseconds = 0;
                return;
            }

            self.TotalCycleMilliseconds = totalMs;
            long nowMs = TimeInfo.Instance.ServerNow();
            int offset = (int)(nowMs % totalMs);
            int walked = 0;
            DayNightConfig current = ordered[0];
            foreach (DayNightConfig cfg in ordered)
            {
                int segMs = DayNightCycleHelper.GetSegmentDurationMilliseconds(cfg);
                if (segMs <= 0)
                {
                    segMs = MinSegmentMs;
                }

                if (offset < walked + segMs)
                {
                    current = cfg;
                    break;
                }

                walked += segMs;
            }

            self.CurrentConfigId = current.Id;
            self.DayNightValue = current.DayNightValue;
            self.InitSyncAnchorFromWallClock();
        }

        private static void ScheduleCurrentPhaseTimer(this DayNightComponent self)
        {
            TimerComponent timerComponent = self.Root().GetComponent<TimerComponent>();
            timerComponent?.Remove(ref self.PhaseTimer);

            if (self.DayNightValue <= (int)DayNightPhase.None || self.TotalCycleMilliseconds <= 0)
            {
                return;
            }

            self.TotalCycleMilliseconds = DayNightCycleHelper.GetTotalCycleMilliseconds();
            int currentGameSec = self.GetCurrentGameDayTimeSeconds();
            int remainMs = DayNightCycleHelper.GetRemainingSegmentMilliseconds(
                self.DayNightValue, currentGameSec, self.TotalCycleMilliseconds, MinSegmentMs);

            long fireAt = TimeInfo.Instance.ServerFrameTime() + remainMs;
            self.PhaseTimer = timerComponent.NewOnceTimer(fireAt, TimerInvokeType.DayNightPhaseTimer, self);
        }

        public static void AdvancePhase(this DayNightComponent self, string source = "切换")
        {
            if (self.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            // Quick GM / 定时器：只按全服 DayNightValue 1→2→…→6→1；CurrentConfigId 随行同步（光照映射仅在客户端表现）
            int prevValue = self.DayNightValue;
            int nextValue = DayNightCycleHelper.GetNextDayNightValue(prevValue);
            DayNightConfig next = DayNightCycleHelper.FindConfigByDayNightValue(nextValue);
            if (next == null)
            {
                Log.Error($"[DayNight] 找不到下一时段 DayNightValue={nextValue}");
                return;
            }

            self.CurrentConfigId = next.Id;
            self.DayNightValue = next.DayNightValue;
            self.SyncAnchorToCurrentPhaseStart();

            int gameSec = self.GetCurrentGameDayTimeSeconds();
            DayNightTraceLog.ServerPhaseChange(source, prevValue, self.DayNightValue, gameSec);
            self.BroadcastToAllMaps();
            self.ScheduleCurrentPhaseTimer();
        }

        public static void BroadcastToAllMaps(this DayNightComponent self)
        {
            MapManagerComponent mapManager = self.Root().GetComponent<MapManagerComponent>();
            if (mapManager == null)
            {
                return;
            }

            foreach (Entity child in mapManager.Children.Values)
            {
                if (child is not MapUnit mapUnit || mapUnit.IsDisposed)
                {
                    continue;
                }

                self.SendSyncToMap(mapUnit);
            }
        }

        public static void SendSyncToMap(this DayNightComponent self, MapUnit mapUnit)
        {
            if (mapUnit == null || mapUnit.IsDisposed)
            {
                return;
            }

            M2M_SyncDayNight message = M2M_SyncDayNight.Create();
            message.DayNightValue = self.DayNightValue;
            message.GameDayTimeSeconds = self.GetCurrentGameDayTimeSeconds();
            message.TotalCycleMilliseconds = self.TotalCycleMilliseconds;
            self.Root().GetComponent<MessageSender>().Send(mapUnit.actorId, message);
        }

    }
}