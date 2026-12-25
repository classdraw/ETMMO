using System;
using System.Collections.Generic;
using System.IO;

namespace ET.Client
{
    [Event(SceneType.Main)]
    public class EntryEvent3_InitClient: AEvent<Scene, EntryEvent3>
    {
        protected override async ETTask Run(Scene root, EntryEvent3 args)
        {
            GlobalComponent globalComponent = root.AddComponent<GlobalComponent>();

            root.AddComponent<ResourcesLoaderComponent>();
            root.AddComponent<IconAtlasComponent>();
            root.AddComponent<PoolComponent>();
            //显示层框架入口 资源加载用到ResourcesLoaderComponent 在这个后面
            await root.AddComponent<TEngineComponent>().Init();
            //相机需要一些准备（MainCamera + CameraRoot）
            await root.AddComponent<CameraPlayComponent>().Init();
            // 分部件外显配置（FrameRoleTexture_*）；未进包或未启用创角换装时不要加载
            RoleTextureComponent roleTextureComponent = root.AddComponent<RoleTextureComponent>();
            root.AddComponent<LoginRoleModelPreviewComponent>();
            // roleTextureComponent.LoadConfigOnInit = true;
            await roleTextureComponent.Init();
            //hud需要一些准备
            root.AddComponent<HudComponent>();
            
            root.AddComponent<UIGlobalComponent>();
            root.AddComponent<UIComponent>();
            
            root.AddComponent<PlayerComponent>();
            root.AddComponent<NetworkCacheComponent>();
            root.AddComponent<CurrentScenesComponent>();

            root.AddComponent<ClientKnapsackComponent>();
            
            root.AddComponent<RankComponent>();
            
            // 根据配置修改掉Main Fiber的SceneType
            SceneType sceneType = EnumHelper.FromString<SceneType>(globalComponent.GlobalConfig.AppType.ToString());
            root.SceneType = sceneType;

            await EventSystem.Instance.PublishAsync(root, new AppStartInitFinish());

            // 图集预加载不阻塞进登录界面；背包等打开前通常已索引完成
            ClientPreloadHelper.PreloadOnStartupAsync(root).Coroutine();
            //await EventSystem.Instance.PublishAsync(root, new TestEventSee());
        }
    }
}