using Unity.Mathematics;

namespace ET.Server
{
    /// <summary>
    /// 怪物 / 压测机器人巡逻表参数（与 Excel 注释 A～G 一致）。
    /// A 巡逻半径、B 巡逻间隔、C 是否追击、D 警戒、E 脱战、F 追击休息、G 最近停靠；A/B/D/E/F/G 填 mm，B/F 亦表示毫秒量级配置。
    /// </summary>
    [FriendOf(typeof(MonsterPatrolComponent))]
    public static class MonsterPatrolNodeParamHelper
    {
        public static void Apply(Unit unit, float3 spawnCenter, int[] nodeParams)
        {
            if (unit == null || nodeParams == null || nodeParams.Length == 0)
            {
                return;
            }

            int paramA = (int)nodeParams[0];
            int paramB = nodeParams.Length > 1 ? (int)nodeParams[1] : 1000;
            int paramC = nodeParams.Length > 2 ? (int)nodeParams[2] : 0;
            int paramD = 0;
            int paramE = 0;
            int paramF = 0;
            int paramG = 0;
            if (paramC == 1)
            {
                paramD = nodeParams.Length > 3 ? (int)nodeParams[3] : 0;
                paramE = nodeParams.Length > 4 ? (int)nodeParams[4] : 0;
                paramF = nodeParams.Length > 5 ? (int)nodeParams[5] : 0;
                paramG = nodeParams.Length > 6 ? (int)nodeParams[6] : 0;
            }

            MonsterPatrolComponent patrol = unit.GetComponent<MonsterPatrolComponent>() ?? unit.AddComponent<MonsterPatrolComponent>();
            patrol.SpawnCenter = spawnCenter;
            patrol.PatrolRadiusM = paramA / 1000f;
            patrol.PatrolIntervalMs = ConfigTimeToMs(paramB);
            patrol.ChaseEnabled = paramC == 1;
            patrol.AlertRangeM = paramC == 1 ? paramD / 1000f : 0f;
            patrol.ChaseRangeM = paramC == 1 ? paramE / 1000f : 0f;
            patrol.ChaseRestMs = paramC == 1 ? ConfigTimeToMs(paramF) : 0;
            patrol.ChaseMinDistanceM = paramC == 1 ? paramG / 1000f : 0f;
            patrol.PatrolPhase = 0;
            patrol.MoveIntent = 0;
            patrol.ChaseTargetId = 0;
            patrol.NextMoveTime = TimeInfo.Instance.ServerNow();
        }

        public static bool HasPatrolParams(int[] nodeParams)
        {
            return nodeParams != null && nodeParams.Length > 0;
        }

        public static bool UsesMonsterStylePatrol(Unit unit)
        {
            MonsterPatrolComponent patrol = unit?.GetComponent<MonsterPatrolComponent>();
            return patrol != null && patrol.PatrolRadiusM > 0f;
        }

        private static int ConfigTimeToMs(int configValue)
        {
            return (int)(configValue / 1000f * 1000f);
        }
    }
}