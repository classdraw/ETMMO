using UnityEngine;

namespace ET.Client
{
    public struct SkillRootPanelContext
    {
        public SkillRootPanelPhase Phase;
        public GameObject SkillRoot;
        public int UnitConfigId;
        public Unit Unit;
        public Scene Scene;
        public UISkillComponent Owner;
    }
}