using System;

namespace ET.Server
{
    /// <summary>
    /// 各 Function 实现。skillConfigId 为 SkillConfig.Id，L 为该技能等级。
    /// 100、101、300 返回 <see cref="ErrorCode"/>；500、501 返回 HP 变化（由末项 sign 定正负）。
    /// </summary>
    public static class SkillFunctionCode
    {
        #region 施法消耗100开始
        /// <summary>
        /// 消耗：args[1]+L 点血；长度≥4 时再扣 args[2]+args[3]*L 蓝。先校验血蓝均够，再一并扣除；任一不够则不扣并返回对应 ErrorCode。
        /// SkillConfig的1的ConsumeFunc
        /// </summary>
        public static int Function100(Unit unit, int skillConfigId, float[] args, bool applyConsume = true, int skillConfigLevel = 0)
        {
            if (args == null || args.Length < 2)
            {
                Log.Warning($"[SkillFunction] Function100 参数不足 skillId={skillConfigId}");
                return ErrorCode.ERR_CastArgsError;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                return ErrorCode.ERR_CastSkillError;
            }

            int level = ResolveSkillConfigLevel(skillStatus, skillConfigId, skillConfigLevel);
            int hpCost = (int)(args[1] + level);
            int spCost = 0;
            bool consumeSp = args.Length >= 4;
            if (consumeSp)
            {
                spCost = (int)(args[2] + args[3] * level);
            }

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return ErrorCode.ERR_CastPreNumericIsNull;
            }

            long curHp = numeric[NumericType.Hp];
            long curSp = numeric[NumericType.Sp];
            long maxHp = numeric[NumericType.MaxHp];
            long maxSp = numeric[NumericType.MaxSp];

            // 先判断：血、蓝（若配置）都必须满足，否则不做任何扣除
            if (hpCost > 0 && curHp < hpCost)
            {
                return ErrorCode.ERR_CastPreHpNotEnough;
            }

            if (consumeSp && spCost > 0 && curSp < spCost)
            {
                return ErrorCode.ERR_CastPreSpNotEnough;
            }

            if (!applyConsume || (hpCost <= 0 && (!consumeSp || spCost <= 0)))
            {
                return ErrorCode.ERR_Success;
            }

            if (hpCost > 0)
            {
                numeric[NumericType.HpBase] = Math.Clamp(curHp - hpCost, 0, maxHp);
            }

            if (consumeSp && spCost > 0)
            {
                numeric[NumericType.SpBase] = Math.Clamp(curSp - spCost, 0, maxSp);
            }

            return ErrorCode.ERR_Success;
        }

        /// <summary>
        /// 消耗：args[1]+args[2]×L 点蓝（Sp）。先校验蓝量，不足则返回 <see cref="ErrorCode.ERR_CastPreSpNotEnough"/> 且不扣；足够则扣除。
        /// 配置示例 <c>[101,8,2]</c> 表示消耗 8+2L 蓝量。
        /// 技能未配 ConsumeFunc（空表或首项≤0）时由 <see cref="SkillFunctionHelper"/> 跳过，不会进入本方法。
        /// SkillConfig 的 ConsumeFunc
        /// </summary>
        public static int Function101(Unit unit, int skillConfigId, float[] args, bool applyConsume = true, int skillConfigLevel = 0)
        {
            if (args == null || args.Length < 3)
            {
                Log.Warning($"[SkillFunction] Function101 参数不足 skillId={skillConfigId}");
                return ErrorCode.ERR_CastArgsError;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                return ErrorCode.ERR_CastSkillError;
            }

            int level = ResolveSkillConfigLevel(skillStatus, skillConfigId, skillConfigLevel);
            int spCost = (int)(args[1] + args[2] * level);

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return ErrorCode.ERR_CastPreNumericIsNull;
            }

            if (spCost <= 0)
            {
                return ErrorCode.ERR_Success;
            }

            long curSp = numeric[NumericType.Sp];
            long maxSp = numeric[NumericType.MaxSp];

            if (curSp < spCost)
            {
                if (applyConsume)
                {
                    Log.Console(
                        $"[Skill] 蓝量不足 skillId={skillConfigId} level={level} need={spCost} cur={curSp}");
                }

                return ErrorCode.ERR_CastPreSpNotEnough;
            }

            if (!applyConsume)
            {
                return ErrorCode.ERR_Success;
            }

