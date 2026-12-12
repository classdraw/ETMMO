namespace ET
{
    /// <summary>
    /// 全服共用的昼夜细分时段（白天 3 段 + 夜晚 3 段）。
    /// </summary>
    public enum DayNightPhase : byte
    {
        None=0,
        Morning = 1,    // 早上
        Noon = 2,       // 正午
        Evening = 3,    // 傍晚
        Nightfall = 4,  // 入夜
        Midnight = 5,   // 深夜
        BeforeDawn = 6, // 凌晨
    }
}