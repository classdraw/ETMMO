namespace ET.Client
{
    [Event(SceneType.Current)]
    public class CoolDownChange_UISkillOperation : AEvent<Scene, CoolDownChange>
    {
        protected override async ETTask Run(Scene scene, CoolDownChange args)
        {
            Unit unit = args.Unit;
            if (unit == null || unit.IsDisposed || !unit.IsMyUnit(scene))
            {
                return;
            }

            UI ui = scene.GetComponent<UIComponent>()?.Get(UIType.UISkillOperation);
            UISkillOperationComponent comp = ui?.GetComponent<UISkillOperationComponent>();
            if (comp == null)
            {
                return;
            }

            UISkillOperationCooldownHelper.SyncCooldownMasksFromUnit(comp);
            await ETTask.CompletedTask;
        }
    }
}