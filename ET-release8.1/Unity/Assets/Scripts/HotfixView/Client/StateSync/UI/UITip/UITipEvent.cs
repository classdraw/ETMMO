using UnityEngine;

namespace ET.Client
{
    // UISkill/UIBag 等为 Popup(2)；UITip 用 Tips(3) 画在最上面
    [UIEvent(UIType.UITip, (int)UISortingOrder.Tips, false)]
    [FriendOf(typeof(UIGlobalComponent))]
    public class UITipEvent : AUIEvent
    {
        public override async ETTask<UI> OnCreate(UIComponent uiComponent)
        {
            string assetsName = $"Assets/Bundles/UI/UITip/{UIType.UITip}.prefab";
            GameObject bundleGameObject = await uiComponent.Scene().GetComponent<ResourcesLoaderComponent>()
                .LoadAssetAsync<GameObject>(assetsName);
            GameObject gameObject = UnityEngine.Object.Instantiate(bundleGameObject, uiComponent.UIGlobalComponent.UICanvas);
            gameObject.SetActive(true);
            UI ui = uiComponent.AddChild<UI, string, GameObject, int>(UIType.UITip, gameObject,
                UIEventComponent.Instance.UISortingOrders[UIType.UITip]);
            ui.AddComponent<UITipComponent>();
            return ui;
        }

        public override void OnRemove(UIComponent uiComponent)
        {
        }
    }
}