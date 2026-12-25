namespace ET.Client
{
    [Invoke(0)]
    public class SkillRootPanelDefaultModule : AInvokeHandler<SkillRootPanelContext>
    {
        public override void Handle(SkillRootPanelContext ctx)
        {
            SkillRootPanelBindHelper.HandlePhase(ctx);
        }
    }
}