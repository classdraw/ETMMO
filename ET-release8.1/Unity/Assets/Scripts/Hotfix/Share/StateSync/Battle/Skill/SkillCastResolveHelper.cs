namespace ET
{
    /// <summary>
    /// 技能施法入口：按 <see cref="SkillConfig.DisplaySelectType"/> 与 <see cref="SkillConfig.CastId"/> 解析本次 Cast。
    /// 在 <see cref="ET.Server.CastHelper.CreateAndCastBySkill"/> / C2M 收到输入时调用，早于 Create Cast 实例。
    /// </summary>
    public static class SkillCastResolveHelper
    {
        public static int TryResolveCastOnSkillInput(Unit caster, int skillConfigId, long inputUnitId, out int castConfigId)
        {
            castConfigId = 0;
            if (caster == null || caster.IsDisposed)
            {
                return ErrorCode.ERR_CastPreUnitIsNull;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return ErrorCode.ERR_CastArgsError;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            int[] castIds = skillConfig.CastId;
            if (castIds == null || castIds.Length == 0)
            {
                return ErrorCode.ERR_CastArgsError;
            }

            DisplaySelectType displayType = (DisplaySelectType)skillConfig.DisplaySelectType;
            switch (displayType)
            {
                case DisplaySelectType.Self:
                {
                    if (!TryPickCastId(castIds, 0, out castConfigId))
                    {
                        return ErrorCode.ERR_CastArgsError;
                    }

                    return ErrorCode.ERR_Success;
                }
                case DisplaySelectType.FriendlyTarget:
                {
                    int err = TryGetInputBattleUnit(caster, inputUnitId, out Unit inputUnit);
                    if (err != ErrorCode.ERR_Success)
                    {
                        return err;
                    }

                    if (CampHelper.IsHostile(caster, inputUnit))
                    {
                        return ErrorCode.ERR_CastInputUnitError;
                    }

                    if (!TryPickCastId(castIds, 0, out castConfigId))
                    {
                        return ErrorCode.ERR_CastArgsError;
                    }

                    return ErrorCode.ERR_Success;
                }
                case DisplaySelectType.EnemyTarget:
                {
                    int err = TryGetInputBattleUnit(caster, inputUnitId, out Unit inputUnit);
                    if (err != ErrorCode.ERR_Success)
                    {
                        return err;
                    }

                    if (CampHelper.IsAlly(caster, inputUnit))
                    {
                        return ErrorCode.ERR_CastInputUnitError;
                    }

                    if (!TryPickCastId(castIds, 0, out castConfigId))
                    {
                        return ErrorCode.ERR_CastArgsError;
                    }

                    return ErrorCode.ERR_Success;
                }
                case DisplaySelectType.All:
                {
                    int err = TryGetInputBattleUnit(caster, inputUnitId, out Unit _);
                    if (err != ErrorCode.ERR_Success)
                    {
                        return err;
                    }

                    if (!TryPickCastId(castIds, 0, out castConfigId))
                    {
                        return ErrorCode.ERR_CastArgsError;
                    }

                    return ErrorCode.ERR_Success;
                }
                case DisplaySelectType.CampBranch:
                {
                    if (castIds.Length < 2)
                    {
                        Log.Error($"[Skill] CampBranch CastId 不足 skillId={skillConfigId} need>=2");
                        return ErrorCode.ERR_CastConfigError;
                    }

                    int err = TryGetInputBattleUnit(caster, inputUnitId, out Unit inputUnit);
                    if (err != ErrorCode.ERR_Success)
                    {
                        return err;
                    }

                    int index;
                    if (CampHelper.IsAlly(caster, inputUnit))
                    {
                        index = 0;
                    }
                    else if (CampHelper.IsHostile(caster, inputUnit))
                    {
                        index = 1;
                    }
                    else
                    {
                        return ErrorCode.ERR_CastInputUnitError;
                    }

                    if (!TryPickCastId(castIds, index, out castConfigId))
                    {
                        return ErrorCode.ERR_CastArgsError;
                    }

                    Log.Console(
                        $"[Skill] DisplaySelectType=CampBranch skillId={skillConfigId} inputUnitId={inputUnitId} " +
                        $"branch={(index == 0 ? "友方Cast[0]" : "敌方Cast[1]")} castConfigId={castConfigId}");
                    return ErrorCode.ERR_Success;
                }
                default:
                    Log.Error($"[Skill] 未知 DisplaySelectType={skillConfig.DisplaySelectType} skillId={skillConfigId}");
                    return ErrorCode.ERR_CastArgsError;
            }
        }

        private static int TryGetInputBattleUnit(Unit caster, long inputUnitId, out Unit inputUnit)
        {
            inputUnit = null;
            if (inputUnitId == 0)
            {
                return ErrorCode.ERR_CastInputUnitError;
            }

            inputUnit = caster.Scene()?.GetComponent<UnitComponent>()?.Get(inputUnitId);
            if (inputUnit == null || inputUnit.IsDisposed || !inputUnit.IsBattleUnit())
            {
                return ErrorCode.ERR_CastInputUnitError;
            }

            return ErrorCode.ERR_Success;
        }

        private static bool TryPickCastId(int[] castIds, int index, out int castConfigId)
        {
            castConfigId = 0;
            if (castIds == null || index < 0 || index >= castIds.Length)
            {
                return false;
            }

            castConfigId = castIds[index];
            return castConfigId > 0 && CastConfigCategory.Instance.Contain(castConfigId);
        }
    }
}