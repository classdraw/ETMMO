using System;
using Unity.Mathematics;

namespace ET.Client
{
    public static class BattleHelper
    {
        /// <summary>GM 快捷键选目标：平面距离上限（毫米），5 米。</summary>
        public const int GmCastSelectRadiusMm = 5000;

        public static async ETTask GMCastSimple(Scene root, int skillConfigId)
        {
            Unit playerUnit=UnitHelper.GetMyUnitFromClientScene(root);
            if (playerUnit==null||playerUnit.IsDisposed)
            {
                Log.Console("主角玩家没有!!!");
                return;
            }

            if (playerUnit.IsForbidSkill())
            {
                Log.Console("禁止施法状态!!!");
                EventSystem.Instance.Publish(root.CurrentScene(), new CastError(){CasterId = playerUnit.Id});
                return;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                Log.Console($"SkillId {skillConfigId} 不存在!!!");
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            if (!TryBuildCastInput(root, playerUnit, skillConfig, 0, default, false, out long targetId, out float3 inputPos,
                    out string failReason))
            {
                Log.Console(failReason);
                return;
            }

            await CallGMTestCastAsync(root, playerUnit, skillConfigId, targetId, inputPos);
        }

        /// <summary>点选敌人普攻：本职业出生技能（如骑士 90 → Cast 67001），走正式 <see cref="C2M_CastInput"/>。</summary>
        public static async ETTask RequestBornSkillAttackOnTarget(Scene root, Unit targetUnit)
        {
            Unit playerUnit = UnitHelper.GetMyUnitFromClientScene(root);
            if (playerUnit == null || playerUnit.IsDisposed || targetUnit == null || targetUnit.IsDisposed)
            {
                return;
            }

            if (!CampHelper.IsHostile(playerUnit, targetUnit) || !targetUnit.IsBattleUnit())
            {
                return;
            }

            if (!SkillConfigLookup.TryGetBornEnemyTargetSkillId(playerUnit.ConfigId, out int skillConfigId))
            {
                return;
            }

            await RequestCastSkill(root, skillConfigId, targetUnit.Id);
        }

        /// <summary>正式施法：协议字段 CastConfigId 语义为 SkillConfig.Id。</summary>
        public static async ETTask RequestCastSkill(Scene root, int skillConfigId, long targetId = 0, float3 inputPosOverride = default,
            bool useInputPosOverride = false)
        {
            Unit playerUnit = UnitHelper.GetMyUnitFromClientScene(root);
            if (playerUnit == null || playerUnit.IsDisposed)
            {
                return;
            }

            if (playerUnit.IsForbidSkill())
            {
                EventSystem.Instance.Publish(root.CurrentScene(), new CastError() { CasterId = playerUnit.Id });
                return;
            }

            if (playerUnit.IsCasting())
            {
                return;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            ClientSkillStatusComponent skillStatus = playerUnit.GetComponent<ClientSkillStatusComponent>();
            if (skillStatus != null && skillStatus.GetSkillLevel(skillConfigId) < ClientSkillStatusComponentSystem.DefaultSkillLevel)
            {
                Log.Warning($"[Cast] 未学习技能 skillId={skillConfigId}");
                return;
            }

            if (skillStatus != null && skillStatus.IsCoolDown(skillConfigId))
            {
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            if (!TryBuildCastInput(root, playerUnit, skillConfig, targetId, inputPosOverride, useInputPosOverride,
                    out long resolvedTargetId, out float3 inputPos, out string failReason))
            {
                if (!string.IsNullOrEmpty(failReason))
                {
                    Log.Info($"[Cast] skillId={skillConfigId} {failReason}");
                }

                return;
            }

            C2M_CastInput request = C2M_CastInput.Create();
            request.CastConfigId = skillConfigId;
            request.TargetId = resolvedTargetId;
            request.InputPos = inputPos;
            M2C_CastInput response = await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_CastInput;
            if (response == null)
            {
                Log.Warning("[Cast] C2M_CastInput 无响应");
                return;
            }

            if (response.Error != ErrorCode.ERR_Success)
            {
                EventSystem.Instance.Publish(root.CurrentScene(), new CastError() { CasterId = playerUnit.Id });
            }
        }

        /// <summary>
        /// 朝角色真前方指定距离的坐标点释放技能（不选单位）。
        /// </summary>
        public static async ETTask GMCastForward(Scene root, int skillConfigId, float distance = 5f)
        {
            Unit playerUnit = UnitHelper.GetMyUnitFromClientScene(root);
            if (playerUnit == null || playerUnit.IsDisposed)
            {
                Log.Console("主角玩家没有!!!");
                return;
            }

            if (playerUnit.IsForbidSkill())
            {
                Log.Console("禁止施法状态!!!");
                EventSystem.Instance.Publish(root.CurrentScene(), new CastError() { CasterId = playerUnit.Id });
                return;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                Log.Console($"SkillId {skillConfigId} 不存在!!!");
                return;
            }

            float3 inputPos = playerUnit.Position + GetCardinalForward(playerUnit.Forward) * distance;
            inputPos.y = playerUnit.Position.y;

            await CallGMTestCastAsync(root, playerUnit, skillConfigId, 0, inputPos);
        }

        /// <summary>
        /// 按 SkillConfig.DisplaySelectType 构造施法输入（与 C2M_CastInput 一致：TargetId 即 InputUnitId）。
        /// <paramref name="preferredTargetId"/> 非 0 时优先使用点选目标（须满足阵营与战斗单位校验）。
        /// </summary>
        private static bool TryBuildCastInput(Scene root, Unit playerUnit, SkillConfig skillConfig, long preferredTargetId,
            float3 inputPosOverride, bool useInputPosOverride, out long targetId, out float3 inputPos, out string failReason)
        {
            targetId = 0;
            inputPos = playerUnit.Position;
            failReason = null;

            if (SkillJoystickSelectHelper.TryGetJoystickPositionCircleParam(skillConfig, out _, out _, out _))
            {
                if (!useInputPosOverride)
                {
                    failReason = $"未选定落点（skillId={skillConfig.Id}）";
                    return false;
                }

                targetId = 0;
                inputPos = inputPosOverride;
                inputPos.y = playerUnit.Position.y;
                return true;
            }

            if (SkillJoystickSelectHelper.TryGetJoystickFanParam(skillConfig, out _, out _))
            {
                return TryBuildJoystickFanCastInput(playerUnit, skillConfig, preferredTargetId, out targetId, out failReason);
            }

            int radiusMm = GmCastSelectRadiusMm;
            switch ((DisplaySelectType)skillConfig.DisplaySelectType)
            {
                case DisplaySelectType.Self:
                    return true;
                case DisplaySelectType.FriendlyTarget:
                {
                    if (TryResolvePreferredTarget(playerUnit, preferredTargetId, requireHostile: false, requireAlly: true,
                            out Unit preferred))
                    {
                        targetId = preferred.Id;
                        return true;
                    }

                    Unit targetUnit = GetNearestAllyBattleUnit(playerUnit, radiusMm);
                    if (targetUnit == null || targetUnit.IsDisposed)
                    {
                        failReason = $"5米内没有友军（skillId={skillConfig.Id}）!!!";
                        return false;
                    }

                    targetId = targetUnit.Id;
                    return true;
                }
                case DisplaySelectType.EnemyTarget:
                {
                    if (TryResolvePreferredTarget(playerUnit, preferredTargetId, requireHostile: true, requireAlly: false,
                            out Unit preferred))
                    {
                        targetId = preferred.Id;
                        return true;
                    }

                    Unit targetUnit = GetNearestHostileBattleUnit(playerUnit, radiusMm);
                    if (targetUnit == null || targetUnit.IsDisposed)
                    {
                        failReason = $"5米内没有敌人（skillId={skillConfig.Id}）!!!";
                        return false;
                    }

                    targetId = targetUnit.Id;
                    return true;
                }
                case DisplaySelectType.All:
                case DisplaySelectType.CampBranch:
                {
                    if (TryResolvePreferredTarget(playerUnit, preferredTargetId, requireHostile: false, requireAlly: false,
                            out Unit preferred))
                    {
                        targetId = preferred.Id;
                        return true;
                    }

                    // CampBranch 不能把「自己」当友方目标，否则永远走治疗 Cast；先其他友军，再敌人。
                    Unit targetUnit = GetNearestOtherAllyBattleUnit(playerUnit, radiusMm);
                    if (targetUnit == null || targetUnit.IsDisposed)
                    {
                        targetUnit = GetNearestHostileBattleUnit(playerUnit, radiusMm);
                    }

                    if (targetUnit == null || targetUnit.IsDisposed)
                    {
                        failReason = $"5米内没有友军或敌人（skillId={skillConfig.Id}）!!!";
                        return false;
                    }

                    targetId = targetUnit.Id;
                    return true;
                }
                default:
                    failReason = $"未知 DisplaySelectType: {skillConfig.DisplaySelectType}";
                    return false;
            }
        }

        /// <summary>遥感扇形技能：必须使用该次预览锁定的目标，不做 5 米最近兜底。</summary>
        private static bool TryBuildJoystickFanCastInput(Unit playerUnit, SkillConfig skillConfig, long preferredTargetId,
            out long targetId, out string failReason)
        {
            targetId = 0;
            failReason = null;

            if (preferredTargetId == 0)
            {
                failReason = $"扇形内无有效目标（skillId={skillConfig.Id}）";
                return false;
            }

            DisplaySelectType displayType = (DisplaySelectType)skillConfig.DisplaySelectType;
            if (displayType == DisplaySelectType.Self)
            {
                return true;
            }

            Unit preferred = null;
            bool resolved = displayType switch
            {
                DisplaySelectType.FriendlyTarget => TryResolvePreferredTarget(playerUnit, preferredTargetId, false, true,
                    out preferred),
                DisplaySelectType.EnemyTarget => TryResolvePreferredTarget(playerUnit, preferredTargetId, true, false,
                    out preferred),
                DisplaySelectType.All or DisplaySelectType.CampBranch => TryResolvePreferredTarget(playerUnit,
                    preferredTargetId, false, false, out preferred),
                _ => false,
            };

            if (!resolved || preferred == null || preferred.IsDisposed)
            {
                failReason = $"遥感选中的目标无效（skillId={skillConfig.Id}）";
                return false;
            }

            targetId = preferred.Id;
            return true;
        }

        private static bool TryResolvePreferredTarget(Unit playerUnit, long preferredTargetId, bool requireHostile, bool requireAlly,
            out Unit targetUnit)
        {
            targetUnit = null;
            if (preferredTargetId == 0)
            {
                return false;
            }

            targetUnit = playerUnit.Scene()?.GetComponent<UnitComponent>()?.Get(preferredTargetId);
            if (targetUnit == null || targetUnit.IsDisposed || !targetUnit.IsBattleUnit())
            {
                targetUnit = null;
                return false;
            }

            if (requireHostile && !CampHelper.IsHostile(playerUnit, targetUnit))
            {
                targetUnit = null;
                return false;
            }

            if (requireAlly && !CampHelper.IsAlly(playerUnit, targetUnit))
            {
                targetUnit = null;
                return false;
            }

            return true;
        }

        /// <summary>GM：当前角色 HP/SP 回满，无参数。</summary>
        public static async ETTask GMSetHPSPFull(Scene root)
        {
            C2M_GMSetHPSPFull request = C2M_GMSetHPSPFull.Create();
            M2C_GMSetHPSPFull response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMSetHPSPFull;
            if (response == null)
            {
                Log.Warning("GMSetHPSPFull 无响应");
                return;
            }

            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? "HP/SP 已满");
            }
            else
            {
                Log.Info($"回满 HP/SP 失败 Error={response.Error} {response.Message}");
            }
        }

        /// <summary>GM：清除当前角色全部技能 CD。</summary>
        public static async ETTask GMCleanCooldown(Scene root)
        {
            C2M_GMCleanCooldown request = C2M_GMCleanCooldown.Create();
            M2C_GMCleanCooldown response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMCleanCooldown;
            if (response == null)
            {
                Log.Warning("GMCleanCooldown 无响应");
                return;
            }

            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? $"已清除 {response.ClearedCount} 个技能 CD");
            }
            else
            {
                Log.Info($"清除技能 CD 失败 Error={response.Error} {response.Message}");
            }
        }

