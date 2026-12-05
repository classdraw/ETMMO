using Unity.Mathematics;

namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class C2M_GMCreateMonsterHandler : MessageLocationHandler<Unit, C2M_GMCreateMonster, M2C_GMCreateMonster>
    {
        /// <summary>贴近玩家刷怪的前后间距（世界单位）。</summary>
        private const float NearPlayerSpawnOffset = 1f;

        /// <summary>与玩家距离不超过此值时，按「前/后」相对刷怪（服务端权威坐标）。</summary>
        private const float NearPlayerHintMaxDistance = 6f;

        protected override async ETTask Run(Unit unit, C2M_GMCreateMonster request, M2C_GMCreateMonster response)
        {
            if (request.MonsterConfigId <= 0)
            {
                response.Error = ErrorCode.ERR_CastConfigError;
                response.Message = "怪物配置 Id 无效";
                return;
            }

            MonsterMapComponent monsterMap = unit.Scene().GetComponent<MonsterMapComponent>();
            if (monsterMap == null)
            {
                response.Error = ErrorCode.ERR_CastConfigError;
                response.Message = "当前地图无 MonsterMapComponent";
                return;
            }

            float3 spawnPos = ResolveSpawnPosition(unit, request);
            Unit monster = monsterMap.CreateMonsterAt(request.MonsterConfigId, spawnPos, unit, request.FactionId);
            if (monster == null)
            {
                response.Error = ErrorCode.ERR_CastConfigError;
                response.Message = $"创建失败，请检查 MonsterConfig Id={request.MonsterConfigId}";
                return;
            }

            response.UnitId = monster.Id;
            response.Message = $"已创建怪物 unitId={monster.Id} 阵营={CampHelper.GetFactionId(monster)}";
            await ETTask.CompletedTask;
        }

        private static float3 ResolveSpawnPosition(Unit unit, C2M_GMCreateMonster request)
        {
            float3 flatDelta = request.Position - unit.Position;
            flatDelta.y = 0;
            float dist = math.length(flatDelta);

            if (dist > NearPlayerHintMaxDistance)
            {
                return request.Position;
            }

            float3 dir;
            if (dist > 0.05f)
            {
                dir = flatDelta / dist;
            }
            else
            {
                dir = GetUnitFlatForward(unit);
            }

            float3 offset = dir * NearPlayerSpawnOffset;
            return request.IsHostile ? unit.Position + offset : unit.Position - offset;
        }

        private static float3 GetUnitFlatForward(Unit unit)
        {
            float3 forward = unit.Forward;
            if (math.lengthsq(forward) < 1e-6f)
            {
                return new float3(0f, 0f, 1f);
            }

            return math.normalize(new float3(forward.x, 0f, forward.z));
        }
    }
}