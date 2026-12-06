namespace ET.Client
{
    internal static class UIMainTargetHelper
    {
        /// <summary>目标仍存活、仍在场景且模型可见（未离开 AOI 等）。</summary>
        public static bool IsTargetAvailable(Unit target)
        {
            if (target == null || target.IsDisposed)
            {
                return false;
            }

            NumericComponent numeric = target.GetComponent<NumericComponent>();
            if (numeric == null || numeric[NumericType.Hp] <= 0)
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