namespace ET.Server
{
    [ComponentOf(typeof(Scene))]
    public class DayNightComponent : Entity, IAwake, IDestroy
    {
        /// <summary>当前时段配表 Id（DayNightConfig.Id）。</summary>
        public int CurrentConfigId { get; set; }

        /// <summary>当前昼夜枚举（DayNightConfig.DayNightValue）。</summary>
        public int DayNightValue { get; set; }

        public long PhaseTimer;

        /// <summary>一个完整昼夜循环总时长（毫秒，与配表 ElapsedTime 一致）。</summary>
        public int TotalCycleMilliseconds;
    }
}