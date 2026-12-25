namespace ET.Client
{
    public static class SkillRootPanelDispatcher
    {
        public static void Run(SkillRootPanelContext ctx)
        {
            if (ctx.SkillRoot == null)
            {
                return;
            }

            if (ctx.Phase == SkillRootPanelPhase.Destroy)
            {
                RunUnitModuleIfAny(ctx);
                EventSystem.Instance.Invoke(SkillRootPanelInvokeType.Default, ctx);
                return;
            }

            EventSystem.Instance.Invoke(SkillRootPanelInvokeType.Default, ctx);
            RunUnitModuleIfAny(ctx);
        }

        /// <summary>已做职业模块时在此补一行 Invoke；未做的职业不会进分支。</summary>
        private static void RunUnitModuleIfAny(SkillRootPanelContext ctx)
        {
            switch (ctx.UnitConfigId)
            {
                case 1001:
                    EventSystem.Instance.Invoke(SkillRootPanelInvokeType.Unit1001, ctx);
                    break;
            }
        }
    }
}