namespace ET.Server
{
    /// <summary>控制台 Run 3：在指定地图刷压测 Robot。</summary>
    [Invoke(RobotCaseType.AutoSkill)]
    [FriendOf(typeof(RobotCase))]
    public class RobotCase_AutoSkill : ARobotCase
    {
        protected override async ETTask Run(RobotCase robotCase)
        {
            if (!RobotSpawnHelper.TryParseAutoSkillArgs(robotCase.CommandLine, out int count, out int mapConfigId, out RobotSpawnContext ctx))
            {
                RobotSpawnHelper.LogUsage();
                return;
            }

            RobotUnitHelper.TryGetPressureAutoCastConfigId(out int castConfigId);
            Log.Console(
                $"[Robot] Run 3 count={count} map={mapConfigId} pos=({ctx.BaseX},{ctx.BaseY},{ctx.BaseZ}) unit={RobotUnitHelper.RobotUnitConfigId} ai={ctx.AiConfigId} cast={castConfigId}");

            int spawned = await RobotSpawnHelper.SpawnPressureRobotsAsync(robotCase.Root(), ctx, count);
            Log.Console($"[Robot] 完成 spawned={spawned}/{count} map={mapConfigId}");
            await ETTask.CompletedTask;
        }
    }
}