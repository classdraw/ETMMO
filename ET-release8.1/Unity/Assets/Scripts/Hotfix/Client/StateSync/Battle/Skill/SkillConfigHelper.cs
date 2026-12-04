namespace ET.Client
{
    public static class SkillConfigHelper
    {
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
    }
}