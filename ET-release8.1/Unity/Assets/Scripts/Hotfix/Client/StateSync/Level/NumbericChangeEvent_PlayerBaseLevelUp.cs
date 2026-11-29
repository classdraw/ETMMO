namespace ET.Client
{
    /// <summary>
    /// 将主角等级数值变更转换为 <see cref="PlayerBaseLevelUp"/> 业务事件（过滤创角/初始同步等 Old=0 的情况）。
    /// </summary>
    [Event(SceneType.Current)]
    public class NumbericChangeEvent_PlayerBaseLevelUp : AEvent<Scene, NumbericChange>
    {
        protected override async ETTask Run(Scene scene, NumbericChange args)
        {
            if (args.NumericType != NumericType.Level)
            {
                await ETTask.CompletedTask;
                return;
            }

            if (args.New <= args.Old || args.Old <= 0)
            {
                await ETTask.CompletedTask;
                return;
            }

            Unit unit = args.Unit;
            if (unit == null || unit.IsDisposed || !unit.IsPlayer())
            {
                await ETTask.CompletedTask;
                return;
            }

            PlayerComponent playerComponent = scene.Root().GetComponent<PlayerComponent>();
            if (playerComponent == null || unit.Id != playerComponent.MyId)
            {
                await ETTask.CompletedTask;
                return;
            }

            EventSystem.Instance.Publish(scene, new PlayerBaseLevelUp
            {
                Unit = unit,
                OldLevel = (int)args.Old,
                NewLevel = (int)args.New,
            });

            await ETTask.CompletedTask;
        }
    }
}