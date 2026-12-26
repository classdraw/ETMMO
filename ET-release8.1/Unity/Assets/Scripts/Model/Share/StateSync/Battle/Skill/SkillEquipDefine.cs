namespace ET
{
    /// <summary>
    /// 技能装配槽：<c>0</c> 普攻（第一个 BornSkill，创角/登录自动写入）；<c>1~3</c> 可手工装配或清空。
    /// </summary>
    public static class SkillEquipDefine
    {
        public const int MaxSlotCount = 8;

        /// <summary>普攻装配槽，对应 <see cref="SkillConfig.BornSkill"/> 中 Id 最小者。</summary>
        public const int NormalAttackEquipSlotIndex = 0;

        public const int ManualEquipSlotMinIndex = 1;
        public const int ManualEquipSlotMaxIndex = 3;

        /// <summary>技能设置界面 3 个可编辑槽，映射装配槽 1~3。</summary>
        public const int ManualEquipSlotCount = 3;

        public const int BattleBarUiSlotCount = 4;

        public static bool IsManualEquipSlot(int equipSlotIndex)
        {
            return equipSlotIndex >= ManualEquipSlotMinIndex && equipSlotIndex <= ManualEquipSlotMaxIndex;
        }

        /// <summary>技能设置面板第 1~3 格 → 装配槽 1~3。</summary>
        public static int SkillSettingPanelIndexToEquipSlot(int panelIndexZeroBased)
        {
            return panelIndexZeroBased + ManualEquipSlotMinIndex;
        }

        /// <summary>战斗栏 UI 下标与装配槽一致：0 普攻，1~3 可装配技能。</summary>
        public static int BattleBarUiIndexToEquipSlot(int uiSlotIndex)
        {
            if (uiSlotIndex < 0 || uiSlotIndex >= BattleBarUiSlotCount)
            {
                return -1;
            }

            return uiSlotIndex;
        }
    }
}