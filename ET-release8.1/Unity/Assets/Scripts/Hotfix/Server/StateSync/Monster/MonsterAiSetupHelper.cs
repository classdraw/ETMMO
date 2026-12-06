using Unity.Mathematics;

namespace ET.Server
{
    /// <summary>怪物 AI：仅怪物单位 + 仅怪物专用 AIConfig 组（AI_Monster_* 节点）。</summary>
    [FriendOf(typeof(MonsterPatrolComponent))]
    public static class MonsterAiSetupHelper
    {
        public static void Setup(Unit unit, int aiConfigId, float3 spawnPos)
        {
            if (aiConfigId <= 0)
            {
                return;
            }

            if (!unit.IsMonster())
            {
                Log.Error($"[Monster] 非怪物单位不可挂怪物 AI: unit={unit.Id} type={unit.Type()} aiConfigId={aiConfigId}");
                return;
            }

            if (!MonsterAiConfigHelper.IsMonsterOnlyAiGroup(aiConfigId))
            {
                Log.Error($"[Monster] AIConfigId 不是怪物专用组（须全部为 {MonsterAiConfigHelper.MonsterNodeNamePrefix}* 节点）: aiConfigId={aiConfigId} unit={unit.Id}");
                return;
            }

            if (!AIConfigCategory.Instance.AIConfigs.ContainsKey(aiConfigId))
            {
                Log.Error($"[Monster] AIConfigId 不存在: {aiConfigId} unit={unit.Id}");
                return;
            }

            foreach (AIConfig node in AIConfigCategory.Instance.GetAI(aiConfigId).Values)
            {
                switch (node.Name)
                {
                    case "AI_Monster_XunLuo":
                        InitMonsterXunLuo(unit, spawnPos, node);
                        break;
                    default:
                        Log.Error($"[Monster] 未实现的 AI 节点: {node.Name} aiConfigId={aiConfigId}");
                        break;
                }
            }

            unit.AddComponent<AIComponent, int>(aiConfigId);
        }

        /// <summary>
        /// A 巡逻距离、B 巡逻间隔、C 是否追击、D 警戒范围、E 追击范围、F 追击休息、G 最近距离；
        /// A/B/D/E/F/G 配置 /1000；C=0 时 D～G 按 0。
        /// </summary>
        private static void InitMonsterXunLuo(Unit unit, float3 spawnCenter, AIConfig node)
        {
            MonsterPatrolNodeParamHelper.Apply(unit, spawnCenter, node.NodeParams);
        }
    }
}
