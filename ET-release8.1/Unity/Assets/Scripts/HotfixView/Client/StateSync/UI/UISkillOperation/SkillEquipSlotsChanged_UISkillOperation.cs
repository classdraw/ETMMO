namespace ET.Client
{
    [Event(SceneType.Current)]
    public class SkillEquipSlotsChanged_UISkillOperation : AEvent<Scene, SkillEquipSlotsChanged>
    {
        protected override async ETTask Run(Scene scene, SkillEquipSlotsChanged args)
        {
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