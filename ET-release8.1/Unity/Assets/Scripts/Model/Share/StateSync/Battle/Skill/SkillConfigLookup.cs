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
    }
}