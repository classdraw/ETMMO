namespace ET.Server
{
    [MessageHandler(SceneType.Map)]
    public class C2M_SetSkillEquipSlotHandler : MessageLocationHandler<Unit, C2M_SetSkillEquipSlot, M2C_SetSkillEquipSlot>
    {
        protected override async ETTask Run(Unit unit, C2M_SetSkillEquipSlot request, M2C_SetSkillEquipSlot response)
        {
            if (!PlayerSkillHelper.TrySetSkillEquipSlot(
                    unit,
                    request.SlotIndex,
                    request.SkillConfigId,
                    out System.Collections.Generic.Dictionary<int, int> equippedSlots,
                    out string message))
            {
                response.Error = ErrorCode.ERR_SetSkillEquipSlotError;
                response.Message = message;
                return;
            }

            response.SlotIndex = request.SlotIndex;
            response.SkillConfigId = request.SkillConfigId;
            foreach (System.Collections.Generic.KeyValuePair<int, int> kv in equippedSlots)
            {
                response.EquippedSlots[kv.Key] = kv.Value;
            }

            response.Message = message;
            await ETTask.CompletedTask;
        }
    }
}