using System.Collections.Generic;

namespace ET.Client
{
    [MessageHandler(SceneType.StateSync)]
    [FriendOf(typeof(ClientCast))]
    [FriendOf(typeof(ClientCastComponent))]
    public class M2C_CastHitHandler: MessageHandler<Scene,M2C_CastHit>
    {
        protected override async ETTask Run(Scene root, M2C_CastHit message)
        {
            Scene currentScene = root.CurrentScene();
            UnitComponent unitComponent = currentScene?.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return;
            }
            
            Unit caster = unitComponent.Get(message.CasterId);
            if (caster == null || caster.IsDisposed)
            {
                return;
            }

            ClientCastComponent clientCastComponent = caster.GetComponent<ClientCastComponent>();
            if (clientCastComponent == null || clientCastComponent.IsDisposed)
            {
                return;
            }

            ClientCast clientCast = clientCastComponent.Get(message.CastId);

            int castConfigId = 0;
            int runtimeHitCount = 0;
            Unity.Mathematics.float3 inputPos = default;
            List<long> targetIds = message.TargetsId;

            if (clientCast != null && !clientCast.IsDisposed)
            {
                castConfigId = clientCast.ConfigId;
                runtimeHitCount = clientCast.RuntimeHitCount;
                inputPos = clientCast.InputPos;
                clientCast.TargetsId.Clear();
                if (message.TargetsId != null)
                {
                    clientCast.TargetsId.AddRange(message.TargetsId);
                }

                targetIds = clientCast.TargetsId;
            }
            else if (clientCastComponent.FinishedCastViewSnapshots.TryGetValue(message.CastId,
                         out ClientCastViewSnapshot snapshot))
            {
                castConfigId = snapshot.ConfigId;
                runtimeHitCount = snapshot.RuntimeHitCount;
                inputPos = snapshot.InputPos;
            }

            if (castConfigId <= 0 || !CastConfigCategory.Instance.Contain(castConfigId))
            {
                return;
            }

            CastConfig castConfig = CastConfigCategory.Instance.Get(castConfigId);

            void FillCastHitCommon(ref CastHit hit)
            {
                hit.CastId = message.CastId;
                hit.CasterId = message.CasterId;
                hit.HitIndex = message.HitIndex;
                hit.CastConfigId = castConfigId;
                hit.InputPos = inputPos;
                hit.RuntimeHitCount = runtimeHitCount;
            }

            if (!message.IsSelf && (SelectType)castConfig.SelectType == SelectType.Position)
            {
                CastHit groundHit = new CastHit();
                FillCastHitCommon(ref groundHit);
                groundHit.TargetId = 0;
                groundHit.IsSelf = false;
                EventSystem.Instance.Publish(currentScene, groundHit);
            }

            if (targetIds == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            foreach (long targetId in targetIds)
            {
                Unit target = unitComponent.Get(targetId);
                if (target==null||target.IsDisposed)
                {
                    continue;
                }
                Log.Console($" 玩家 {message.CasterId} 技能 {message.CastId} 命中 {targetId} ");
                CastHit castHit = new CastHit();
                FillCastHitCommon(ref castHit);
                castHit.TargetId = targetId;
                castHit.IsSelf = message.IsSelf;
                EventSystem.Instance.Publish(currentScene, castHit);
            }

            await ETTask.CompletedTask;
        }
    }
}
