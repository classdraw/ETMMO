namespace ET.Client
{
    [ComponentOf(typeof(Scene))]
    public class DayNightClockComponent : Entity, IAwake, IDestroy
    {
        public bool HasSync;
        /// <summary>当前全服时段，对应 <see cref="DayNightPhase"/>（1~6）。</summary>
        public int DayNightValue;
        public int SyncGameDayTimeSeconds;
        public long SyncClientNowMs;
        public int TotalCycleMilliseconds;
    }
}