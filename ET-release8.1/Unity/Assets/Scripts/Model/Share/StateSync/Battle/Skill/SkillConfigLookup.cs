namespace ET
{
    /// <summary>
    /// SkillConfig 与 CastConfig 互查。约定：每个 CastConfig.Id 全局只属于一个 SkillConfig（配表勿复用 CastId）。
    /// </summary>
    public static class SkillConfigLookup
    {
        /// <summary>按配表反查 skillId；若 CastId 被多个 Skill 引用则打错误日志并返回 false。</summary>
        public static bool TryGetSkillIdByCastId(int castConfigId, out int skillConfigId)
        {
            skillConfigId = 0;
            if (castConfigId <= 0)
            {
                return false;
            }

            int matchCount = 0;
            foreach (SkillConfig skillConfig in SkillConfigCategory.Instance.GetAll().Values)
            {
                if (!SkillConfigContainsCastId(skillConfig, castConfigId))
                {
                    continue;
                }

                if (matchCount > 0)
                {
                    Log.Error(
                        $"[Skill] CastId={castConfigId} 被多个 SkillConfig 引用（当前命中 skillId={skillConfigId} 与 {skillConfig.Id}），配表须保证一 Cast 一 Skill");
                }

                skillConfigId = skillConfig.Id;
                matchCount++;
            }

            return matchCount == 1;
        }

        /// <summary>本职业配表中 Id 最小的 <see cref="SkillConfig.BornSkill"/>（战斗栏第 4 槽普攻，写死）。</summary>
        public static bool TryGetFirstBornSkillId(int unitConfigId, out int skillConfigId)
        {
            skillConfigId = 0;
            if (unitConfigId <= 0 || SkillConfigCategory.Instance == null)
            {
                return false;
            }

            int minId = int.MaxValue;
            foreach (SkillConfig skillConfig in SkillConfigCategory.Instance.GetAll().Values)
            {
                if (!skillConfig.BornSkill || skillConfig.UnitId != unitConfigId)
                {
                    continue;
                }

                if (skillConfig.Id < minId)
                {
                    minId = skillConfig.Id;
                    skillConfigId = skillConfig.Id;
                }
            }

            return skillConfigId > 0;
        }

        /// <summary>
        /// 本职业用于点选普攻的出生技能：优先 <see cref="DisplaySelectType.EnemyTarget"/> 的 <see cref="SkillConfig.BornSkill"/>。
        /// </summary>
        public static bool TryGetBornEnemyTargetSkillId(int unitConfigId, out int skillConfigId)
        {
            skillConfigId = 0;
            if (unitConfigId <= 0 || SkillConfigCategory.Instance == null)
            {
                return false;
            }

            int fallbackBornId = 0;
            foreach (SkillConfig skillConfig in SkillConfigCategory.Instance.GetAll().Values)
            {
                if (!skillConfig.BornSkill || skillConfig.UnitId != unitConfigId)
                {
                    continue;
                }

                if (skillConfig.DisplaySelectType == (int)DisplaySelectType.EnemyTarget)
                {
                    skillConfigId = skillConfig.Id;
                    return true;
                }

                if (fallbackBornId <= 0)
                {
                    fallbackBornId = skillConfig.Id;
                }
            }

            if (fallbackBornId > 0)
            {
                skillConfigId = fallbackBornId;
                return true;
            }

            return false;
        }

        public static bool SkillConfigContainsCastId(SkillConfig skillConfig, int castConfigId)
        {
            if (skillConfig == null || castConfigId <= 0)
            {
                return false;
            }

            int[] castIds = skillConfig.CastId;
            if (castIds == null)
            {
                return false;
            }

            for (int i = 0; i < castIds.Length; i++)
            {
                if (castIds[i] == castConfigId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>配表 <see cref="SkillConfig.CoolDown"/> &gt; 0 时客户端才做 CD 遮罩/本地拦截（普攻等为 0 不限制）。</summary>
        public static bool ConfigHasCoolDown(int skillConfigId)
        {
            if (skillConfigId <= 0 || !SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return false;
            }

            return SkillConfigCategory.Instance.Get(skillConfigId).CoolDown > 0;
        }
    }
}