using Unity.Mathematics;

namespace ET.Server
{
    public static class RobotSpawnHelper
    {
        public const int DefaultGameZone = 1;

        public static void LogUsage()
        {
            Log.Console(
                $"命令: Run {RobotCaseType.AutoSkill} <数量> <地图ConfigId> [x y z]\n" +
                $"示例: Run {RobotCaseType.AutoSkill} 10 10001\n" +
                $"示例: Run {RobotCaseType.AutoSkill} 1 10001 76 0 -51\n" +
                $"单位 {RobotUnitHelper.RobotUnitConfigId}，AI {RobotUnitHelper.PressureAiConfigId}");
        }

        public static bool TryParseAutoSkillArgs(string commandLine, out int count, out int mapConfigId, out RobotSpawnContext ctx)
        {
            count = 0;
            mapConfigId = 0;
            ctx = default;
            string[] strs = commandLine.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (strs.Length < 4 || strs[0] != "Run" || strs[1] != RobotCaseType.AutoSkill.ToString())
            {
                return false;
            }

            if (!int.TryParse(strs[2], out count) || !int.TryParse(strs[3], out mapConfigId))
            {
                return false;
            }

            if (count <= 0 || mapConfigId < 10001)
            {
                return false;
            }

            ctx = BuildSpawnContext(mapConfigId);

            if (strs.Length >= 7)
            {
                if (!float.TryParse(strs[4], out float x) || !float.TryParse(strs[5], out float y) ||
                    !float.TryParse(strs[6], out float z))
                {
                    return false;
                }

                ctx.BaseX = x;
                ctx.BaseY = y;
                ctx.BaseZ = z;
                ctx.RadiusMm = 0;
            }

            return true;
        }

        public static RobotSpawnContext BuildSpawnContext(int mapConfigId)
        {
            MapConfig mapConfig = MapConfigCategory.Instance.Get(mapConfigId);
            Log.Console(
                $"[Robot] 地图 mapConfigId={mapConfigId} ({mapConfig.LogicName}) 出生=({RobotUnitHelper.RobotSpawnBaseX},{RobotUnitHelper.RobotSpawnBaseY},{RobotUnitHelper.RobotSpawnBaseZ})");
            return new RobotSpawnContext
            {
                MapConfigId = mapConfigId,
                AiConfigId = RobotUnitHelper.PressureAiConfigId,
                BaseX = RobotUnitHelper.RobotSpawnBaseX,
                BaseY = RobotUnitHelper.RobotSpawnBaseY,
                BaseZ = RobotUnitHelper.RobotSpawnBaseZ,
                RadiusMm = RobotUnitHelper.RobotSpawnRadiusMm,
            };
        }

        public static float3 RandomSpawnPosition(RobotSpawnContext ctx)
        {
            return RandomPositionAround(ctx.BaseX, ctx.BaseY, ctx.BaseZ, ctx.RadiusMm);
        }

        public static float3 RandomPositionAround(float baseX, float baseY, float baseZ, int radiusMm)
        {
            float dx = radiusMm <= 0 ? 0f : RandomGenerator.RandomNumber(-radiusMm, radiusMm) / 1000f;
            float dz = radiusMm <= 0 ? 0f : RandomGenerator.RandomNumber(-radiusMm, radiusMm) / 1000f;
            return new float3(baseX + dx, baseY, baseZ + dz);
        }

        /// <summary>向地图服 Inner 批量刷压测 Robot（9101 + AIComponent）。</summary>
        public static async ETTask<int> SpawnPressureRobotsAsync(Scene root, RobotSpawnContext ctx, int count)
        {
            (int errno, ActorId mapActorId) = await MapManagerHelper.GetMapActorId(root, ctx.MapConfigId, 0, DefaultGameZone);
            if (errno != ErrorCode.ERR_Success)
            {
                Log.Console($"[Robot] 获取地图分线失败 map={ctx.MapConfigId} err={errno}");
                return 0;
            }

            Log.Console($"[Robot] 刷怪中心=({ctx.BaseX},{ctx.BaseY},{ctx.BaseZ}) radiusMm={ctx.RadiusMm} count={count}");

            O2M_RobotSpawnPressureMonstersRequest request = O2M_RobotSpawnPressureMonstersRequest.Create();
            request.MonsterConfigId = ctx.AiConfigId;
            request.Count = count;
            request.BaseX = ctx.BaseX;
            request.BaseY = ctx.BaseY;
            request.BaseZ = ctx.BaseZ;
            request.RadiusMm = ctx.RadiusMm;

            M2O_RobotSpawnPressureMonstersResponse response =
                await root.GetComponent<MessageSender>().Call(mapActorId, request) as M2O_RobotSpawnPressureMonstersResponse;
            if (response == null || response.Error != ErrorCode.ERR_Success)
            {
                int err = response?.Error ?? ErrorCode.ERR_None;
                Log.Console($"[Robot] 刷 Robot 失败 map={ctx.MapConfigId} err={err} msg={response?.Message}");
                return 0;
            }

            return response.SpawnedCount;
        }
    }
}