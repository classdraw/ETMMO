namespace ET
{
    /// <summary>
    /// 主角 Base 等级提升（由客户端逻辑层在 <see cref="NumericType.Level"/> 同步后发出，显示层订阅处理 UI/特效）。
    /// </summary>
    public struct PlayerBaseLevelUp
    {
        public Unit Unit;
        public int OldLevel;
        public int NewLevel;
    }
}