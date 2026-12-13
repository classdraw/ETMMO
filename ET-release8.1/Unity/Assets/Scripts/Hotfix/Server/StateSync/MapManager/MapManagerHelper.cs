using System.Collections.Generic;

namespace ET.Server
{
    public static class MapManagerHelper
    {
        /// <summary>
        /// 传送前调用，如果没有这个地图就创建
        /// </summary>
        /// <param name="scene"></param>
        /// <param name="mapConfigId"></param>
        /// <param name="id"></param>
        /// <param name="zone"></param>
        /// <returns></returns>
        public static async ETTask<(int, ActorId)> GetMapActorId(Scene scene,int mapConfigId,long mapFiberId, int? zone = default)
        {
            if (scene == null || scene.IsDisposed)
            {
                Log.Error("[MapManager] GetMapActorId scene is null");
                return (ErrorCode.ERR_EnterMapError, default);
            }

            int zoneId = zone ?? scene.Zone();
            if (!StartSceneConfigCategory.Instance.MapManagerConfigs.TryGetValue(zoneId, out StartSceneConfig sceneConfig))
            {
                Log.Error($"[MapManager] 无 MapManager 配置 zone={zoneId} mapConfigId={mapConfigId}");
                return (ErrorCode.ERR_EnterMapError, default);
            }

            Scene root = scene.Root();
            MessageSender messageSender = root?.GetComponent<MessageSender>();
            if (messageSender == null)
            {
                Log.Error(
                    $"[MapManager] MessageSender 未挂载，Process=2 须 --Console=1 且已更新 FiberInit_Robot；scene={scene.Name} process={scene.Fiber().Process}");
                return (ErrorCode.ERR_EnterMapError, default);
            }

            O2M_GetMapActorIdRequest request = O2M_GetMapActorIdRequest.Create();
            request.MapConfigId = mapConfigId;
            request.Id = mapFiberId;
            M2O_GetMapActorIdResponse resp =
                await messageSender.Call(sceneConfig.ActorId, request, needException: false) as M2O_GetMapActorIdResponse;
            if (resp != null && resp.Error == ErrorCore.ERR_RpcFail && !string.IsNullOrEmpty(resp.Message))
            {
                Log.Error($"[MapManager] GetMapActorId RpcFail: {resp.Message}");
            }
            if (resp == null)
            {
                Log.Error($"[MapManager] GetMapActorId 无响应 zone={zoneId} map={mapConfigId}（游戏服 Process=1 是否已启动）");
                return (ErrorCode.ERR_EnterMapError, default);
            }

            return (resp.Error, resp.ActorId);
        }
        
        public static void EnterMap(Scene scene, long id, int mapId, ActorId sceneInstanceId)
        {
            StartSceneConfig sceneConfig = StartSceneConfigCategory.Instance.MapManagerConfigs[scene.Zone()];
            O2M_EnterMap request = O2M_EnterMap.Create();
            request.MapConfigId = mapId;
            request.Id = id;
            request.MapActorId = sceneInstanceId;
            scene.Root().GetComponent<MessageSender>().Send(sceneConfig.ActorId, request);
        }
        
        public static async ETTask<(int, ActorId)> CreateMap(Scene scene, int mapId, CreateMapCtx ctx)
        {
            StartSceneConfig sceneConfig = StartSceneConfigCategory.Instance.MapManagerConfigs[scene.Zone()];
            O2M_CreateMapRequest request = O2M_CreateMapRequest.Create();
            request.MapConfigId = mapId;
            request.Ctx = ctx;
            var resp = await scene.Root().GetComponent<MessageSender>().Call(sceneConfig.ActorId, request) as M2O_CreateMapResponse;
            if (resp.Error != ErrorCode.ERR_Success)
            {
                return (resp.Error, default);
            }

            return (ErrorCode.ERR_Success, resp.ActorId);
        }

        public static async ETTask<(int error, int dayNightValue, int gameDayTimeSeconds, int totalCycleMs, string message)> GMNextDayNightAsync(
            Scene mapScene)
        {
            if (mapScene == null || mapScene.IsDisposed)
            {
                return (ErrorCode.ERR_EnterMapError, 0, 0, 0, "地图场景无效");
            }

            if (!StartSceneConfigCategory.Instance.MapManagerConfigs.TryGetValue(mapScene.Zone(), out StartSceneConfig sceneConfig))
            {
                return (ErrorCode.ERR_EnterMapError, 0, 0, 0, "MapManager 未配置");
            }

            MessageSender messageSender = mapScene.Root().GetComponent<MessageSender>();
            if (messageSender == null)
            {
                return (ErrorCode.ERR_EnterMapError, 0, 0, 0, "MessageSender 未找到");
            }

            O2M_GMNextDayNightRequest request = O2M_GMNextDayNightRequest.Create();
            M2O_GMNextDayNightResponse resp =
                await messageSender.Call(sceneConfig.ActorId, request, needException: false) as M2O_GMNextDayNightResponse;

            if (resp == null)
            {
                return (ErrorCode.ERR_EnterMapError, 0, 0, 0, "MapManager 无响应");
            }

            return (resp.Error, resp.DayNightValue, resp.GameDayTimeSeconds, resp.TotalCycleMilliseconds, resp.Message);
        }
    }
}

