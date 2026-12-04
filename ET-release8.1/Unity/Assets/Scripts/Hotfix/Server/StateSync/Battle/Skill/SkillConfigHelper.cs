namespace ET.Server
{
    /// <summary>SkillConfig 与 CastConfig 映射、施法入口解析。</summary>
    public static class SkillConfigHelper
    {
        /// <summary>仅取主 Cast（数组第一项），用于无需 input 的查询。</summary>
        public static bool TryGetPrimaryCastConfigId(int skillConfigId, out int castConfigId)
        {
            castConfigId = 0;
            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return false;
            }

            int[] castIds = SkillConfigCategory.Instance.Get(skillConfigId).CastId;
            if (castIds == null || castIds.Length == 0)
            {
                return false;
            }

            castConfigId = castIds[0];
            return CastConfigCategory.Instance.Contain(castConfigId);
        }

        /// <summary>施法输入入口：DisplaySelectType + 目标 → 本次 CastConfig.Id。</summary>
        public static int TryResolveCastOnSkillInput(Unit caster, int skillConfigId, long inputUnitId, out int castConfigId)
        {
            return SkillCastResolveHelper.TryResolveCastOnSkillInput(caster, skillConfigId, inputUnitId, out castConfigId);
        }
    }
}