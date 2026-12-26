using ET;
using GameLogic;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [ComponentOf(typeof(UI))]
    public class UISkillComponent: Entity, IAwake, IDestroy
    {
        public Image m_imgSkillEquip1;
        public Button m_btnEquip1;
        public Button m_btnNoEquip1;
        public Image m_imgSkillEquip2;
        public Button m_btnEquip2;
        public Button m_btnNoEquip2;
        public Image m_imgSkillEquip3;
        public Button m_btnEquip3;
        public Button m_btnNoEquip3;
        public Text m_textShengYu;
        public Button m_btnClose;
        public Text m_textSkillCount;

        /// <summary>UISkill 内挂点，对应预制体 Panel/SkillWindow/SkillRoot。</summary>
        public Transform SkillRootAnchor;

        public GameObject SkillPanelInstance;

        public ReferenceCollector SkillPanelCollector;

        /// <summary>当前已加载的技能面板对应的 UnitConfig Id（如 1001）。</summary>
        public int SkillPanelUnitConfigId;

        /// <summary>技能加点 RPC 进行中，用于防连点。</summary>
        public bool SkillAddRequestInFlight;

        /// <summary>右侧装配：点「装备」后等待左侧技能 Icon 点击，槽位下标(0起)；-1 表示未等待。</summary>
        public int PendingEquipSlotIndex = -1;

        /// <summary>技能装配 RPC 进行中，用于防连点。</summary>
        public bool SkillEquipRequestInFlight;
    }
    
}