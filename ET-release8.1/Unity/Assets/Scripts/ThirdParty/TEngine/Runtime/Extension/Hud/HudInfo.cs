using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using XEngine.Utilities;
namespace XEngine.Hud
{


    public class HudInfo : MonoBehaviour
    {
        /// <summary>头顶 HUD（含血条）相对挂载点的世界高度偏移，与 HudBoardSetting.m_fTitleOffsetY 叠加。</summary>
        public float TitleWorldOffsetY { get; set; } = 1.5f;

        private int m_iTitleUUID = 0;

        private GameObject m_kTarget;

        public void Init(GameObject target)
        {
            m_kTarget = target;
            TryRegisterTitle();
        }

        public void Release() {
            TryUnRegisterTitle();
        }

        public void DisplayPlayer(string sname, Enum_HudBloodType bloodType = Enum_HudBloodType.Blood_Green) {
            TryRegisterTitle();
            HudTitleInfo titleInfo = HudTitleRender.GetInstance().GetTitle(m_iTitleUUID);
            titleInfo.Clear();

            titleInfo.SetOffsetY(this.TitleWorldOffsetY);
            titleInfo.ShowTitle();

            titleInfo.BeginTitle();
            titleInfo.PushBlood(bloodType, 1f);
            titleInfo.EndTitle();
            
            titleInfo.BeginTitle();
            titleInfo.PushIcon(Enum_HudTitleType.HeadIcon, 0);
            titleInfo.EndTitle();

            titleInfo.BeginTitle();
            titleInfo.PushTitle(sname, Enum_HudTitleType.PlayerTitle, 0);
            titleInfo.EndTitle();
            

        }
        public void DisplayMonster(string sname, Enum_HudBloodType bloodType = Enum_HudBloodType.Blood_Red)
        {
            TryRegisterTitle();
            HudTitleInfo titleInfo = HudTitleRender.GetInstance().GetTitle(m_iTitleUUID);
            titleInfo.Clear();

            titleInfo.SetOffsetY(this.TitleWorldOffsetY);
            titleInfo.ShowTitle();

            titleInfo.BeginTitle();
            titleInfo.PushBlood(bloodType, 1f);
            titleInfo.EndTitle();

            titleInfo.BeginTitle();
            titleInfo.PushTitle(sname, Enum_HudTitleType.PlayerTitle, 0);
            titleInfo.EndTitle();
        }

        public void RefreshHpLv(float lv) {
            TryRegisterTitle();
            HudTitleInfo titleInfo = HudTitleRender.GetInstance().GetTitle(m_iTitleUUID);
            if (titleInfo!=null) {
                titleInfo.SetBloodPos(lv);
            }
        }
        void LateUpdate()
        {
            if (m_kTarget!=null) { 
                this.transform.position=m_kTarget.transform.position;
            }
        }


        private void TryRegisterTitle()
        {
            if (m_iTitleUUID == 0)
            {
                m_iTitleUUID = HudTitleRender.GetInstance().RegisterTitle(transform, 0f, false);
            }
        }
        private void TryUnRegisterTitle()
        {
            if (m_iTitleUUID == 0)
            {
                return;
            }

            var titleUuid = m_iTitleUUID;
            m_iTitleUUID = 0;
            if (Singleton<HudTitleRender>.HasInstance())
            {
                HudTitleRender.GetInstance().ReleaseTitle(titleUuid);
            }
        }

        private void OnDestroy()
        {
            Release();
        }
    }

}
