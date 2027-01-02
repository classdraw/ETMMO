using Unity.Mathematics;

namespace ET.Client
{
    [MessageHandler(SceneType.StateSync)]
    [FriendOf(typeof(ClientCastComponent))]
    public class M2C_CastStartHandler: MessageHandler<Scene,M2C_CastStart>
    {
        protected override async ETTask Run(Scene root, M2C_CastStart message)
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
            if (clientCastComponent == null||clientCastComponent.IsDisposed)
            {
                return;
            }

            ApplyCasterForward(caster, message.Forward);

            caster.CreateAndAddCast(message);

            CastStart castStart = new CastStart();
            castStart.CastId = message.CastId;
            castStart.CasterId = message.CasterId;
            castStart.CasterConfigId = message.CastConfigId;
            castStart.PlayDurationMs = message.PlayDurationMs;
            castStart.RuntimeHitCount = message.RuntimeHitCount;
            castStart.InputPos = message.InputPos;
            EventSystem.Instance.Publish(currentScene, castStart);
            await ETTask.CompletedTask;
        }

        private static void ApplyCasterForward(Unit caster, float3 forward)
        {
            forward.y = 0;
            if (math.lengthsq(forward) <= math.EPSILON)
            {
                return;
            }

            caster.Forward = math.normalize(forward);
        }
    }
}
