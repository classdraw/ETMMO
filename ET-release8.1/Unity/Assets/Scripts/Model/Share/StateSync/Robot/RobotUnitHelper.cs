namespace ET
{
    /// <summary>
    /// 压测机器人：地图服创建 UnitConfig 9101（Type=Robot），巡逻 + 自动施法由 AIConfig 驱动。
    /// 控制台（Process=2 + Console=1）：<c>Run 3 &lt;数量&gt; &lt;地图ConfigId&gt;</c>，例 <c>Run 3 10 10001</c>。
    /// </summary>
    public static class RobotUnitHelper
    {
        public const int RobotUnitConfigId = 9101;

        public const string RobotViewPrefabName = "Robot001";
        public const string RobotViewPrefabAssetPath = UnitBundlePathHelper.MonsterFolder + "/" + RobotViewPrefabName + ".prefab";

        public const float RobotSpawnBaseX = 75.84763f;
        public const float RobotSpawnBaseY = 0f;
        public const float RobotSpawnBaseZ = -51.65074f;
        public const int RobotSpawnRadiusMm = 3000;

        /// <summary>压测 Case（Run 3）使用的 AI 组，见 AIConfig 表 AIConfigId。</summary>
        public const int PressureAiConfigId = 3;

        /// <summary>压测机器人自动施法使用的技能（SkillConfig.Id=99 机器人测试），对应 Cast 见 <see cref="TryGetPressureAutoCastConfigId"/>。</summary>
        public const int PressureAutoSkillId = 99;

        /// <summary>与 <see cref="PressureAiConfigId"/> 对应的历史别名。</summary>
        public const int RunCase3AiConfigId = PressureAiConfigId;

        /// <summary>从 SkillConfig 读取压测施法 CastConfigId；表未加载时回退 66002。</summary>
        public static bool TryGetPressureAutoCastConfigId(out int castConfigId)
        {
            castConfigId = 66002;
            if (!SkillConfigCategory.Instance.Contain(PressureAutoSkillId))
            {
                return false;
            }

            int[] castIds = SkillConfigCategory.Instance.Get(PressureAutoSkillId).CastId;
            if (castIds == null || castIds.Length == 0)
            {
                return false;
            }

            castConfigId = castIds[0];
            return true;
        }
    }
}