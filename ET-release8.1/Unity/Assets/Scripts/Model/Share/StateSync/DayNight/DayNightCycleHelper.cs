using System.Collections.Generic;
using System.Linq;

namespace ET
{
    /// <summary>
    /// 昼夜循环完全由 <see cref="DayNightConfig"/> 驱动：
    /// <see cref="DayNightConfig.ElapsedTime"/> 为毫秒（如 1800000 = 30 分钟），各段之和映射虚拟 24 小时（86400 秒）。
    /// </summary>
    public static class DayNightCycleHelper
    {
        public const int VirtualDaySeconds = 86400;

        public static List<DayNightConfig> GetOrderedConfigs()
        {
            DayNightConfigCategory category = DayNightConfigCategory.Instance;
            if (category == null)
            {
                return new List<DayNightConfig>();
            }

            return category.GetAll().Values.OrderBy(c => c.Id).ToList();
        }

        /// <summary>单段真实持续毫秒（直接读表，0 表示无效）。</summary>
        public static int GetSegmentDurationMilliseconds(DayNightConfig cfg)
        {
            if (cfg == null || cfg.ElapsedTime <= 0)
            {
                return 0;
            }

            return cfg.ElapsedTime;
        }

        /// <summary>一完整昼夜：配表各段 ElapsedTime 之和（毫秒）。</summary>
        public static int GetTotalCycleMilliseconds()
        {
            int totalMs = 0;
            foreach (DayNightConfig cfg in GetOrderedConfigs())
            {
                totalMs += GetSegmentDurationMilliseconds(cfg);
            }

            return totalMs;
        }

        /// <summary>根据墙钟在本周期内的位置，换算虚拟一日秒数（0~86399）。</summary>
        public static int ComputeGameDayTimeSeconds(long wallClockMs)
        {
            int totalCycleMs = GetTotalCycleMilliseconds();
            return ComputeGameDayTimeSeconds(wallClockMs, totalCycleMs);
        }

        public static int ComputeGameDayTimeSeconds(long wallClockMs, int totalCycleMs)
        {
            if (totalCycleMs <= 0)
            {
                return 0;
            }

            long offsetMs = ((wallClockMs % totalCycleMs) + totalCycleMs) % totalCycleMs;
            return (int)(offsetMs * (long)VirtualDaySeconds / totalCycleMs);
        }

        public static int AdvanceGameDayTimeSeconds(int baseSeconds, long realDeltaMs)
        {
            int totalCycleMs = GetTotalCycleMilliseconds();
            return AdvanceGameDayTimeSeconds(baseSeconds, realDeltaMs, totalCycleMs);
        }

        public static int AdvanceGameDayTimeSeconds(int baseSeconds, long realDeltaMs, int totalCycleMs)
        {
            if (totalCycleMs <= 0)
            {
                return baseSeconds;
            }

            double gameSecondsPerMs = VirtualDaySeconds / (double)totalCycleMs;
            long gameSec = baseSeconds + (long)(realDeltaMs * gameSecondsPerMs);
            gameSec %= VirtualDaySeconds;
            if (gameSec < 0)
            {
                gameSec += VirtualDaySeconds;
            }

            return (int)gameSec;
        }

        public static string FormatGameTime(int gameDayTimeSeconds)
        {
            gameDayTimeSeconds = ((gameDayTimeSeconds % VirtualDaySeconds) + VirtualDaySeconds) % VirtualDaySeconds;
            int hours = gameDayTimeSeconds / 3600;
            int minutes = gameDayTimeSeconds % 3600 / 60;
            int seconds = gameDayTimeSeconds % 60;
            return $"{hours:00}:{minutes:00}:{seconds:00}";
        }
    }
}