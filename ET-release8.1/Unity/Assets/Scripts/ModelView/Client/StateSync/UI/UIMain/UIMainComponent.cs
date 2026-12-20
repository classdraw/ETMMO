using ET;
using UnityEngine;
using UnityEngine.UI;
using XEngine.UI;

namespace ET.Client
{
    [ComponentOf(typeof(UI))]
    public class UIMainComponent: Entity, IAwake, IUpdate, IDestroy
    {
	    public Text m_textTime;
	    public Image m_imgDayNightIcon;
	    public Image m_imgHead;
	    /// <summary>已显示在 <see cref="m_imgDayNightIcon"/> 上的时段，避免重复加载。</summary>
	    public int LastDayNightIconValue;
	    /// <summary>已显示在 <see cref="m_imgHead"/> 上的职业，避免重复加载。</summary>
	    public int LastHeadJobType;
	    public Slider m_sliderHeadHP;
	    public Slider m_sliderHeadMP;
	    public Text m_textPlayerName;
	    public Text m_textLevelText;
	    public GameObject m_goTargetFrame;
	    public Slider m_sliderSelfTargetHP;
	    public Slider m_sliderOtherTargetHP;
	    public Text m_textTargetName;
	    public Slider m_sliderExp;
	    public Slider m_sliderHP;
	    public Slider m_sliderMP;
	    public Button m_btnBag;
	    public Button m_btnEquipment;
	    public Button m_btnSkill;
        
        
        public JoystickCtrl m_joystick;
        public long LastJoystickMoveTime;
        public bool HasJoystickMoveDirection;
        public bool HasLastJoystickSendTarget;
        public Vector2 LastJoystickValue;
        public Vector3 JoystickMoveDirection;
        public Vector3 LastJoystickSendTarget;
    }
}