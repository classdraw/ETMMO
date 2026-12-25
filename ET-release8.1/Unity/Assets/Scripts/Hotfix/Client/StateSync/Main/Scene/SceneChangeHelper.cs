namespace ET.Client
{
    public static partial class SceneChangeHelper
    {
        // 场景切换协程
        public static async ETTask SceneChangeTo(Scene root, string sceneName, long sceneInstanceId)
        {
            root.RemoveComponent<AIComponent>();
            
            CurrentScenesComponent currentScenesComponent = root.GetComponent<CurrentScenesComponent>();
            currentScenesComponent.Scene?.Dispose(); // 删除之前的CurrentScene，创建新的
            Scene currentScene = CurrentSceneFactory.Create(sceneInstanceId, sceneName, currentScenesComponent);
            UnitComponent unitComponent = currentScene.AddComponent<UnitComponent>();

            await EventSystem.Instance.PublishAsync(currentScene, new AfterCreateCurrentScene());

            // 必须先挂上 Wait，再加载场景：服务端在 M2C_StartSceneChange 后会立刻发 M2C_CreateMyUnit，Notify 无等待者会直接丢弃
            ObjectWait objectWait = root.GetComponent<ObjectWait>();
            ETTask<Wait_CreateMyUnit> createMyUnitTask = objectWait.Wait<Wait_CreateMyUnit>();
            await EventSystem.Instance.PublishAsync(root, new SceneChangeStart());

            Wait_CreateMyUnit waitCreateMyUnit = await createMyUnitTask;
            if (waitCreateMyUnit.Message == null)
            {
                Log.Error($"SceneChangeTo 未收到 CreateMyUnit，Error={waitCreateMyUnit.Error}");
                objectWait.Notify(new Wait_SceneChangeFinish { Error = waitCreateMyUnit.Error });
                return;
            }

            M2C_CreateMyUnit m2CCreateMyUnit = waitCreateMyUnit.Message;
            Unit unit = UnitFactory.Create(currentScene, m2CCreateMyUnit.Unit);
            unitComponent.Add(unit);
            root.GetComponent<PlayerComponent>().MyId = unit.Id;
            root.RemoveComponent<AIComponent>();

            await EventSystem.Instance.PublishAsync(currentScene, new SceneChangeFinish());
            await EventSystem.Instance.PublishAsync(root, new SceneChangeFinish());
            // 通知等待场景切换的协程
            root.GetComponent<ObjectWait>().Notify(new Wait_SceneChangeFinish());
        }

        /// <summary>
        /// 客户端主动切场景：不等待 M2C_CreateMyUnit，仅走 SceneChangeStart / LoadScene 与 SceneChangeFinish。
        /// </summary>
        public static async ETTask SceneChangeToSimple(Scene root, string sceneName, long sceneInstanceId)
        {
            root.RemoveComponent<AIComponent>();

            CurrentScenesComponent currentScenesComponent = root.GetComponent<CurrentScenesComponent>();
            currentScenesComponent.Scene?.Dispose();
            Scene currentScene = CurrentSceneFactory.Create(sceneInstanceId, sceneName, currentScenesComponent);
            currentScene.AddComponent<UnitComponent>();

            await EventSystem.Instance.PublishAsync(currentScene, new AfterCreateCurrentScene());
            await EventSystem.Instance.PublishAsync(root, new SceneChangeStart());

            root.RemoveComponent<AIComponent>();

            await EventSystem.Instance.PublishAsync(currentScene, new SceneChangeFinish());
            await EventSystem.Instance.PublishAsync(root, new SceneChangeFinish());
            root.GetComponent<ObjectWait>().Notify(new Wait_SceneChangeFinish());
        }
    }
}
