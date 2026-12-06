using Unity.Mathematics;

namespace ET.Server
{
    /// <summary>
    /// 压测机器人：与怪物共用 AI 管线（Unit 上挂 AIComponent + AIConfig 多节点）。
    /// </summary>
    [FriendOf(typeof(MonsterPatrolComponent))]
    public static class PressureRobotAiSetupHelper
    {
        public static void Setup(Unit unit, int aiConfigId, float3 patrolCenter)
        {
            if (MonsterAiConfigHelper.IsMonsterOnlyAiGroup(aiConfigId))
            {
                Log.Error($"[Robot] 不可使用怪物专用 AIConfigId: {aiConfigId} unit={unit.Id}");
                return;
            }

            if (!AIConfigCategory.Instance.AIConfigs.ContainsKey(aiConfigId))
            {
                Log.Error($"[Robot] AIConfigId 不存在: {aiConfigId} unit={unit.Id}");
                return;
            }

            foreach (AIConfig node in AIConfigCategory.Instance.GetAI(aiConfigId).Values)
            {
                switch (node.Name)
                {
                    case "AI_XunLuo":
                    case "AI_Monster_XunLuo":
                        InitRobotPatrol(unit, patrolCenter, node);
                        break;
                    case "AI_AutoSkill":
                        if (unit.GetComponent<AutoSkillComponent>() == null)
                        {
                            unit.AddComponent<AutoSkillComponent>();
                        }

                        AIAutoSkillNodeParamHelper.ApplySkillLevels(unit, node.NodeParams);
                        break;
                }
            }

            unit.AddComponent<AIComponent, int>(aiConfigId);
            Log.Console($"[Robot] 挂载 AIComponent aiConfigId={aiConfigId} unit={unit.Id} nodes={AIConfigCategory.Instance.GetAI(aiConfigId).Count}");
        }

        private static void InitRobotPatrol(Unit unit, float3 center, AIConfig node)
        {
            if (!MonsterPatrolNodeParamHelper.HasPatrolParams(node.NodeParams))
            {
                Log.Error(
                    $"[Robot] 巡逻节点 {node.Name} 须配置 NodeParams（A,B,C[,D,E,F,G]），与 AI_Monster_XunLuo 相同；unit={unit.Id} aiNode={node.Id}");
                return;
            }

            MonsterPatrolNodeParamHelper.Apply(unit, center, node.NodeParams);
            MonsterPatrolComponent patrol = unit.GetComponent<MonsterPatrolComponent>();
            Log.Console(
                $"[Robot] 巡逻表参数 A半径={patrol.PatrolRadiusM:F1}m C追击={patrol.ChaseEnabled} D警戒={patrol.AlertRangeM:F1}m unit={unit.Id} node={node.Name}");
        }
    }
}
