using ET;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [ComponentOf(typeof(UI))]
    public class UITipComponent : Entity, IAwake, IDestroy
    {
        public RectTransform RootRect;
        public RectTransform PanelRect;
        public RectTransform ArrowRect;
        public RectTransform BackRect;
        public RectTransform SeparatorRect;
        public Text TitleText;
        public Text DescText;

        public Button BgCloseButton;

        public bool ShowBgClose;

        public ETCancellationToken AutoHideCancel;

        public RectTransform CurrentTarget;
    }
}