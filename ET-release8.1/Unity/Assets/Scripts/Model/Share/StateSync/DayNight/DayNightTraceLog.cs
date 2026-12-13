namespace ET
{
    public static class DayNightTraceLog
    {
        /// <summary>客户端：时段 + 表盘时间 + 平行光颜色强度变化（仅一条）。</summary>
        public static void ClientLightingChange(int serverPhase, int gameDayTimeSeconds, float fromR, float fromG, float fromB, float fromIntensity,
            float toR, float toG, float toB, float toIntensity)
        {
            Log.Info(
                $"[DayNight] {(DayNightPhase)serverPhase}({serverPhase}) {DayNightCycleHelper.FormatGameTime(gameDayTimeSeconds)} " +
                $"颜色({fromR:F2},{fromG:F2},{fromB:F2})强度{fromIntensity:F2} -> ({toR:F2},{toG:F2},{toB:F2})强度{toIntensity:F2}");
        }

        public static void ServerPhaseChange(string source, int prevValue, int nextValue, int gameDayTimeSeconds)
        {
        }
    }
}