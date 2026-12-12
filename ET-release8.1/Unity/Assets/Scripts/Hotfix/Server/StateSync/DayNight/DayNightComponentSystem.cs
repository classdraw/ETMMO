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

            self.AdvancePhase();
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
            Log.Console($"[DayNight] 启动 zone={self.Zone()} configId={self.CurrentConfigId} value={self.DayNightValue}");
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
        }

        private static void ScheduleCurrentPhaseTimer(this DayNightComponent self)
        {
            TimerComponent timerComponent = self.Root().GetComponent<TimerComponent>();
            timerComponent?.Remove(ref self.PhaseTimer);

            if (self.CurrentConfigId <= 0 || self.TotalCycleMilliseconds <= 0)
            {
                return;
            }

            self.TotalCycleMilliseconds = DayNightCycleHelper.GetTotalCycleMilliseconds();
            List<DayNightConfig> ordered = DayNightCycleHelper.GetOrderedConfigs();
            long nowMs = TimeInfo.Instance.ServerNow();
            int cycleOffset = (int)(nowMs % self.TotalCycleMilliseconds);

            int walked = 0;
            int remainMs = MinSegmentMs;
            foreach (DayNightConfig cfg in ordered)
            {
                int segMs = DayNightCycleHelper.GetSegmentDurationMilliseconds(cfg);
                if (segMs <= 0)
                {
                    segMs = MinSegmentMs;
                }

                if (cfg.Id == self.CurrentConfigId)
                {
                    remainMs = walked + segMs - cycleOffset;
                    break;
                }

                walked += segMs;
            }

            if (remainMs <= 0)
            {
                remainMs = MinSegmentMs;
            }

            long fireAt = TimeInfo.Instance.ServerFrameTime() + remainMs;
            self.PhaseTimer = timerComponent.NewOnceTimer(fireAt, TimerInvokeType.DayNightPhaseTimer, self);
        }

        public static void AdvancePhase(this DayNightComponent self)
        {
            List<DayNightConfig> ordered = DayNightCycleHelper.GetOrderedConfigs();
            if (ordered.Count == 0)
            {
                return;
            }

            int index = ordered.FindIndex(c => c.Id == self.CurrentConfigId);
            if (index < 0)
            {
                index = 0;
            }
            else
            {
                index = (index + 1) % ordered.Count;
            }

            DayNightConfig next = ordered[index];
            self.CurrentConfigId = next.Id;
            self.DayNightValue = next.DayNightValue;

            Log.Console($"[DayNight] 切换 zone={self.Zone()} configId={self.CurrentConfigId} value={self.DayNightValue}");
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
            self.Root().GetComponent<MessageSender>().Send(mapUnit.actorId, message);
        }

    }
}