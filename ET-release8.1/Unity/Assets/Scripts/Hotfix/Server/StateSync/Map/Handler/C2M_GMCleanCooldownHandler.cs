namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class C2M_GMCleanCooldownHandler : MessageLocationHandler<Unit, C2M_GMCleanCooldown, M2C_GMCleanCooldown>
    {
        protected override async ETTask Run(Unit unit, C2M_GMCleanCooldown request, M2C_GMCleanCooldown response)
        {
            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                response.Error = ErrorCode.ERR_GMCleanCooldownError;
                response.Message = "SkillStatusComponent 为空";
                return;
            }

            int cleared = skillStatus.GmClearAllCoolDowns();
            response.ClearedCount = cleared;
            response.Message = cleared > 0 ? $"已清除 {cleared} 个技能 CD" : "当前无技能 CD";
            await ETTask.CompletedTask;
        }
    }
}