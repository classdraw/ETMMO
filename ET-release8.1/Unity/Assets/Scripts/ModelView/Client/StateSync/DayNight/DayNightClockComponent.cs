namespace ET.Client
{
    [ComponentOf(typeof(Scene))]
    public class DayNightClockComponent : Entity, IAwake, IDestroy
    {
        public bool HasSync;
        public int SyncGameDayTimeSeconds;
        public long SyncClientNowMs;
        public int TotalCycleMilliseconds;
    }
}