            numeric[NumericType.SpBase] = Math.Clamp(curSp - spCost, 0, maxSp);
            return ErrorCode.ERR_Success;
        }

        #endregion
        

        #region 施法条件300开始
        /// <summary>
        /// 血量百分比须大于等于 args[1]（如 20 表示 ≥20%）。
        /// SkillConfig的1的CheckFunc
        /// </summary>
        public static int Function300(Unit unit, int skillConfigId, float[] args)
        {
            if (args == null || args.Length < 2)
            {
                Log.Warning($"[SkillFunction] Function300 参数不足 skillId={skillConfigId}");
                return ErrorCode.ERR_CastArgsError;
            }

            float minPercent = args[1];
            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return ErrorCode.ERR_CastPreNumericIsNull;
            }

            long hp = numeric[NumericType.Hp];
            long maxHp = numeric[NumericType.MaxHp];
            if (maxHp <= 0)
            {
                return ErrorCode.ERR_CastPreCheckFunc;
            }

            float hpPercent = hp * 100f / maxHp;
            return hpPercent >= minPercent ? ErrorCode.ERR_Success : ErrorCode.ERR_CastPreCheckFunc;
        }
        

        #endregion

        #region Cast里面用到500开始

        /// <summary>
        /// Atk × (args[3] + args[4] × L)%，末尾 sign：-1 扣血，1 加血。缺省 sign=-1。
        /// 例：0,0,500,130,35,-1
        /// </summary>
        public static int Function500(Unit unit, int skillConfigId, int[] args, int skillConfigLevel = 0)
        {
            if (args == null || args.Length < 5)
            {
                Log.Warning($"[SkillFunction] Function500 参数不足 skillId={skillConfigId}");
                return 0;
            }

            if (!TryResolveActionsFuncLevel(unit, skillConfigId, skillConfigLevel, out int level))
            {
                return 0;
            }

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return 0;
            }

            int atk = numeric.GetAsInt(NumericType.Atk);
            int percent = args[3] + args[4] * level;
            int magnitude = (int)(atk * (percent / 100d));
            int sign = ResolveHpChangeSign(args, 5, -1);
            return magnitude * sign;
        }

        /// <summary>
        /// MAtk × (args[3] + args[4] × L)% + args[5] × L，末尾 sign：-1 扣血，1 加血。旧表仅 6 项时 sign 默认为 1。
        /// 圣疗例：6,1,501,70,20,60,1；圣伤例：6,1,501,100,35,0,-1
        /// </summary>
        public static int Function501(Unit unit, int skillConfigId, int[] args, int skillConfigLevel = 0)
        {
            if (args == null || args.Length < 6)
            {
                Log.Warning($"[SkillFunction] Function501 参数不足 skillId={skillConfigId}");
                return 0;
            }

            if (!TryResolveActionsFuncLevel(unit, skillConfigId, skillConfigLevel, out int level))
            {
                return 0;
            }

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return 0;
            }

            int matk = numeric.GetAsInt(NumericType.MAtk);
            int percent = args[3] + args[4] * level;
            int flatPerLevel = args[5];
            int sign = args.Length >= 7 ? ResolveHpChangeSign(args, 6, 1) : 1;
            int magnitude = (int)(matk * (percent / 100d)) + flatPerLevel * level;
            return magnitude * sign;
        }

        #endregion

        /// <summary>伤害 Actions 末尾：1 加血，-1 扣血。</summary>
        private static int ResolveHpChangeSign(int[] args, int signIndex, int defaultSign)
        {
            if (args == null || args.Length <= signIndex)
            {
                return defaultSign;
            }

            int sign = args[signIndex];
            if (sign == 1 || sign == -1)
            {
                return sign;
            }

            Log.Warning($"[SkillFunction] sign 须为 1 或 -1，index={signIndex} got={sign}，用默认 {defaultSign}");
            return defaultSign;
        }

        private static bool TryResolveActionsFuncLevel(Unit unit, int skillConfigId, int skillConfigLevel, out int level)
        {
            if (skillConfigLevel >= SkillStatusComponentSystem.DefaultSkillLevel)
            {
                level = skillConfigLevel;
                return true;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                level = 0;
                return false;
            }

            level = ResolveSkillConfigLevel(skillStatus, skillConfigId, skillConfigLevel);
            return true;
        }

        private static int ResolveSkillConfigLevel(SkillStatusComponent skillStatus, int skillConfigId, int skillConfigLevel)
        {
            if (skillConfigLevel >= SkillStatusComponentSystem.DefaultSkillLevel)
            {
                return skillConfigLevel;
            }

            return skillStatus.GetSkillLevel(skillConfigId);
        }
    }
}