using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(AutoSkillComponent))]
    [FriendOf(typeof(XunLuoPathComponent))]
    public class AI_AutoSkill : AAIHandler
    {
        private const float AttackRangeM = 8f;
        private const float RobotChaseRangeM = 15f;
        private const int RobotCastFailRetryMs = 400;
        private const int RobotNoCastableSkillRetryMs = 1500;

        public override int Check(AIComponent aiComponent, AIConfig aiConfig)
        {
            Unit unit = aiComponent.GetParent<Unit>();
            if (unit == null)
            {
                return 1;
            }

            AutoSkillComponent autoSkill = unit.GetComponent<AutoSkillComponent>();
            if (autoSkill == null)
            {
                return 1;
            }

            if (aiConfig.NodeParams.Length == 0)
            {
                return 1;
            }

            if (unit.IsCasting() || unit.IsForbidMove())
            {
                return 1;
            }

            if (unit.IsRobot())
            {
                // 有敌人但放不出技能时须让出节点，由 AI_XunLuo 巡逻/追击（避免站桩）
                return IsRobotReadyToCastSkill(unit, aiConfig, autoSkill) ? 0 : 1;
            }

            if (TimeInfo.Instance.ServerNow() <= autoSkill.NextAttackTime)
            {
                return 1;
            }

            if (unit.IsForbidSkill())
            {
                return 1;
            }

            if (FindTarget(unit) == null)
            {
                return 1;
            }

            return 0;
        }

        public override int Update(AIComponent aiComponent, AIConfig aiConfig)
        {
            Unit unit = aiComponent.GetParent<Unit>();
            if (unit == null || aiConfig.NodeParams.Length == 0)
            {
                return 1;
            }

            AutoSkillComponent autoSkill = unit.GetComponent<AutoSkillComponent>();
            if (autoSkill == null)
            {
                return 1;
            }

            if (unit.IsCasting() || unit.IsForbidSkill())
            {
                return 1;
            }

            if (unit.IsForbidMove())
            {
                unit.GetComponent<MoveComponent>()?.Stop(false);
                return 1;
            }

            Unit target = FindTarget(unit);
            if (target == null)
            {
                if (unit.IsRobot() && !MonsterPatrolNodeParamHelper.UsesMonsterStylePatrol(unit) && TryRobotChase(unit))
                {
                    return 0;
                }

                return 1;
            }

            int[] nodeParams = aiConfig.NodeParams;
            bool skillPairFormat = AIAutoSkillNodeParamHelper.IsSkillPairFormat(nodeParams);

            bool monsterPatrolRobot = unit.IsRobot() && MonsterPatrolNodeParamHelper.UsesMonsterStylePatrol(unit);
            if (unit.IsRobot())
            {
                if (!IsRobotReadyToCastSkill(unit, aiConfig, autoSkill))
                {
                    return 1;
                }
            }
            else if (TimeInfo.Instance.ServerNow() <= autoSkill.NextAttackTime || unit.IsForbidSkill())
            {
                return 1;
            }

            XunLuoPathComponent path = unit.GetComponent<XunLuoPathComponent>();
            if (path != null)
            {
                path.PatrolPhase = 0;
                if (!unit.IsRobot())
                {
                    path.NextMoveTime = TimeInfo.Instance.ServerNow() + RandomGenerator.RandomNumber(5 * 1000, 8 * 1000);
                }
            }

            unit.TryBreakCastingBeforeCast();
            if (skillPairFormat)
            {
                int skillConfigId;
                int castConfigId;
                if (unit.IsRobot())
                {
                    if (!AIAutoSkillNodeParamHelper.TryPickCastableSkill(unit, target, nodeParams, out skillConfigId, out castConfigId))
                    {
                        if (!monsterPatrolRobot)
                        {
                            autoSkill.NextAttackTime = TimeInfo.Instance.ServerNow() + RobotNoCastableSkillRetryMs;
                        }

                        return monsterPatrolRobot ? 1 : 0;
                    }
                }
                else
                {
                    skillConfigId = AIAutoSkillNodeParamHelper.PickRandomSkillConfigId(nodeParams);
                    int err = SkillConfigHelper.TryResolveCastOnSkillInput(unit, skillConfigId, target.Id, out castConfigId);
                    if (err != ErrorCode.ERR_Success)
                    {
                        return 1;
                    }
                }

                int castErr = unit.CreateAndCast(castConfigId, target.Id, target.Position, true, checkLearned: false,
                    skillConfigIdHint: skillConfigId);
                if (castErr != ErrorCode.ERR_Success)
                {
                    if (unit.IsRobot())
                    {
                        ScheduleRobotCastRetry(autoSkill, castErr, monsterPatrolRobot);
                        return monsterPatrolRobot ? 1 : 0;
                    }

                    return 1;
                }
            }
            else
            {
                int castConfigId = RandomGenerator.RandomArray(nodeParams);
                int castErr = unit.CreateAndCast(castConfigId, target.Id, target.Position, true);
                if (castErr != ErrorCode.ERR_Success)
                {
                    if (unit.IsRobot())
                    {
                        ScheduleRobotCastRetry(autoSkill, castErr, monsterPatrolRobot);
                        return monsterPatrolRobot ? 1 : 0;
                    }

                    return 1;
                }
            }

            if (!unit.IsRobot())
            {
                autoSkill.NextAttackTime = TimeInfo.Instance.ServerNow() + RandomGenerator.RandomNumber(2500, 4500);
            }

            return 1;
        }

        private static void ScheduleRobotCastRetry(AutoSkillComponent autoSkill, int castErr, bool monsterPatrolRobot)
        {
            if (monsterPatrolRobot && castErr == ErrorCode.ERR_CastPreSpNotEnough)
            {
                return;
            }

            autoSkill.NextAttackTime = TimeInfo.Instance.ServerNow() + RobotCastFailRetryMs;
        }

        /// <summary>8m 内有目标且 CD/蓝量等满足，才抢 AI 节点施法；否则一直巡逻。</summary>
        private static bool IsRobotReadyToCastSkill(Unit unit, AIConfig aiConfig, AutoSkillComponent autoSkill)
        {
            if (unit.IsCasting() || unit.IsForbidSkill() || unit.IsForbidMove())
            {
                return false;
            }

            if (TimeInfo.Instance.ServerNow() <= autoSkill.NextAttackTime)
            {
                return false;
            }

            if (aiConfig.NodeParams == null || aiConfig.NodeParams.Length == 0)
            {
                return false;
            }

            Unit target = FindTarget(unit);
            if (target == null)
            {
                return false;
            }

            if (!AIAutoSkillNodeParamHelper.IsSkillPairFormat(aiConfig.NodeParams))
            {
                return true;
            }

            return AIAutoSkillNodeParamHelper.TryPickCastableSkill(unit, target, aiConfig.NodeParams, out _, out _);
        }

        private static Unit FindTarget(Unit selfUnit, float attackRange = AttackRangeM)
        {
            return AIHostileTargetHelper.FindNearestHostile(selfUnit, attackRange);
        }

        private static bool TryRobotChase(Unit unit)
        {
            Unit hostile = AIHostileTargetHelper.FindNearestHostile(unit, RobotChaseRangeM);
            if (hostile == null)
            {
                return false;
            }

            float attackRangeSqr = AttackRangeM * AttackRangeM;
            if (math.lengthsq(hostile.Position - unit.Position) <= attackRangeSqr)
            {
                return true;
            }

            MoveComponent move = unit.GetComponent<MoveComponent>();
            if (move != null && !move.IsArrived())
            {
                return true;
            }

            float3 dest = unit.ResolveSnapNavMeshDestination(hostile.Position, snapNavMesh: true);
            unit.FindPathMoveToAsync(dest).Coroutine();
            return true;
        }
    }
}
