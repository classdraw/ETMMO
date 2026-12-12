using System;
using Unity.Mathematics;

namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class M2M_UnitTransferRequestHandler: MessageHandler<Scene, M2M_UnitTransferRequest, M2M_UnitTransferResponse>
    {
        protected override async ETTask Run(Scene root, M2M_UnitTransferRequest request, M2M_UnitTransferResponse response)
        {
            UnitComponent unitComponent = root.GetComponent<UnitComponent>();
            Unit unit = MongoHelper.Deserialize<Unit>(request.Unit);

            unitComponent.AddChild(unit);
            unitComponent.Add(unit);

            /*
            foreach (byte[] bytes in request.Entitys)
            {
                Entity entity = MongoHelper.Deserialize<Entity>(bytes);
                unit.AddComponent(entity);
            }*/
            unit.AddComponent<UnitDBSaveComponent>();
            //从传送后对象把bytes带过去
            for (var i = 0; i < request.Entitys.Count; i++)
            {
                string k = request.Types[i];
                Type t = CodeTypes.Instance.GetType(k);
                byte[] v = request.Entitys[i];
                //这里不用自己添加  在UnitGetComponent事件里 如果发现没有这个组件 那么会从UnitDBSaveComponent序列化出来
                //Entity entity = MongoHelper.Deserialize<Entity>(v);
                //unit.AddComponent(entity);
                unit.GetComponent<UnitDBSaveComponent>().AddToBytes(t,v);
            }
            
            UnitHelper.ChangeMap(unit,request.MapId,root.Fiber.Id);
            
            UnitHelper.AfterTransfer(unit, root,request);
            if (request.IsEnterGame)
            {   //只要是登陆 都发送离线消息，角色相关数据等 活动账号数据
                await UnitHelper.DealOfflineMsg(unit);
                UnitLoginSceneInitHelper.Apply(unit, persistToCache: false);
            }

            // 通知客户端开始切场景
            M2C_StartSceneChange m2CStartSceneChange = M2C_StartSceneChange.Create();
            m2CStartSceneChange.SceneInstanceId = root.InstanceId;
            m2CStartSceneChange.SceneName = root.Name;
            await unit.SendToClient(m2CStartSceneChange);
            
            // 通知客户端创建My Unit
            M2C_CreateMyUnit m2CCreateUnits = M2C_CreateMyUnit.Create();
            m2CCreateUnits.Unit = UnitHelper.CreateUnitInfo(unit);
            await unit.SendToClient(m2CCreateUnits);
            await CoolDownNoticeHelper.SyncAllCoolDowns(unit);
            DayNightNoticeHelper.SyncToUnit(unit);
            
            ItemNoticeHelper.SyncAllKnapsackItems(unit);
            
            RankHelper.AddOrUpdateLevelRank(unit);

            // 加入aoi
            unit.AddComponent<AOIEntity, int, float3>(unit.Config().Aoi, unit.Position);
            
            if (request.IsEnterGame)
            {
                //unit.GetComponent<UnitBasic>().LastLoginTime = TimeInfo.Instance.Frame;
                EventSystem.Instance.Publish(root, new UnitEnterGame() { Unit = unit });
            }

            // 解锁location，可以接收发给Unit的消息
            await root.Root().GetComponent<LocationProxyComponent>().UnLock(LocationType.Unit, unit.Id, request.OldActorId, unit.GetActorId());
        }
    }
}