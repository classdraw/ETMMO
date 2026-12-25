namespace ET.Client
{
    public static class SkillPointsHelper
    {
        public static async ETTask<bool> AddSkillLevel(Scene root, int skillConfigId)
        {
            if (root == null || skillConfigId <= 0)
            {
                return false;
            }

            C2M_AddSkillLevel request = C2M_AddSkillLevel.Create();
            request.SkillConfigId = skillConfigId;
            M2C_AddSkillLevel response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_AddSkillLevel;
            if (response == null)
            {
                Log.Warning("[UISkill] AddSkillLevel 无响应");
                return false;
            }

            if (response.Error != ErrorCode.ERR_Success)
            {
                Log.Info($"[UISkill] 加点失败 Error={response.Error} {response.Message}");
                return false;
            }

            ApplyAddSkillLevelResult(root, response);
            return true;
        }

        public static void ApplyAddSkillLevelResult(Scene root, M2C_AddSkillLevel response)
        {
            if (root == null || response == null || response.SkillConfigId <= 0)
            {
                return;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(root.CurrentScene());
            if (myUnit == null || myUnit.IsDisposed)
            {
                return;
            }

            ClientSkillStatusComponent skillStatus = myUnit.GetComponent<ClientSkillStatusComponent>()
                ?? myUnit.AddComponent<ClientSkillStatusComponent>();
            skillStatus.SetSkillLevel(response.SkillConfigId, response.NewLevel);

            NumericComponent numeric = myUnit.GetComponent<NumericComponent>();
            if (numeric != null)
            {
                numeric.Set(NumericType.RemainingSkillPoints, response.RemainingSkillPoints);
            }
        }
    }
}