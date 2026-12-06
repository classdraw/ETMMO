namespace ET.Server
{
    [FriendOfAttribute(typeof(ET.AIComponent))]    /// <summary>
                                                   /// AI_AutoSkill NodeParams（SkillConfig.Id + 等级）：
                                                   /// Excel 填 <c>1,1;2,1</c>（分号分隔不同技能，逗号为技能Id与等级），导表后为 <c>[1,1,2,1]</c>。
                                                   /// 兼容旧表仅填 CastConfigId（如单个 66002，非成对技能格式）。
                                                   /// </summary>
    public static class AIAutoSkillNodeParamHelper
    {
        public static bool IsSkillPairFormat(int[] nodeParams)
        {
            if (nodeParams == null || nodeParams.Length < 2 || nodeParams.Length % 2 != 0)
            {
                return false;
            }

            for (int i = 0; i < nodeParams.Length; i += 2)
            {
                int skillConfigId = nodeParams[i];
                int level = nodeParams[i + 1];
                if (!SkillConfigCategory.Instance.Contain(skillConfigId))
                {
                    return false;
                }

                if (level < SkillStatusComponentSystem.DefaultSkillLevel)
                {
                    return false;
                }
            }

            return true;
        }

        public static void ApplySkillLevels(Unit unit, int[] nodeParams)
        {
            if (!IsSkillPairFormat(nodeParams))
            {
                return;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null)
            {
                return;
            }

            for (int i = 0; i < nodeParams.Length; i += 2)
            {
                skillStatus.SetSkillLevel(nodeParams[i], nodeParams[i + 1]);
            }
        }

        public static int PickRandomSkillConfigId(int[] nodeParams)
        {
            int pairCount = nodeParams.Length / 2;
            int pairIndex = RandomGenerator.RandomNumber(0, pairCount);
            return nodeParams[pairIndex * 2];
        }

        /// <summary>随机顺序挑选一个已转好 CD、且能对该目标施放的技能（压测机器人与玩家共用表 CD）。</summary>
        public static bool TryPickCastableSkill(Unit unit, Unit target, int[] nodeParams, out int skillConfigId, out int castConfigId)
        {
            skillConfigId = 0;
            castConfigId = 0;
            if (unit == null || target == null || !IsSkillPairFormat(nodeParams))
            {
                return false;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null)
            {
                return false;
            }

            int pairCount = nodeParams.Length / 2;
            int start = RandomGenerator.RandomNumber(0, pairCount);
            for (int k = 0; k < pairCount; k++)
            {
                int pairIndex = (start + k) % pairCount;
                int candidateSkillId = nodeParams[pairIndex * 2];
                if (skillStatus.CanCastSkill(candidateSkillId, checkLearned: false) != ErrorCode.ERR_Success)
                {
                    continue;
                }

                int err = SkillConfigHelper.TryResolveCastOnSkillInput(unit, candidateSkillId, target.Id, out int candidateCastId);
                if (err != ErrorCode.ERR_Success)
                {
                    continue;
                }

                SkillConfig skillConfig = SkillConfigCategory.Instance.Get(candidateSkillId);
                int skillLevel = skillStatus.GetSkillLevel(candidateSkillId);
                if (SkillFunctionHelper.IsFuncConfigured(skillConfig.CheckFunc))
                {
                    if (SkillFunctionHelper.ValidateCheckFunc(unit, candidateSkillId, skillConfig.CheckFunc) != ErrorCode.ERR_Success)
                    {
                        continue;
                    }
                }

                if (SkillFunctionHelper.IsFuncConfigured(skillConfig.ConsumeFunc))
                {
                    if (SkillFunctionHelper.ValidateConsumeFunc(unit, candidateSkillId, skillConfig.ConsumeFunc, skillLevel) !=
                        ErrorCode.ERR_Success)
                    {
                        continue;
                    }
                }

                skillConfigId = candidateSkillId;
                castConfigId = candidateCastId;
                return true;
            }

            return false;
        }

        private const float RobotAutoSkillRangeM = 8f;

        public static bool TryGetAutoSkillNodeParams(Unit unit, out int[] nodeParams)
        {
            nodeParams = null;
            if (unit == null || !unit.IsRobot())
            {
                return false;
            }

            AIComponent ai = unit.GetComponent<AIComponent>();
            if (ai == null || !AIConfigCategory.Instance.AIConfigs.TryGetValue(ai.AIConfigId, out var nodes))
            {
                return false;
            }

            foreach (AIConfig node in nodes.Values)
            {
                if (node.Name == "AI_AutoSkill" && node.NodeParams != null && node.NodeParams.Length > 0)
                {
                    nodeParams = node.NodeParams;
                    return true;
                }
            }

            return false;
        }

        /// <summary>施法距离内有毒敌对且至少一个技能蓝量/CD 等可施放（否则巡逻即可）。</summary>
        public static bool RobotCanCastAtNearestHostile(Unit unit)
        {
            if (!TryGetAutoSkillNodeParams(unit, out int[] nodeParams))
            {
                return false;
            }

            Unit target = AIHostileTargetHelper.FindNearestHostile(unit, RobotAutoSkillRangeM);
            if (target == null)
            {
                return false;
            }

            if (!IsSkillPairFormat(nodeParams))
            {
                return true;
            }

            return TryPickCastableSkill(unit, target, nodeParams, out _, out _);
        }
    }
}