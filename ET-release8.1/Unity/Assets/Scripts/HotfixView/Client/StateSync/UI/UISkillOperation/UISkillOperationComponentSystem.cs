using ET;
using GameLogic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XEngine.UI;

namespace ET.Client
{
    [EntitySystemOf(typeof(UISkillOperationComponent))]
    [FriendOf(typeof(UISkillOperationComponent))]
    public static partial class UISkillOperationComponentSystem
    {
        private const int SkillSlotCount = 4;

        [EntitySystem]
        private static void Awake(this UISkillOperationComponent self)
        {
            UIBindComponent m_bindComponent = self.GetParent<UI>().GameObject.GetComponent<UIBindComponent>();
            self.m_imgIcon1 = m_bindComponent.GetComponent<Image>(0);
            self.m_imgskillMask1 = m_bindComponent.GetComponent<RadialFilledImage>(1);
            self.m_joystick1 = m_bindComponent.GetComponent<JoystickCtrl>(2);
            self.m_imgIcon2 = m_bindComponent.GetComponent<Image>(3);
            self.m_imgskillMask2 = m_bindComponent.GetComponent<RadialFilledImage>(4);
            self.m_joystick2 = m_bindComponent.GetComponent<JoystickCtrl>(5);
            self.m_imgIcon3 = m_bindComponent.GetComponent<Image>(6);
            self.m_imgskillMask3 = m_bindComponent.GetComponent<RadialFilledImage>(7);
            self.m_joystick3 = m_bindComponent.GetComponent<JoystickCtrl>(8);
            self.m_imgIcon4 = m_bindComponent.GetComponent<Image>(9);
            self.m_imgskillMask4 = m_bindComponent.GetComponent<RadialFilledImage>(10);
            self.m_joystick4 = m_bindComponent.GetComponent<JoystickCtrl>(11);

            self.m_activeSkillSlot = -1;
            self.SetupSkillSlotTouchLock();

            self.RegisterSkillJoystick(self.m_joystick1, 0);
            self.RegisterSkillJoystick(self.m_joystick2, 1);
            self.RegisterSkillJoystick(self.m_joystick3, 2);
            self.RegisterSkillJoystick(self.m_joystick4, 3);

            UISkillOperationSlotHelper.RefreshAllSlotsAsync(self).Coroutine();
        }

        [EntitySystem]
        private static void Destroy(this UISkillOperationComponent self)
        {
            UISkillOperationCooldownHelper.StopMaskTick(self);
            SkillJoystickIndicatorHelper.Cancel(self.Root().CurrentScene());
            self.UnregisterSkillJoystick(self.m_joystick1);
            self.UnregisterSkillJoystick(self.m_joystick2);
            self.UnregisterSkillJoystick(self.m_joystick3);
            self.UnregisterSkillJoystick(self.m_joystick4);
            self.m_activeSkillSlot = -1;
            self.RefreshSkillSlotTouchLock();
        }

        private static void SetupSkillSlotTouchLock(this UISkillOperationComponent self)
        {
            JoystickCtrl[] joysticks =
            {
                self.m_joystick1, self.m_joystick2, self.m_joystick3, self.m_joystick4,
            };
            self.m_skillSlotGroups = new CanvasGroup[SkillSlotCount];
            for (int i = 0; i < SkillSlotCount; i++)
            {
                JoystickCtrl joystick = joysticks[i];
                if (joystick == null)
                {
                    continue;
                }

                Transform slotRoot = joystick.transform.parent;
                if (slotRoot == null)
                {
                    continue;
                }

                CanvasGroup group = slotRoot.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    group = slotRoot.gameObject.AddComponent<CanvasGroup>();
                }

                group.interactable = true;
                group.blocksRaycasts = true;
                self.m_skillSlotGroups[i] = group;
            }

            self.RefreshSkillSlotTouchLock();
        }

