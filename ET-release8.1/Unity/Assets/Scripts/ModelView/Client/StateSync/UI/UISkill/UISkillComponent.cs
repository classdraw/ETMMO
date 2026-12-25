using ET;
using GameLogic;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [ComponentOf(typeof(UI))]
    public class UISkillComponent: Entity, IAwake, IDestroy
    {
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
    }
    
}