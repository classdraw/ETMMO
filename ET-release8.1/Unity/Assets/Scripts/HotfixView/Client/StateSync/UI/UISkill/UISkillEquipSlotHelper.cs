using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [FriendOf(typeof(UISkillComponent))]
    public static class UISkillEquipSlotHelper
    {
        private const string RcNameTextKey = "NameText";
        private const string SkillSlotIconChild = "Icon";

        public static void RefreshAllSlots(UISkillComponent self)
        {
            if (self == null)
            {
                return;
            }

            RefreshSlot(self, SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(0), self.m_imgSkillEquip1, self.m_btnNoEquip1);
            RefreshSlot(self, SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(1), self.m_imgSkillEquip2, self.m_btnNoEquip2);
            RefreshSlot(self, SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(2), self.m_imgSkillEquip3, self.m_btnNoEquip3);
        }

        private static void RefreshSlot(UISkillComponent self, int slotIndex, Image iconImage, Button btnUnequip)
        {
            if (iconImage == null)
            {
                return;
            }

            Unit unit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
            ClientSkillStatusComponent skillStatus = unit?.GetComponent<ClientSkillStatusComponent>();
            int skillConfigId = skillStatus?.GetEquippedSkill(slotIndex) ?? 0;
            bool hasEquipped = skillConfigId > 0
                && UISkillPanelHelper.GetUnitSkillLevel(unit, skillConfigId) > 0
                && SkillConfigCategory.Instance.Contain(skillConfigId);

            Text nameText = GetEquipSlotNameText(iconImage);
            if (!hasEquipped)
            {
                iconImage.gameObject.SetActive(false);
                if (nameText != null)
                {
                    nameText.gameObject.SetActive(false);
                }

                if (btnUnequip != null)
                {
                    btnUnequip.gameObject.SetActive(false);
                }

                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            iconImage.gameObject.SetActive(true);
            TryCopySkillIcon(self, skillConfigId, iconImage);

            if (nameText != null)
            {
                nameText.gameObject.SetActive(true);
                nameText.text = skillConfig.Title ?? string.Empty;
            }

            if (btnUnequip != null)
            {
                btnUnequip.gameObject.SetActive(true);
            }
        }

        public static bool TryCopySkillIcon(UISkillComponent self, int skillConfigId, Image dest)
        {
            if (self?.SkillPanelCollector == null || dest == null || skillConfigId <= 0)
            {
                return false;
            }

            GameObject slotRoot = self.SkillPanelCollector.Get<GameObject>(skillConfigId.ToString());
            if (slotRoot == null)
            {
                return false;
            }

            Transform iconNode = slotRoot.transform.Find(SkillSlotIconChild);
            Image src = iconNode?.GetComponent<Image>();
            if (src == null || src.sprite == null)
            {
                return false;
            }

            dest.sprite = src.sprite;
            dest.enabled = true;
            return true;
        }

        private static Text GetEquipSlotNameText(Image equipIcon)
        {
            if (equipIcon == null)
            {
                return null;
            }

            ReferenceCollector rc = equipIcon.transform.parent?.GetComponent<ReferenceCollector>();
            GameObject nameGo = rc?.Get<GameObject>(RcNameTextKey);
            return nameGo?.GetComponent<Text>();
        }
    }
}