        private static void RefreshSkillSlotTouchLock(this UISkillOperationComponent self)
        {
            if (self.m_skillSlotGroups == null)
            {
                return;
            }

            for (int i = 0; i < self.m_skillSlotGroups.Length; i++)
            {
                CanvasGroup group = self.m_skillSlotGroups[i];
                if (group == null)
                {
                    continue;
                }

                if (group.alpha <= 0.01f)
                {
                    continue;
                }

                bool allow = self.m_activeSkillSlot < 0 || self.m_activeSkillSlot == i;
                group.interactable = allow;
                group.blocksRaycasts = allow;
            }
        }

        private static bool TryBeginSkillSlotTouch(this UISkillOperationComponent self, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SkillSlotCount)
            {
                return false;
            }

            if (self.SlotSkillConfigIds[slotIndex] <= 0)
            {
                return false;
            }

            if (self.m_activeSkillSlot >= 0 && self.m_activeSkillSlot != slotIndex)
            {
                return false;
            }

            if (self.m_activeSkillSlot < 0)
            {
                self.m_activeSkillSlot = slotIndex;
                self.RefreshSkillSlotTouchLock();
            }

            return true;
        }

        private static void EndSkillSlotTouch(this UISkillOperationComponent self, int slotIndex)
        {
            if (self.m_activeSkillSlot != slotIndex)
            {
                return;
            }

            self.m_activeSkillSlot = -1;
            self.RefreshSkillSlotTouchLock();
        }

        private static void RegisterSkillJoystick(this UISkillOperationComponent self, JoystickCtrl joystick, int slotIndex)
        {
            if (joystick == null)
            {
                return;
            }

            joystick.SetPointerDownAction(_ =>
            {
                if (!self.TryBeginSkillSlotTouch(slotIndex))
                {
                    return;
                }

                Scene currentScene = self.Root().CurrentScene();
                int skillConfigId = self.SlotSkillConfigIds[slotIndex];
                if (SkillJoystickIndicatorHelper.IsSupported(currentScene, skillConfigId))
                {
                    SkillJoystickIndicatorHelper.BeginAsync(currentScene, skillConfigId).Coroutine();
                }
            });
            joystick.SetPointerUpAction(_ =>
            {
                if (self.m_activeSkillSlot != slotIndex)
                {
                    return;
                }

                Scene currentScene = self.Root().CurrentScene();
                self.TryRequestCastSkill(slotIndex, currentScene).Coroutine();
                self.EndSkillSlotTouch(slotIndex);
            });
            joystick.SetValueChangeAction(value =>
            {
                if (self.m_activeSkillSlot != slotIndex)
                {
                    return;
                }

                SkillJoystickIndicatorHelper.UpdateJoystick(self.Root().CurrentScene(), value);
            });
        }

        private static void UnregisterSkillJoystick(this UISkillOperationComponent self, JoystickCtrl joystick)
        {
            if (joystick == null)
            {
                return;
            }

            joystick.SetPointerDownAction(null);
            joystick.SetPointerUpAction(null);
            joystick.SetValueChangeAction(null);
        }

        private static async ETTask TryRequestCastSkill(this UISkillOperationComponent self, int slotIndex, Scene currentScene)
        {
            int skillConfigId = self.SlotSkillConfigIds[slotIndex];
            if (skillConfigId <= 0)
            {
                return;
            }

            Scene root = self.Root();
            if (SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
                if (SkillJoystickSelectHelper.TryGetJoystickPositionCircleParam(skillConfig, out _, out _, out _))
                {
                    if (!SkillJoystickIndicatorHelper.EndAndTryGetInputPosition(currentScene, out float3 inputPos))
                    {
                        return;
                    }

                    await BattleHelper.RequestCastSkill(root, skillConfigId, 0, inputPos, true);
                    return;
                }
            }

            long targetId = SkillJoystickIndicatorHelper.EndAndGetTargetId(currentScene);
            if (SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
                if (SkillJoystickSelectHelper.TryGetJoystickFanParam(skillConfig, out _, out _) && targetId == 0)
                {
                    return;
                }
            }

            await BattleHelper.RequestCastSkill(root, skillConfigId, targetId);
        }

    }
}