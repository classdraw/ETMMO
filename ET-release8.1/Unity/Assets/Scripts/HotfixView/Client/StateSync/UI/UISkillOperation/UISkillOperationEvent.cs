using UnityEngine;

namespace ET.Client
{
    [UIEvent(UIType.UISkillOperation, (int)UISortingOrder.UI, false)]
    [FriendOf(typeof(UIGlobalComponent))]
    public class UISkillOperationEvent : AUIEvent
    {
        public override async ETTask<UI> OnCreate(UIComponent uiComponent)
        {
            string assetsName = $"Assets/Bundles/UI/SkillOperation/{UIType.UISkillOperation}.prefab";
            GameObject bundleGameObject = await uiComponent.Scene().GetComponent<ResourcesLoaderComponent>()
                .LoadAssetAsync<GameObject>(assetsName);
            GameObject gameObject = UnityEngine.Object.Instantiate(bundleGameObject, uiComponent.UIGlobalComponent.UICanvas);
            UI ui = uiComponent.AddChild<UI, string, GameObject, int>(
                UIType.UISkillOperation,
                gameObject,
                UIEventComponent.Instance.UISortingOrders[UIType.UISkillOperation]);
            ui.AddComponent<UISkillOperationComponent>();
            return ui;
        }

        public override void OnRemove(UIComponent uiComponent)
        {
        }
    }
}