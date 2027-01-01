using System.Collections.Generic;

namespace ET.Server
{
    [FriendOf(typeof(Cast))]
    public static class CastTimelineSystem
    {
        /// <summary>
        /// 时间轴类型二选一：<see cref="CastDynamicTimelineHelper.TimelineTypeStatic"/> 或随机段；
        /// <see cref="CastConfig.ScaleTimelineByAtkSpeed"/> 仅在生成之后做攻速缩放，与类型互不替代。
        /// </summary>
        public static void ResolveRuntimeTimeline(this Cast cast)
        {
            CastConfig config = cast.Config;
            cast.UseDynamicTimeline = false;
            cast.RuntimeHitActions = null;
            cast.ScaleTimelineByAtkSpeed = config.ScaleTimelineByAtkSpeed;
            cast.EffectiveTotalTime = config.TotalTime;
            cast.EffectiveUnBreakTime = config.UnBreakTime;
            cast.PlayDurationMs = config.TotalTime;
            cast.EffectiveTimes.Clear();
            cast.EffectiveTimesDict.Clear();

            int timelineBaseTotalMs = config.TotalTime;
            int timelineBaseUnBreakMs = config.UnBreakTime;
            List<int> generatedTimes = null;
            MultiMap<int, CastActionTimes> generatedDict = null;

            if (CastDynamicTimelineHelper.TryBuildRandomTimeline(
                    config,
                    out int _,
                    out int[] hitActions,
                    out List<int> dynamicTimes,
                    out MultiMap<int, CastActionTimes> dynamicDict,
                    out int randomTotalMs,
                    out int randomUnBreakMs))
            {
                cast.UseDynamicTimeline = true;
                cast.RuntimeHitActions = hitActions;
                timelineBaseTotalMs = randomTotalMs;
                timelineBaseUnBreakMs = randomUnBreakMs;
                generatedTimes = dynamicTimes;
                generatedDict = dynamicDict;
            }

            if (config.ScaleTimelineByAtkSpeed)
            {
                Unit caster = cast.Caster;
                int attackIntervalMs = CastTimelineHelper.GetUnitAttackIntervalMs(caster);

                if (cast.UseDynamicTimeline)
                {
                    CastTimelineHelper.ResolveScaledRuntimeTimeline(
                        timelineBaseTotalMs,
                        timelineBaseUnBreakMs,
                        generatedTimes,
                        generatedDict,
                        attackIntervalMs,
                        cast.EffectiveTimes,
                        cast.EffectiveTimesDict,
                        out int totalMs,
                        out int unBreakMs);

                    cast.EffectiveTotalTime = totalMs;
                    cast.EffectiveUnBreakTime = unBreakMs;
                    cast.PlayDurationMs = totalMs;
                }
                else
                {
                    CastTimelineHelper.ResolveScaledTimeline(
                        config,
                        attackIntervalMs,
                        out int totalMs,
                        out int unBreakMs,
                        cast.EffectiveTimes,
                        cast.EffectiveTimesDict);

                    cast.EffectiveTotalTime = totalMs;
                    cast.EffectiveUnBreakTime = unBreakMs;
                    cast.PlayDurationMs = totalMs;
                }

                return;
            }

            if (cast.UseDynamicTimeline)
            {
                CopyTimeline(generatedTimes, generatedDict, cast.EffectiveTimes, cast.EffectiveTimesDict);
                cast.EffectiveTotalTime = timelineBaseTotalMs;
                cast.EffectiveUnBreakTime = timelineBaseUnBreakMs;
                cast.PlayDurationMs = timelineBaseTotalMs;
            }
        }

        private static void CopyTimeline(
            List<int> sourceTimes,
            MultiMap<int, CastActionTimes> sourceDict,
            List<int> destTimes,
            MultiMap<int, CastActionTimes> destDict)
        {
            if (sourceTimes == null || sourceDict == null)
            {
                return;
            }

            destTimes.AddRange(sourceTimes);
            foreach (KeyValuePair<int, List<CastActionTimes>> kv in sourceDict)
            {
                foreach (CastActionTimes item in kv.Value)
                {
                    destDict.Add(kv.Key, item);
                }
            }
        }

        public static int GetRuntimeTotalTime(this Cast cast)
        {
            if (cast.UseDynamicTimeline || cast.ScaleTimelineByAtkSpeed)
            {
                return cast.EffectiveTotalTime;
            }

            return cast.Config.TotalTime;
        }

        public static int GetRuntimeUnBreakTime(this Cast cast)
        {
            if (cast.UseDynamicTimeline || cast.ScaleTimelineByAtkSpeed)
            {
                return cast.EffectiveUnBreakTime;
            }

            return cast.Config.UnBreakTime;
        }
    }
}