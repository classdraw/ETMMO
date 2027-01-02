using ET;
using GameLogic;
using UnityEngine;
using UnityEngine.UI;
using XEngine.UI;

namespace ET.Client
{
    [ComponentOf(typeof(UI))]
    public class UISkillOperationComponent: Entity, IAwake, IDestroy
    {
        public Image m_imgIcon1;
        public RadialFilledImage m_imgskillMask1;
        public JoystickCtrl m_joystick1;
        public Image m_imgIcon2;
        public RadialFilledImage m_imgskillMask2;
        public JoystickCtrl m_joystick2;
        public Image m_imgIcon3;
        public RadialFilledImage m_imgskillMask3;
        public JoystickCtrl m_joystick3;
        public Image m_imgIcon4;
        public RadialFilledImage m_imgskillMask4;
        public JoystickCtrl m_joystick4;

        /// <summary>当前独占触控的技能槽 0~3，-1 表示无。</summary>
        public int m_activeSkillSlot = -1;

        public CanvasGroup[] m_skillSlotGroups;

        /// <summary>战斗栏 UI 0~3 与装配槽 0~3 对应（0 普攻）。0 表示该 UI 槽无技能。</summary>
        public readonly int[] SlotSkillConfigIds = new int[4];

        public ETCancellationToken CooldownMaskTickCancel;
    }
}