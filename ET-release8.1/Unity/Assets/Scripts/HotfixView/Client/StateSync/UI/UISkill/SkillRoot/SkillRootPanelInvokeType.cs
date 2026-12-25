namespace ET.Client
{
    /// <summary>SkillRoot 面板 Invoke 键：默认 0；职业模块 2_000_000 + UnitConfigId。</summary>
    public static class SkillRootPanelInvokeType
    {
        public const long Default = 0;

        public const long Unit1001 = 2001001;

        public static long GetUnitKey(int unitConfigId)
        {
            return 2_000_000L + unitConfigId;
        }
    }
}