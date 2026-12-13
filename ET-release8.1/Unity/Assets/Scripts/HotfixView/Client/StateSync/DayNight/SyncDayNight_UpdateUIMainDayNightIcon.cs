namespace ET.Client
{
    [Event(SceneType.Current)]
    public class SyncDayNight_UpdateUIMainDayNightIcon : AEvent<Scene, SyncDayNight>
    {
        protected override async ETTask Run(Scene scene, SyncDayNight args)
        {
            UIComponent uiComponent = scene.GetComponent<UIComponent>();
            if (uiComponent == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            UI mainUi = uiComponent.Get(UIType.UIMain);
            UIMainComponent main = mainUi?.GetComponent<UIMainComponent>();
            if (main == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            await UIMainDayNightIconHelper.RefreshIconAsync(main, args.DayNightValue);
        }
    }
}