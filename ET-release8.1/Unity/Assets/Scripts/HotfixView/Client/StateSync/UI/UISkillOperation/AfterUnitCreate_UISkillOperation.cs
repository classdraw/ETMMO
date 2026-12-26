namespace ET.Client
{
    [Event(SceneType.Current)]
    public class AfterUnitCreate_UISkillOperation : AEvent<Scene, AfterUnitCreate>
    {
        protected override async ETTask Run(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            if (unit == null || unit.IsDisposed || !unit.IsMyUnit(scene) || !unit.IsPlayer())
            {
                return;
            }

            UI ui = scene.GetComponent<UIComponent>()?.Get(UIType.UISkillOperation);
            UISkillOperationComponent comp = ui?.GetComponent<UISkillOperationComponent>();
            if (comp == null)
            {
                return;
            }

            await UISkillOperationSlotHelper.RefreshAllSlotsAsync(comp);
        }
    }
}