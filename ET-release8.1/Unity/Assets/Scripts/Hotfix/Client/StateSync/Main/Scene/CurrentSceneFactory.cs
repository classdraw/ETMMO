namespace ET.Client
{
    public static class CurrentSceneFactory
    {
        public static Scene Create(long id, string name, CurrentScenesComponent currentScenesComponent)
        {
            Scene currentScene = EntitySceneFactory.CreateScene(currentScenesComponent, id, IdGenerater.Instance.GenerateInstanceId(), SceneType.Current, name);
            currentScenesComponent.Scene = currentScene;
            // AfterCreateCurrentScene 由 SceneChangeHelper 中 PublishAsync 等待完成后再 SceneChangeStart，避免与场景加载竞态
            return currentScene;
        }
    }
}