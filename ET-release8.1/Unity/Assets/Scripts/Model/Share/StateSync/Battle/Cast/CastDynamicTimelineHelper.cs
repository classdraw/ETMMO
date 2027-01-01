using System.Collections.Generic;

namespace ET
{
    /// <summary>
    /// Cast 动态时间轴：<see cref="CastConfig.DynamicTimelineType"/> = 1 时在施法瞬间随机段数并生成命中时间轴（与 Type0 静态表二选一）。
    /// 生成后若 <see cref="CastConfig.ScaleTimelineByAtkSpeed"/> 为 true，由 <see cref="CastTimelineHelper.ResolveScaledRuntimeTimeline"/> 继续缩放。
    /// </summary>
    public static class CastDynamicTimelineHelper
    {
        public const int TimelineTypeStatic = 0;
        public const int TimelineTypeRandomHits = 1;

        /// <summary>DynamicTimelineParam：最小段数, 最大段数(含), HitActionId, 段间隔 ms, HitEffectId。</summary>
        public const int RandomParamMinCount = 0;
        public const int RandomParamMaxCount = 1;
        public const int RandomParamHitActionId = 2;
        public const int RandomParamIntervalMs = 3;
        public const int RandomParamHitEffectId = 4;
        public const int RandomParamLength = 5;

        /// <summary>动态轴随机段数 HUD 跳字使用的特殊颜色档位（1～3，对应 HudAnimeAttribute.SpecialColor1/2/3）。</summary>
        public const int DynamicTimelineTipSpecialColorIndex = 1;

        public static bool IsRandomTimeline(CastConfig config)
        {
            return config != null && config.DynamicTimelineType == TimelineTypeRandomHits;
        }

        /// <summary>
        /// 按配置随机段数，生成 HitAction / 时间点 / TimesDict。总时长与不可打断时间均为 count * intervalMs。
        /// </summary>
        public static bool TryBuildRandomTimeline(
            CastConfig config,
            out int hitCount,
            out int[] hitActions,
            out List<int> sortedTimes,
            out MultiMap<int, CastActionTimes> timesDict,
            out int totalMs,
            out int unBreakMs)
        {
            hitCount = 0;
            hitActions = null;
            sortedTimes = null;
            timesDict = null;
            totalMs = 0;
            unBreakMs = 0;

            if (config == null || !IsRandomTimeline(config))
            {
                return false;
            }

            int[] param = config.DynamicTimelineParam;
            if (param == null || param.Length < RandomParamLength)
            {
                Log.Error($"CastConfig {config.Id} DynamicTimelineType=1 但 DynamicTimelineParam 长度不足 {RandomParamLength}");
                return false;
            }

            int minCount = param[RandomParamMinCount];
            int maxCount = param[RandomParamMaxCount];
            if (maxCount < minCount)
            {
                (minCount, maxCount) = (maxCount, minCount);
            }

            if (minCount <= 0)
            {
                Log.Error($"CastConfig {config.Id} 动态时间轴最小段数须 > 0，当前 min={minCount}");
                return false;
            }

            int actionId = param[RandomParamHitActionId];
            int intervalMs = param[RandomParamIntervalMs];
            if (intervalMs <= 0)
            {
                Log.Error($"CastConfig {config.Id} 动态时间轴间隔须 > 0，当前 interval={intervalMs}");
                return false;
            }

            hitCount = RandomGenerator.RandomNumber(minCount, maxCount + 1);
            hitActions = new int[hitCount];
            sortedTimes = new List<int>(hitCount);
            timesDict = new MultiMap<int, CastActionTimes>();

            for (int i = 0; i < hitCount; i++)
            {
                hitActions[i] = actionId;
                int time = (i + 1) * intervalMs;
                sortedTimes.Add(time);
                timesDict.Add(time, new CastActionTimes { Index = i, IsSelfHit = false });
            }

            totalMs = hitCount * intervalMs;
            unBreakMs = totalMs;
            return true;
        }

        public static int GetRandomHitEffectId(CastConfig config)
        {
            if (config?.DynamicTimelineParam == null || config.DynamicTimelineParam.Length < RandomParamLength)
            {
                return 0;
            }

            return config.DynamicTimelineParam[RandomParamHitEffectId];
        }
    }
}