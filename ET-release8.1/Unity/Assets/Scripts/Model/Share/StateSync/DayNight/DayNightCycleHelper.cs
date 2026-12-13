using System.Collections.Generic;
using System.Linq;

namespace ET
{
    /// <summary>
    /// 昼夜循环由 <see cref="DayNightConfig"/> 驱动：各段真实时长之和为一周期（如 6×30 分钟 = 3 小时），
    /// 映射为游戏内 24 小时（86400 秒）。表盘时刻按时段语义对齐（正午≈12:00、深夜≈00:00 等），非简单 0/4/8 整除。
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
            int walkedMs = 0;
            foreach (DayNightConfig cfg in GetOrderedConfigs())
            {
                int segMs = GetSegmentDurationMilliseconds(cfg);
                if (segMs <= 0)
                {
                    segMs = 1;
                }

                if (offsetMs < walkedMs + segMs)
                {
                    float progress = (offsetMs - walkedMs) / (float)segMs;
                    return ComputeGameDayTimeSecondsAtPhaseProgress(cfg.DayNightValue, progress, totalCycleMs);
                }

                walkedMs += segMs;
            }

            return 0;
        }

        /// <summary>时段在表盘上的起始时刻（自游戏 00:00 起的秒数）。</summary>
        public static int GetPhaseVirtualStartSeconds(int dayNightValue)
        {
            switch ((DayNightPhase)dayNightValue)
            {
                case DayNightPhase.Morning:
                    return 8 * 3600;
                case DayNightPhase.Noon:
                    return 12 * 3600;
                case DayNightPhase.Evening:
                    return 16 * 3600;
                case DayNightPhase.Nightfall:
                    return 20 * 3600;
                case DayNightPhase.Midnight:
                    return 0;
                case DayNightPhase.BeforeDawn:
                    return 4 * 3600;
                default:
                    return 0;
            }
        }

        public static int GetPhaseVirtualDurationSeconds(int dayNightValue, int totalCycleMs)
        {
            if (totalCycleMs <= 0)
            {
                return 0;
            }

            foreach (DayNightConfig cfg in GetOrderedConfigs())
            {
                if (cfg.DayNightValue != dayNightValue)
                {
                    continue;
                }

                int segMs = GetSegmentDurationMilliseconds(cfg);
                if (segMs <= 0)
                {
                    return 0;
                }

                return (int)(segMs * (long)VirtualDaySeconds / totalCycleMs);
            }

            return 0;
        }

        public static int ComputeGameDayTimeSecondsAtPhaseProgress(int dayNightValue, float progress01, int totalCycleMs)
        {
            progress01 = progress01 < 0f ? 0f : progress01 > 1f ? 1f : progress01;
            int start = GetPhaseVirtualStartSeconds(dayNightValue);
            int duration = GetPhaseVirtualDurationSeconds(dayNightValue, totalCycleMs);
            int offset = (int)(duration * progress01);
            return NormalizeVirtualDaySeconds(start + offset);
        }

        /// <summary>大时段切换：取该时段表盘起始时刻（如正午 12:00:00）。</summary>
        public static int ComputeGameDayTimeSecondsAtPhaseStart(int dayNightValue)
        {
            return GetPhaseVirtualStartSeconds(dayNightValue);
        }

        public static int NormalizeVirtualDaySeconds(int gameDayTimeSeconds)
        {
            gameDayTimeSeconds %= VirtualDaySeconds;
            if (gameDayTimeSeconds < 0)
            {
                gameDayTimeSeconds += VirtualDaySeconds;
            }

            return gameDayTimeSeconds;
        }

        public static int AdvanceGameDayTimeSeconds(int baseSeconds, long realDeltaMs)
        {
            int totalCycleMs = GetTotalCycleMilliseconds();
            return AdvanceGameDayTimeSeconds(baseSeconds, realDeltaMs, totalCycleMs);
        }

        public static int AdvanceGameDayTimeSeconds(int baseSeconds, long realDeltaMs, int totalCycleMs)
        {
            return AdvanceGameDayTimeSecondsInPhase(0, baseSeconds, realDeltaMs, totalCycleMs);
        }

        /// <summary>
        /// 在<strong>当前大时段</strong>的表盘窗口内推进（如凌晨 04:00~08:00），避免线性跑满 24 小时表盘。
        /// </summary>
        public static int AdvanceGameDayTimeSecondsInPhase(int dayNightValue, int baseSeconds, long realDeltaMs, int totalCycleMs)
        {
            if (totalCycleMs <= 0)
            {
                return baseSeconds;
            }

            if (dayNightValue <= (int)DayNightPhase.None)
            {
                double gameSecondsPerMs = VirtualDaySeconds / (double)totalCycleMs;
                long gameSec = baseSeconds + (long)(realDeltaMs * gameSecondsPerMs);
                return NormalizeVirtualDaySeconds((int)gameSec);
            }

            int start = GetPhaseVirtualStartSeconds(dayNightValue);
            int segVirt = GetPhaseVirtualDurationSeconds(dayNightValue, totalCycleMs);
            if (segVirt <= 0)
            {
                return baseSeconds;
            }

            int segMs = GetSegmentRealMilliseconds(dayNightValue);
            if (segMs <= 0)
            {
                return baseSeconds;
            }

            int offsetInPhase = baseSeconds - start;
            if (offsetInPhase < 0)
            {
                offsetInPhase += VirtualDaySeconds;
            }

            if (offsetInPhase > segVirt)
            {
                offsetInPhase = segVirt;
            }

            double gameSecPerMs = segVirt / (double)segMs;
            int newOffset = offsetInPhase + (int)(realDeltaMs * gameSecPerMs);
            if (newOffset > segVirt)
            {
                newOffset = segVirt;
            }

            if (newOffset < 0)
            {
                newOffset = 0;
            }

            return NormalizeVirtualDaySeconds(start + newOffset);
        }

        public static int GetSegmentRealMilliseconds(int dayNightValue)
        {
            foreach (DayNightConfig cfg in GetOrderedConfigs())
            {
                if (cfg.DayNightValue == dayNightValue)
                {
                    return GetSegmentDurationMilliseconds(cfg);
                }
            }

            return 0;
        }

        /// <summary>当前大时段内剩余真实毫秒（按虚拟表盘位置算，与墙钟周期偏移无关，避免 GM 跳段后定时器连发）。</summary>
        public static int GetRemainingSegmentMilliseconds(int dayNightValue, int currentGameDayTimeSeconds, int totalCycleMs,
            int minRemainMs = 1)
        {
            int segMs = GetSegmentRealMilliseconds(dayNightValue);
            if (segMs <= 0 || totalCycleMs <= 0 || dayNightValue <= (int)DayNightPhase.None)
            {
                return minRemainMs > 0 ? minRemainMs : 1;
            }

            int phaseStart = ComputeGameDayTimeSecondsAtPhaseStart(dayNightValue);
            int offsetVirt = currentGameDayTimeSeconds - phaseStart;
            if (offsetVirt < 0)
            {
                offsetVirt += VirtualDaySeconds;
            }

            int segVirt = GetPhaseVirtualDurationSeconds(dayNightValue, totalCycleMs);
            if (segVirt <= 0)
            {
                return segMs;
            }

            if (offsetVirt > segVirt)
            {
                offsetVirt = segVirt;
            }

            int elapsedMs = (int)((long)offsetVirt * segMs / segVirt);
            int remainMs = segMs - elapsedMs;
            if (remainMs <= 0)
            {
                remainMs = minRemainMs > 0 ? minRemainMs : 1;
            }

            return remainMs;
        }

        /// <summary>玩法下一时段：DayNightValue 1→2→…→6→1（与地图光照重映射无关）。</summary>
        public static int GetNextDayNightValue(int dayNightValue)
        {
            if (dayNightValue < (int)DayNightPhase.Morning || dayNightValue > (int)DayNightPhase.BeforeDawn)
            {
                return (int)DayNightPhase.Morning;
            }

            return dayNightValue == (int)DayNightPhase.BeforeDawn
                ? (int)DayNightPhase.Morning
                : dayNightValue + 1;
        }

        public static DayNightConfig FindConfigByDayNightValue(int dayNightValue)
        {
            foreach (DayNightConfig cfg in GetOrderedConfigs())
            {
                if (cfg.DayNightValue == dayNightValue)
                {
                    return cfg;
                }
            }

            return null;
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