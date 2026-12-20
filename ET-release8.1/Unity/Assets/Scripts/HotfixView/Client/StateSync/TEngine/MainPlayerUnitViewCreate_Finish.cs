namespace ET.Client
{
    /// <summary>
    /// 主角创建成功后处理逻辑
    /// </summary>
    [Event(SceneType.StateSync)]
    public class MainPlayerUnitViewCreate_Finish : AEvent<Scene, MainPlayerUnitViewCreate>
    {
        protected override async ETTask Run(Scene root, MainPlayerUnitViewCreate args)
        {
            Unit unit = args.Unit;
            GameObjectComponent gameObjectComponent = unit?.GetComponent<GameObjectComponent>();
            if (gameObjectComponent == null)
            {
                return;
            }

            MainPlayerSpecialPresentationComponent presentation = unit.GetComponent<MainPlayerSpecialPresentationComponent>();
            if (presentation == null)
            {
                presentation = unit.AddComponent<MainPlayerSpecialPresentationComponent>();
            }

            ResourcesLoaderComponent loader = root.GetComponent<ResourcesLoaderComponent>();
            await presentation.InitAsync(loader);

            root.GetComponent<CameraPlayComponent>()?.BindPlayer(gameObjectComponent.GameObject);

            Scene currentScene = root.CurrentScene();
            UI mainUi = currentScene?.GetComponent<UIComponent>()?.Get(UIType.UIMain);
            UIMainComponent main = mainUi?.GetComponent<UIMainComponent>();
            if (main != null)
            {
                await UIMainHeadHelper.RefreshFromUnitAsync(main, unit);
            }

            await ETTask.CompletedTask;
        }
    }
}