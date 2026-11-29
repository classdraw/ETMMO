namespace ET.Client
{
    [Event(SceneType.Current)]
    public class PlayerBaseLevelUp_PlayView : AEvent<Scene, PlayerBaseLevelUp>
    {
        private const int LevelUpEffectConfigId = 22004;

        protected override async ETTask Run(Scene scene, PlayerBaseLevelUp args)
        {
            Unit unit = args.Unit;
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            MountComponent mountComponent = unit.GetComponent<MountComponent>();
            if (mountComponent == null || mountComponent.IsDisposed)
            {
                return;
            }

            await mountComponent.MountEffect(LevelUpEffectConfigId);
        }
    }
}