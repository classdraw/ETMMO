namespace ET.Client
{
    public static class SkillEquipHelper
    {
        public static async ETTask<bool> SetSkillEquipSlot(Scene root, int slotIndex, int skillConfigId)
        {
            if (root == null || !SkillEquipDefine.IsManualEquipSlot(slotIndex))
            {
                return false;
            }

            C2M_SetSkillEquipSlot request = C2M_SetSkillEquipSlot.Create();
            request.SlotIndex = slotIndex;
            request.SkillConfigId = skillConfigId;
            M2C_SetSkillEquipSlot response =
                await root.GetComponent<ClientSenderComponent>().Call(request) as M2C_SetSkillEquipSlot;
            if (response == null)
            {
                Log.Warning("[UISkill] SetSkillEquipSlot 无响应");
                return false;
            }

            if (response.Error != ErrorCode.ERR_Success)
            {
                Log.Info($"[UISkill] 技能装配失败 Error={response.Error} {response.Message}");
                return false;
            }

            ApplySetSkillEquipSlotResult(root, response);
            return true;
        }

        public static void ApplySetSkillEquipSlotResult(Scene root, M2C_SetSkillEquipSlot response)
        {
            if (root == null || response == null)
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
            skillStatus.ApplyEquippedSlots(response.EquippedSlots);

            Scene currentScene = root.CurrentScene();
            if (currentScene != null)
            {
                EventSystem.Instance.Publish(currentScene, new SkillEquipSlotsChanged());
            }
        }
    }
}