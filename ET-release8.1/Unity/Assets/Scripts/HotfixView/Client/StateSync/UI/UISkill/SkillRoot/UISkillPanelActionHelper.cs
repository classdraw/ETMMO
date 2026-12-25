namespace ET.Client
{
    public static class UISkillPanelActionHelper
    {
        public static async ETTask TryAddSkillLevelAsync(Scene scene, UISkillComponent owner, int skillConfigId)
        {
            if (scene == null || skillConfigId <= 0 || !SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            Unit unit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            if (!UISkillHelper.TryResolveSkillPanelUnitConfigId(scene, out int panelUnitConfigId)
                || skillConfig.UnitId != panelUnitConfigId)
            {
                Log.Warning($"[UISkill] 技能 {skillConfigId} 与当前职业面板 UnitId={panelUnitConfigId} 不一致");
                return;
            }
            int maxLevel = skillConfig.MaxLevel > 0 ? skillConfig.MaxLevel : 1;
            int currentLevel = UISkillPanelHelper.GetUnitSkillLevel(unit, skillConfigId);
            if (currentLevel >= maxLevel)
            {
                Log.Info($"[UISkill] 技能 {skillConfigId} 已满级 {currentLevel}/{maxLevel}");
                return;
            }

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null || numeric.GetAsInt(NumericType.RemainingSkillPoints) <= 0)
            {
                Log.Info("[UISkill] 剩余技能点不足");
                return;
            }

            Scene root = scene.Root();
            owner?.SetSkillAddRequestInFlight(true);
            try
            {
                if (!await SkillPointsHelper.AddSkillLevel(root, skillConfigId))
                {
                    return;
                }

                owner?.RefreshSkillPanel();
            }
            finally
            {
                owner?.SetSkillAddRequestInFlight(false);
            }
        }
    }
}