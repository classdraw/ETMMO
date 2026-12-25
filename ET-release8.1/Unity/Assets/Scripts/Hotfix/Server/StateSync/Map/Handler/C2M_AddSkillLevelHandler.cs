namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class C2M_AddSkillLevelHandler : MessageLocationHandler<Unit, C2M_AddSkillLevel, M2C_AddSkillLevel>
    {
        protected override async ETTask Run(Unit unit, C2M_AddSkillLevel request, M2C_AddSkillLevel response)
        {
            if (!PlayerSkillHelper.TryAddSkillLevel(
                    unit,
                    request.SkillConfigId,
                    out int newLevel,
                    out int remainingSkillPoints,
                    out string message))
            {
                response.Error = ErrorCode.ERR_AddSkillLevelError;
                response.Message = message;
                return;
            }

            response.SkillConfigId = request.SkillConfigId;
            response.NewLevel = newLevel;
            response.RemainingSkillPoints = remainingSkillPoints;
            response.Message = message;
            await ETTask.CompletedTask;
        }
    }
}