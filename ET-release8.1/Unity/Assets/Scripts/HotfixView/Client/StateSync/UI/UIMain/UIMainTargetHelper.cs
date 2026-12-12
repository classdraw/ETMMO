namespace ET.Client
{
    [FriendOfAttribute(typeof(ET.Client.OperaComponent))]
    internal static class UIMainTargetHelper
    {
        /// <summary>目标仍在当前场景 AOI 内且模型已创建（死亡不清选中，仅实体移除时失效）。</summary>
        public static bool IsTargetAvailable(Unit target)
        {
            if (target == null || target.IsDisposed)
            {
                return false;
            }

            GameObjectComponent view = target.GetComponent<GameObjectComponent>();
            if (view == null || view.GameObject == null)
            {
                return false;
            }

            return true;
        }

        public static void RefreshTargetFrame(Scene currentScene)
        {
            if (currentScene == null)
            {
                return;
            }

            UIComponent uiComponent = currentScene.GetComponent<UIComponent>();
            UI mainUi = uiComponent?.Get(UIType.UIMain);
            mainUi?.GetComponent<UIMainComponent>()?.RefreshTargetFrame();
        }

        public static void RefreshTargetFrameIfSelected(Unit unit)
        {
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            Scene currentScene = unit.Scene();
            OperaComponent opera = currentScene?.GetComponent<OperaComponent>();
            if (opera == null || opera.TargetUnitId != unit.Id)
            {
                return;
            }

            RefreshTargetFrame(currentScene);
        }
    }
}