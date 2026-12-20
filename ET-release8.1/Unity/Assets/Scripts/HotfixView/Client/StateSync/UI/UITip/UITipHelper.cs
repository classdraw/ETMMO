using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 浮动技能/物品说明 Tip。传入目标 <see cref="RectTransform"/> 与文案即可；
    /// 高度随 Title/Desc 自动伸缩，箭头朝向与面板方位由屏幕空间自动选择。
    /// </summary>
    public static class UITipHelper
    {
        public static void Show(Scene scene, RectTransform target, string title, bool showBgClose = false)
        {
            ShowAsync(scene, target, title, null, showBgClose).Coroutine();
        }

        public static void Show(Scene scene, RectTransform target, string title, string desc, bool showBgClose = false)
        {
            ShowAsync(scene, target, title, desc, showBgClose).Coroutine();
        }

        public static async ETTask ShowAsync(Scene scene, RectTransform target, string title, string desc = null, bool showBgClose = false)
        {
            if (scene == null || target == null)
            {
                return;
            }

            UIComponent uiComponent = scene.GetComponent<UIComponent>();
            if (uiComponent == null)
            {
                return;
            }

            UI ui = uiComponent.Get(UIType.UITip);
            if (ui == null)
            {
                ui = await UIHelper.Create(scene, UIType.UITip);
            }

            if (ui == null)
            {
                return;
            }

            ui.Visible(true);
            ui.Interactable(showBgClose);
            ui.GameObject.transform.SetAsLastSibling();
            if (ui.UICanvas != null)
            {
                ui.UICanvas.sortingOrder = (int)UISortingOrder.Tips;
            }

            ui.GetComponent<UITipComponent>()?.Show(target, title, desc, showBgClose);
        }

        public static void Hide(Scene scene)
        {
            if (scene == null)
            {
                return;
            }

            UI ui = scene.GetComponent<UIComponent>()?.Get(UIType.UITip);
            ui?.GetComponent<UITipComponent>()?.Hide();
        }

        public static void Remove(Scene scene)
        {
            if (scene == null)
            {
                return;
            }

            UIHelper.Remove(scene, UIType.UITip).Coroutine();
        }
    }
}