namespace ET.Server
{
    [FriendOf(typeof(Cast))]
    public static class CastTimelineSystem
    {
        public static void ResolveRuntimeTimeline(this Cast cast)
        {
            CastConfig config = cast.Config;
            cast.ScaleTimelineByAtkSpeed = config.ScaleTimelineByAtkSpeed;
            cast.EffectiveTotalTime = config.TotalTime;
            cast.EffectiveUnBreakTime = config.UnBreakTime;
            cast.PlayDurationMs = config.TotalTime;
            cast.EffectiveTimes.Clear();
            cast.EffectiveTimesDict.Clear();

            if (!config.ScaleTimelineByAtkSpeed)
            {
                return;
            }

            Unit caster = cast.Caster;
            int attackIntervalMs = CastTimelineHelper.GetUnitAttackIntervalMs(caster);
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

        public static int GetRuntimeTotalTime(this Cast cast)
        {
            return cast.ScaleTimelineByAtkSpeed ? cast.EffectiveTotalTime : cast.Config.TotalTime;
        }

        public static int GetRuntimeUnBreakTime(this Cast cast)
        {
            return cast.ScaleTimelineByAtkSpeed ? cast.EffectiveUnBreakTime : cast.Config.UnBreakTime;
        }
    }
}