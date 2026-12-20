using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [EntitySystemOf(typeof(UITipComponent))]
    [FriendOf(typeof(UITipComponent))]
    public static partial class UITipComponentSystem
    {
        private const long AutoHideDelayMs = 5000;
        private const string BgClosePath = "m_imgBgClose";
        private const string PanelPath = "m_rectPanel";
        private const string ArrowPath = "m_goArrow";
        private const string BackPath = "TooltipBack";
        private const string SeparatorPath = "TitleSeparator";
        private const string TitlePath = "m_textTitle";
        private const string DescPath = "m_textDesc";

        [EntitySystem]
        private static void Awake(this UITipComponent self)
        {
            GameObject root = self.GetParent<UI>().GameObject;
            self.RootRect = root.transform as RectTransform;

            Transform panel = root.transform.Find(PanelPath);
            if (panel == null)
            {
                Log.Error("[UITip] 未找到 m_rectPanel");
                return;
            }

            self.PanelRect = panel as RectTransform;
            self.ArrowRect = panel.Find(ArrowPath) as RectTransform;
            self.BackRect = panel.Find(BackPath) as RectTransform;
            self.SeparatorRect = panel.Find(SeparatorPath) as RectTransform;
            self.TitleText = panel.Find(TitlePath)?.GetComponent<Text>();
            self.DescText = panel.Find(DescPath)?.GetComponent<Text>();

            Transform bgClose = root.transform.Find(BgClosePath);
            if (bgClose != null)
            {
                Button closeButton = bgClose.GetComponent<Button>();
                if (closeButton == null)
                {
                    closeButton = bgClose.gameObject.AddComponent<Button>();
                    closeButton.transition = Selectable.Transition.None;
                }

                self.BgCloseButton = closeButton;
                closeButton.onClick.AddListener(() => { self.OnBgClose(); });
            }

            self.SetTipVisible(false);
        }

        [EntitySystem]
        private static void Destroy(this UITipComponent self)
        {
            if (self.BgCloseButton != null)
            {
                self.BgCloseButton.onClick.RemoveAllListeners();
            }

            self.CancelAutoHide();
            self.CurrentTarget = null;
        }

        private static void OnBgClose(this UITipComponent self)
        {
            self.Hide();
        }

        private static void SetTipVisible(this UITipComponent self, bool visible)
        {
            if (!visible)
            {
                if (self.BgCloseButton != null)
                {
                    self.BgCloseButton.gameObject.SetActive(false);
                }

                if (self.PanelRect != null)
                {
                    self.PanelRect.gameObject.SetActive(false);
                }

                return;
            }

            if (self.PanelRect != null)
            {
                self.PanelRect.gameObject.SetActive(true);
            }

            if (self.BgCloseButton != null)
            {
                self.BgCloseButton.gameObject.SetActive(self.ShowBgClose);
            }
        }

        public static void Show(this UITipComponent self, RectTransform target, string title, string desc, bool showBgClose)
        {
            if (self == null || self.IsDisposed || self.PanelRect == null || target == null)
            {
                return;
            }

            self.CurrentTarget = target;
            self.ShowBgClose = showBgClose;
            if (self.TitleText != null)
            {
                self.TitleText.text = title ?? string.Empty;
            }

            if (self.DescText != null)
            {
                self.DescText.text = string.IsNullOrEmpty(desc) ? string.Empty : desc;
            }

            self.SetTipVisible(true);
            self.CancelAutoHide();
            if (!showBgClose)
            {
                self.StartAutoHideAsync().Coroutine();
            }

            UITipLayoutHelper.Apply(
                self.RootRect,
                self.PanelRect,
                self.ArrowRect,
                self.BackRect,
                self.SeparatorRect,
                self.TitleText,
                self.DescText,
                target);
        }

        public static void Hide(this UITipComponent self)
        {
            if (self == null || self.IsDisposed || self.PanelRect == null)
            {
                return;
            }

            self.CancelAutoHide();
            self.CurrentTarget = null;
            self.SetTipVisible(false);
        }

        private static void CancelAutoHide(this UITipComponent self)
        {
            if (self.AutoHideCancel != null && !self.AutoHideCancel.IsDispose())
            {
                self.AutoHideCancel.Cancel();
            }

            self.AutoHideCancel = null;
        }

        private static async ETTask StartAutoHideAsync(this UITipComponent self)
        {
            TimerComponent timer = self.Root().GetComponent<TimerComponent>();
            if (timer == null)
            {
                return;
            }

            ETCancellationToken cancelToken = new ETCancellationToken();
            self.AutoHideCancel = cancelToken;
            await timer.WaitAsync(AutoHideDelayMs, cancelToken);
            if (self == null || self.IsDisposed || cancelToken.IsDispose())
            {
                return;
            }

            self.Hide();
        }
    }
}