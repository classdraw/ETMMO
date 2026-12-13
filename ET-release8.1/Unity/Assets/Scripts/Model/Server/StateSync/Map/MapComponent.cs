namespace ET.Server
{
    [ComponentOf(typeof (Scene))]
    public class MapComponent:Entity,IAwake,IDestroy
    {
        public int MapConfigId { get; set; }

        public CreateMapCtx Ctx => ctx;

        public CreateMapCtx ctx;

        /// <summary>当前地图缓存的全服昼夜枚举（DayNightPhase / 配表 DayNightValue）。</summary>
        public int DayNightValue { get; set; }

        /// <summary>最近一次下发的游戏内秒数锚点（自虚拟 00:00）。</summary>
        public int SyncGameDayTimeSeconds { get; set; }

        public long SyncGameDayTimeServerMs { get; set; }

        public int TotalCycleMilliseconds { get; set; }
    }
}

