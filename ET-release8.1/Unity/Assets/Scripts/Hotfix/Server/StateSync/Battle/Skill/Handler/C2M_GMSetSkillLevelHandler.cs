namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class C2M_GMSetSkillLevelHandler : MessageLocationHandler<Unit, C2M_GMSetSkillLevel, M2C_GMSetSkillLevel>
    {
        protected override async ETTask Run(Unit unit, C2M_GMSetSkillLevel request, M2C_GMSetSkillLevel response)
        {
            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                response.Error = ErrorCode.ERR_GMSetSkillLevelError;
                return;
            }

            int skillConfigId = request.CastConfigId;
            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                if (SkillConfigLookup.TryGetSkillIdByCastId(skillConfigId, out int mappedSkillId))
                {
                    Log.Console($"[GM] 学技能入参为 CastId={skillConfigId}，已映射为 SkillConfig.Id={mappedSkillId}（等级与消耗均按 skillId 存读）");
                    skillConfigId = mappedSkillId;
                }
                else
                {
                    response.Error = ErrorCode.ERR_CastArgsError;
                    return;
                }
            }

            if (request.Level < 1)
            {
                response.Error = ErrorCode.ERR_GMSetSkillLevelError;
                return;
            }

            skillStatus.SetSkillLevel(skillConfigId, request.Level);
            await ETTask.CompletedTask;
        }
    }
}