        /// <summary>GM：升 <paramref name="count"/> 个基础等级（发放属性点与技能点，不扣当前经验条）。</summary>
        public static async ETTask GMLevelUp(Scene root, int count)
        {
            if (count <= 0)
            {
                Log.Warning("GMLevelUp：升级次数须大于 0");
                return;
            }

            C2M_GMLevelUp request = C2M_GMLevelUp.Create();
            request.Count = count;
            M2C_GMLevelUp response = await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMLevelUp;
            if (response == null)
            {
                Log.Warning("GMLevelUp 无响应");
                return;
            }

            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? $"升至 {response.NewLevel} 级");
            }
            else
            {
                Log.Info($"GM 升级失败 Error={response.Error} {response.Message}");
            }
        }

        /// <summary>GM：增加当前等级经验条（可连续升级），<paramref name="exp"/> 为玩家输入数值。</summary>
        public static async ETTask GMAddBaseExp(Scene root, long exp)
        {
            if (exp <= 0)
            {
                Log.Warning("GMAddBaseExp：经验须大于 0");
                return;
            }

            C2M_GMAddBaseExp request = C2M_GMAddBaseExp.Create();
            request.Exp = exp;
            M2C_GMAddBaseExp response = await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMAddBaseExp;
            if (response == null)
            {
                Log.Warning("GMAddBaseExp 无响应");
                return;
            }

            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? $"升 {response.LevelsGained} 级");
            }
            else
            {
                Log.Info($"GM 加经验失败 Error={response.Error} {response.Message}");
            }
        }

        /// <summary>GM：入参 SkillConfig.Id，服务端按 CastId 写入等级，例如 1,5。</summary>
        public static async ETTask GMSetSkillLevel(Scene root, int skillConfigId, int level)
        {
            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                Log.Console($"SkillId {skillConfigId} 不存在!!!");
                return;
            }

            C2M_GMSetSkillLevel request = C2M_GMSetSkillLevel.Create();
            request.CastConfigId = skillConfigId;
            request.Level = level;
            M2C_GMSetSkillLevel response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_GMSetSkillLevel;
            if (response.Error == ErrorCode.ERR_Success)
            {
                Log.Info(response.Message ?? $"技能 {skillConfigId} 设为 {level} 级");
                ApplyLocalSkillLevelAfterGm(root, skillConfigId, level);
            }
            else
            {
                Log.Info($"设置技能等级失败 Error={response.Error} {response.Message}");
            }
        }

        private static void ApplyLocalSkillLevelAfterGm(Scene root, int skillOrCastConfigId, int level)
        {
            int skillConfigId = skillOrCastConfigId;
            if (!SkillConfigCategory.Instance.Contain(skillConfigId)
                && SkillConfigLookup.TryGetSkillIdByCastId(skillOrCastConfigId, out int mappedSkillId))
            {
                skillConfigId = mappedSkillId;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromClientScene(root);
            if (myUnit == null || myUnit.IsDisposed)
            {
                return;
            }

            ClientSkillStatusComponent skillStatus = myUnit.GetComponent<ClientSkillStatusComponent>()
                ?? myUnit.AddComponent<ClientSkillStatusComponent>();
            skillStatus.SetSkillLevel(skillConfigId, level);
        }

        private static async ETTask CallGMTestCastAsync(Scene root, Unit playerUnit, int skillConfigId, long targetId, float3 inputPos)
        {
            C2M_GMTestCast c2MGmTestCast = C2M_GMTestCast.Create();
            c2MGmTestCast.CastConfigId = skillConfigId;
            c2MGmTestCast.TargetId = targetId;
            c2MGmTestCast.InputPos = inputPos;
            M2C_GMTestCast m2CGmTestCast =
                await root.GetComponent<ClientSenderComponent>().Call(c2MGmTestCast) as M2C_GMTestCast;
            if (m2CGmTestCast.Error == ErrorCode.ERR_Success)
            {
                Log.Info("测试施法成功!!!");
            }
            else
            {
                string errHint = m2CGmTestCast.Error switch
                {
                    ErrorCode.ERR_CastPreSpNotEnough => "（蓝量不足 200067，先 GM 回满或降低技能等级）",
                    ErrorCode.ERR_CastPreSkillNotLearned => "（未学习 200063，先 GM 设技能等级）",
                    ErrorCode.ERR_CastNoTargetError => "（无目标 200055，附近需有怪）",
                    ErrorCode.ERR_CastOutOfRangeError => "（超出施法距离 200056）",
                    _ => string.Empty,
                };
                Log.Info($"测试施法失败 {m2CGmTestCast.Error}{errHint}!!!");
                EventSystem.Instance.Publish(root.CurrentScene(), new CastError() { CasterId = playerUnit.Id });
            }
        }

        /// <summary>
        /// 将朝向收成四方向：右(+x) / 左(-x) / 上(+z) / 下(-z)，与 Animator2D 面向一致。
        /// </summary>
        private static float3 GetCardinalForward(float3 forward)
        {
            forward.y = 0;
            if (math.lengthsq(forward) <= math.EPSILON)
            {
                return new float3(0f, 0f, -1f);
            }

            forward = math.normalize(forward);
            if (math.abs(forward.x) > math.abs(forward.z))
            {
                return forward.x >= 0f ? new float3(1f, 0f, 0f) : new float3(-1f, 0f, 0f);
            }

            return forward.z >= 0f ? new float3(0f, 0f, 1f) : new float3(0f, 0f, -1f);
        }

        /// <summary>
        /// 获取当前场景中距离自己最近的怪物 Unit。
        /// </summary>
        public static Unit GetNearestMonsterUnit(Scene root)
        {
            return GetNearestHostileBattleUnit(UnitHelper.GetMyUnitFromClientScene(root));
        }

        /// <summary>GM：最近敌对战斗单位（通常为怪）。</summary>
        public static Unit GetNearestHostileBattleUnit(Unit sourceUnit, int maxRadiusMm = 0)
        {
            return GetNearestUnitWhere(sourceUnit, unit =>
                    CampHelper.IsHostile(sourceUnit, unit) && unit.IsBattleUnit(), maxRadiusMm);
        }

        /// <summary>GM：最近友方玩家（含自己；场内无其他玩家时为自己）。</summary>
        public static Unit GetNearestAllyPlayerUnit(Unit sourceUnit, int maxRadiusMm = 0)
        {
            Unit otherPlayer = GetNearestUnitWhere(sourceUnit, unit =>
                    unit.Id != sourceUnit.Id && unit.IsPlayer() && CampHelper.IsAlly(sourceUnit, unit) && unit.IsBattleUnit(),
                maxRadiusMm);
            if (otherPlayer != null)
            {
                return otherPlayer;
            }

            return sourceUnit;
        }

        /// <summary>GM：最近友军战斗单位（玩家/同盟怪等）；无其他友军时回退为自己（FriendlyTarget 自用）。</summary>
        public static Unit GetNearestAllyBattleUnit(Unit sourceUnit, int maxRadiusMm = GmCastSelectRadiusMm)
        {
            Unit otherAlly = GetNearestOtherAllyBattleUnit(sourceUnit, maxRadiusMm);
            return otherAlly ?? sourceUnit;
        }

        /// <summary>GM：5米内最近的其他友军（不含自己）。CampBranch / All 先选此项。</summary>
        public static Unit GetNearestOtherAllyBattleUnit(Unit sourceUnit, int maxRadiusMm = GmCastSelectRadiusMm)
        {
            return GetNearestUnitWhere(sourceUnit, unit =>
                    unit.Id != sourceUnit.Id && unit.IsBattleUnit() && CampHelper.IsAlly(sourceUnit, unit),
                maxRadiusMm);
        }

        /// <summary>GM：最近任意战斗单位（不含自己）。All / CampBranch 用。</summary>
        public static Unit GetNearestBattleUnit(Unit sourceUnit, int maxRadiusMm = 0)
        {
            return GetNearestUnitWhere(sourceUnit, unit => unit.IsBattleUnit(), maxRadiusMm);
        }

        /// <summary>
        /// 获取距离指定单位最近的怪物 Unit（兼容旧调用）。
        /// </summary>
        public static Unit GetNearestMonsterUnit(Unit sourceUnit, int maxRadiusMm = 0)
        {
            return GetNearestUnitWhere(sourceUnit, unit =>
                    unit.IsMonster() && CampHelper.IsHostile(sourceUnit, unit) && unit.IsBattleUnit(), maxRadiusMm);
        }

        private static Unit GetNearestUnitWhere(Unit sourceUnit, Func<Unit, bool> match, int maxRadiusMm = 0)
        {
            if (sourceUnit == null || sourceUnit.IsDisposed || match == null)
            {
                return null;
            }

            UnitComponent unitComponent = sourceUnit.Scene()?.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return null;
            }

            Unit nearest = null;
            float nearestDistSqr = float.MaxValue;
            float3 sourcePos = sourceUnit.Position;
            float radiusSqr = maxRadiusMm > 0 ? (maxRadiusMm / 1000f) * (maxRadiusMm / 1000f) : 0f;

            foreach (Entity entity in unitComponent.Children.Values)
            {
                if (entity is not Unit unit || unit.IsDisposed || unit.Id == sourceUnit.Id)
                {
                    continue;
                }

                if (!IsAliveUnit(unit) || !match(unit))
                {
                    continue;
                }

                float dx = sourcePos.x - unit.Position.x;
                float dz = sourcePos.z - unit.Position.z;
                float distSqr = dx * dx + dz * dz;
                if (radiusSqr > 0f && distSqr > radiusSqr)
                {
                    continue;
                }

                if (distSqr < nearestDistSqr)
                {
                    nearestDistSqr = distSqr;
                    nearest = unit;
                }
            }

            return nearest;
        }

        public static bool IsAliveUnit(Unit unit)
        {
            NumericComponent numericComponent = unit.GetComponent<NumericComponent>();
            if (numericComponent == null)
            {
                return true;
            }

            return numericComponent[NumericType.Hp] > 0;
        }
    }
}

