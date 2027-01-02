using GameLogic;
using UnityEngine;
using UnityEngine.UI;
using XEngine.UI;

namespace ET.Client
{
    [FriendOf(typeof(UISkillOperationComponent))]
    [FriendOf(typeof(ClientSkillStatusComponent))]
    public static class UISkillOperationSlotHelper
    {
        private const int UiSlotCount = 4;

        /// <summary>战斗栏 UI 0~3 与装配槽 0~3 一一对应（0 普攻）。</summary>
        public static int ResolveUiSlotSkillConfigId(Unit unit, int uiSlotIndex)
        {
            if (unit == null || unit.IsDisposed || uiSlotIndex < 0 || uiSlotIndex >= UiSlotCount)
            {
                return 0;
            }

            int equipSlotIndex = SkillEquipDefine.BattleBarUiIndexToEquipSlot(uiSlotIndex);
            if (equipSlotIndex < 0)
            {
                return 0;
            }

            ClientSkillStatusComponent skillStatus = unit.GetComponent<ClientSkillStatusComponent>();
            int skillConfigId = skillStatus?.GetEquippedSkill(equipSlotIndex) ?? 0;

            if (equipSlotIndex == SkillEquipDefine.NormalAttackEquipSlotIndex)
            {
                return skillConfigId;
            }

            if (skillConfigId <= 0)
            {
                return 0;
            }

            if (UISkillPanelHelper.GetUnitSkillLevel(unit, skillConfigId) <= 0)
            {
                return 0;
            }

            return skillConfigId;
        }

        public static void GetSlotWidgets(UISkillOperationComponent self, int uiSlotIndex, out Image icon,
            out RadialFilledImage mask, out JoystickCtrl joystick)
        {
            icon = null;
            mask = null;
            joystick = null;
            if (self == null)
            {
                return;
            }

            switch (uiSlotIndex)
            {
                case 0:
                    icon = self.m_imgIcon1;
                    mask = self.m_imgskillMask1;
                    joystick = self.m_joystick1;
                    break;
                case 1:
                    icon = self.m_imgIcon2;
                    mask = self.m_imgskillMask2;
                    joystick = self.m_joystick2;
                    break;
                case 2:
                    icon = self.m_imgIcon3;
                    mask = self.m_imgskillMask3;
                    joystick = self.m_joystick3;
                    break;
                case 3:
                    icon = self.m_imgIcon4;
                    mask = self.m_imgskillMask4;
                    joystick = self.m_joystick4;
                    break;
            }
        }

        public static async ETTask RefreshAllSlotsAsync(UISkillOperationComponent self)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            Scene scene = self.Scene();
            Unit unit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            for (int i = 0; i < UiSlotCount; i++)
            {
                await RefreshSlotAsync(self, unit, i);
            }

            UISkillOperationCooldownHelper.RestartMaskTick(self, unit);
        }

        public static void RefreshCooldownMasks(UISkillOperationComponent self, Unit unit)
        {
            if (self == null || self.IsDisposed || unit == null || unit.IsDisposed)
            {
                return;
            }

            ClientSkillStatusComponent skillStatus = unit.GetComponent<ClientSkillStatusComponent>();
            for (int i = 0; i < UiSlotCount; i++)
            {
                GetSlotWidgets(self, i, out _, out RadialFilledImage mask, out _);
                ApplyCooldownMask(mask, skillStatus, self.SlotSkillConfigIds[i]);
            }
        }

        private static async ETTask RefreshSlotAsync(UISkillOperationComponent self, Unit unit, int uiSlotIndex)
        {
            GetSlotWidgets(self, uiSlotIndex, out Image icon, out RadialFilledImage mask, out JoystickCtrl joystick);
            CanvasGroup group = self.m_skillSlotGroups != null && uiSlotIndex < self.m_skillSlotGroups.Length
                ? self.m_skillSlotGroups[uiSlotIndex]
                : null;

            int previousSkillConfigId = self.SlotSkillConfigIds[uiSlotIndex];
            int skillConfigId = ResolveUiSlotSkillConfigId(unit, uiSlotIndex);
            self.SlotSkillConfigIds[uiSlotIndex] = skillConfigId;

            if (icon != null && previousSkillConfigId != skillConfigId)
            {
                icon.sprite = null;
            }

            bool visible = skillConfigId > 0;
            int equipSlotIndex = SkillEquipDefine.BattleBarUiIndexToEquipSlot(uiSlotIndex);
            if (SkillEquipDefine.IsManualEquipSlot(equipSlotIndex) && skillConfigId <= 0)
            {
                visible = false;
            }

            if (group != null)
            {
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
            }

            if (!visible)
            {
                if (icon != null)
                {
                    icon.gameObject.SetActive(false);
                }

                if (mask != null)
                {
                    mask.fillAmount = 0f;
                    mask.gameObject.SetActive(false);
                }

                return;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            bool useJoystickMode = skillConfig.JoystickType == SkillJoystickTypeDefine.Joystick
                || skillConfig.JoystickType == SkillJoystickTypeDefine.PositionCircle;

            ClientSkillStatusComponent skillStatus = unit.GetComponent<ClientSkillStatusComponent>();
            ApplyCooldownMask(mask, skillStatus, skillConfigId);

            if (joystick != null)
            {
                joystick.DynamicJoystick = useJoystickMode;
                joystick.SetShowBackgroundOnPress(useJoystickMode);
                Image joystickImage = joystick.GetComponent<Image>();
                if (joystickImage != null)
                {
                    joystickImage.raycastTarget = true;
                }
            }

            if (icon != null)
            {
                icon.raycastTarget = false;
                await LoadSkillIconAsync(self, icon, skillConfig.Icon, uiSlotIndex, skillConfigId);
            }
        }

        /// <summary>预制体默认 fillAmount=1；无配表 CD / 无进行中 CD 时须归零，否则会盖住技能图标。</summary>
        private static void ApplyCooldownMask(RadialFilledImage mask, ClientSkillStatusComponent skillStatus,
            int skillConfigId)
        {
            if (mask == null)
            {
                return;
            }

            float fill = 0f;
            if (skillStatus != null
                && skillStatus.TryGetCoolDownMaskFill(skillConfigId, out float maskFill))
            {
                fill = maskFill;
            }

            mask.fillAmount = fill;
            mask.gameObject.SetActive(fill > 0.0001f);
        }

        private static async ETTask LoadSkillIconAsync(UISkillOperationComponent self, Image icon, string iconKey,
            int uiSlotIndex, int skillConfigId)
        {
            if (icon == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(iconKey))
            {
                icon.gameObject.SetActive(false);
                return;
            }

            if (self.TryGetIconSprite(iconKey, out Sprite cached))
            {
                icon.sprite = cached;
                icon.enabled = true;
                icon.gameObject.SetActive(true);
                return;
            }

            IconAtlasComponent atlas = self.GetIconAtlas();
            if (atlas == null)
            {
                return;
            }

            Sprite sprite = await atlas.GetSpriteAsync(iconKey, IconAtlasComponentSystem.CollectSkillConfigIconNames());
            if (self.IsDisposed || icon == null || self.SlotSkillConfigIds[uiSlotIndex] != skillConfigId)
            {
                return;
            }

            if (sprite == null)
            {
                icon.gameObject.SetActive(false);
                return;
            }

            icon.sprite = sprite;
            icon.enabled = true;
            icon.gameObject.SetActive(true);
        }
    }
}