namespace ET.Client
{
    [NumericWatcher(SceneType.Current, NumericType.RemainingSkillPoints)]
    public class NumericWatcher_UISkill_RemainingSkillPoints : INumericWatcher
    {
        public void Run(Unit unit, NumbericChange args)
        {
            Scene scene = unit?.Scene();
            if (unit == null || unit.IsDisposed || scene == null || !unit.IsMyUnit(scene))
            {
                return;
            }
            UIComponent uiComponent = scene?.GetComponent<UIComponent>();
            UISkillComponent uiSkill = uiComponent?.Get(UIType.UISkill)?.GetComponent<UISkillComponent>();
            uiSkill?.RefreshRemainingSkillPointsText();
            if (uiSkill?.SkillAddRequestInFlight != true)
            {
                uiSkill?.RefreshSkillPanel();
            }
        }
    }
}