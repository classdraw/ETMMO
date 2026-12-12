namespace ET
{
    /// <summary>
    /// 全服昼夜同步事件。光照与虚拟时间由不同监听处理；地图 DayNightModel 仅影响光照。
    /// </summary>
    public struct SyncDayNight
    {
        public int DayNightValue;
        /// <summary>虚拟 24 小时制当日秒数（0=00:00:00，3600=01:00:00）。</summary>
        public int GameDayTimeSeconds;
        /// <summary>一完整昼夜真实毫秒（配表 ElapsedTime 之和）。</summary>
        public int TotalCycleMilliseconds;
    }
}