namespace ET.Server
{
    [FriendOf(typeof(NumericComponent))]
    [FriendOf(typeof(SkillStatusComponent))]
    [FriendOf(typeof(UnitDBSaveComponent))]
    public static class PlayerSkillHelper
    {
        public static bool TryAddSkillLevel(Unit unit, int skillConfigId, out int newLevel, out int remainingSkillPoints, out string message)
        {
            newLevel = 0;
            remainingSkillPoints = 0;
            message = null;

            if (unit == null || unit.IsDisposed)
            {
                message = "单位无效";
                return false;
            }

            if (skillConfigId <= 0 || !SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                message = "技能不存在";
                return false;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            if (unit.ConfigId != skillConfig.UnitId)
            {
                message = "该技能不属于当前职业";
                return false;
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (skillStatus == null || numeric == null)
            {
                message = "技能或数值组件为空";
                return false;
            }

            int currentLevel = skillStatus.GetSkillLevel(skillConfigId);
            int maxLevel = skillConfig.MaxLevel > 0 ? skillConfig.MaxLevel : 1;
            if (currentLevel >= maxLevel)
            {
                message = $"技能已满级 {currentLevel}/{maxLevel}";
                return false;
            }

            int remaining = numeric.GetAsInt(NumericType.RemainingSkillPoints);
            if (remaining < 1)
            {
                message = "剩余技能点不足";
                return false;
            }

            newLevel = currentLevel <= 0 ? SkillStatusComponentSystem.DefaultSkillLevel : currentLevel + 1;
            skillStatus.SetSkillLevel(skillConfigId, newLevel);
            remainingSkillPoints = remaining - 1;
            numeric.Set(NumericType.RemainingSkillPoints, remainingSkillPoints);
            unit.GetComponent<UnitDBSaveComponent>()?.AddChange(typeof(NumericComponent));

            message = $"技能升至 {newLevel} 级，剩余技能点 {remainingSkillPoints}";
            return true;
        }

        /// <summary>已投入技能点 = 各已学技能等级之和（每级消耗 1 点）。</summary>
        public static int GetInvestedSkillPoints(SkillStatusComponent skillStatus)
        {
            if (skillStatus?.SkillLevels == null || skillStatus.SkillLevels.Count == 0)
            {
                return 0;
            }

            int spent = 0;
            foreach ((_, int level) in skillStatus.SkillLevels)
            {
                if (level > 0)
                {
                    spent += level;
                }
            }

            return spent;
        }

        /// <summary>登录纠偏：剩余点 = 等级应得总点 − 已投入，修复未落库的剩余点。</summary>
        public static bool TryReconcileRemainingSkillPoints(Unit unit)
        {
            NumericComponent numeric = unit?.GetComponent<NumericComponent>();
            if (numeric == null)
            {
                return false;
            }

            int level = numeric.GetAsInt(NumericType.Level);
            if (level < 1)
            {
                level = 1;
            }

            int totalEarned = RoClassicLevelHelper.GetTotalRemainingSkillPointsForLevel(level);
            int spent = GetInvestedSkillPoints(unit.GetComponent<SkillStatusComponent>());
            int shouldRemain = totalEarned - spent;
            if (shouldRemain < 0)
            {
                shouldRemain = 0;
            }

            int current = numeric.GetAsInt(NumericType.RemainingSkillPoints);
            if (current == shouldRemain)
            {
                return false;
            }

            numeric.SetNoEvent(NumericType.RemainingSkillPoints, shouldRemain);
            return true;
        }
    }
}