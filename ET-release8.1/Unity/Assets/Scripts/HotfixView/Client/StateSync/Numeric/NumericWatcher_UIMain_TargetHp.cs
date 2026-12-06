namespace ET.Client
{
    [NumericWatcher(SceneType.Current, NumericType.Hp)]
    public class NumericWatcher_UIMain_TargetHp : INumericWatcher
    {
        public void Run(Unit unit, NumbericChange args)
        {
            UIMainTargetHelper.RefreshTargetFrameIfSelected(unit);
        }
    }

    [NumericWatcher(SceneType.Current, NumericType.MaxHp)]
    public class NumericWatcher_UIMain_TargetMaxHp : INumericWatcher
    {
        public void Run(Unit unit, NumbericChange args)
        {
            UIMainTargetHelper.RefreshTargetFrameIfSelected(unit);
        }
    }
}