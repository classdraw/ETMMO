using Unity.Mathematics;

namespace ET.Client
{
    public static class MonsterHelper
    {
        /// <summary>
        /// GM：创建怪物。<paramref name="spawnInFront"/> 仅影响贴身刷怪前后方位；
        /// <paramref name="factionId"/> 0=与玩家同阵营，&gt;0=指定阵营。
        /// </summary>
        public static async ETTask GMCreateMonster(Scene root, float3 position, int monsterConfigId, bool spawnInFront, int factionId = 0)
        {
            if (monsterConfigId <= 0)
            {
                Log.Warning("GMCreateMonster：怪物 Id 须大于 0");
                return;
            }

            if (!MonsterConfigCategory.Instance.Contain(monsterConfigId))
            {
                Log.Warning($"GMCreateMonster：MonsterConfig 不存在 id={monsterConfigId}");
                return;
            }

            C2M_GMCreateMonster request = C2M_GMCreateMonster.Create();
            request.MonsterConfigId = monsterConfigId;
            request.Position = position;
            request.IsHostile = spawnInFront;
            request.FactionId = factionId;
            M2C_GMCreateMonster response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMCreateMonster;
            if (response == null)
            {
                Log.Warning("GMCreateMonster 无响应");
                return;
            }

            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? $"创建怪物成功 unitId={response.UnitId}");
            }
            else
            {
                Log.Warning($"GMCreateMonster 失败 Error={response.Error} {response.Message}");
            }
        }
    }
}