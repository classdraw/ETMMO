using ET;
using GameLogic;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [EntitySystemOf(typeof(UISkillComponent))]
    [FriendOf(typeof(UISkillComponent))]
    public static partial class UISkillComponentSystem
    {
        private const string SkillRootNodePath = "Panel/SkillWindow/SkillRoot";

        [EntitySystem]
        private static void Awake(this UISkillComponent self)
        {
            UIBindComponent m_bindComponent = self.GetParent<UI>().GameObject.GetComponent<UIBindComponent>();
            self.m_textShengYu = m_bindComponent.GetComponent<Text>(0);
            self.m_btnClose = m_bindComponent.GetComponent<Button>(1);
            self.m_btnClose.onClick.AddListener(() => { self.OnClose(); });
            self.m_textSkillCount = m_bindComponent.GetComponent<Text>(2);

            Transform skillRoot = self.GetParent<UI>().GameObject.transform.Find(SkillRootNodePath);
            if (skillRoot == null)
            {
                Log.Error($"[UISkill] 未找到挂点节点: {SkillRootNodePath}");
                return;
            }

            self.SkillRootAnchor = skillRoot;
            self.RefreshRemainingSkillPointsText();
            LoadCharacterSkillPanelAsync(self).Coroutine();
        }

        [EntitySystem]
        private static void Destroy(this UISkillComponent self)
        {
            if (self.m_btnClose != null)
            {
                self.m_btnClose.onClick.RemoveAllListeners();
            }

            self.ClearSkillPanel();
        }

        public static void OnClose(this UISkillComponent self)
        {
            UITipHelper.Hide(self.Scene());
            self.Scene().GetComponent<UIComponent>().Remove(UIType.UISkill);
        }

        private static void ClearSkillPanel(this UISkillComponent self)
        {
            if (self.SkillPanelInstance != null)
            {
                Scene scene = self.Scene();
                Unit myUnit = scene == null ? null : UnitHelper.GetMyUnitFromCurrentScene(scene);
                UISkillPanelHelper.RunSkillRootModules(self.SkillPanelInstance, self.SkillPanelUnitConfigId, myUnit, scene,
                    self, SkillRootPanelPhase.Destroy);
                UnityEngine.Object.Destroy(self.SkillPanelInstance);
                self.SkillPanelInstance = null;
            }

            self.SkillPanelCollector = null;
            self.SkillPanelUnitConfigId = 0;
        }

        private static async ETTask LoadCharacterSkillPanelAsync(this UISkillComponent self)
        {
            if (self == null || self.IsDisposed || self.SkillRootAnchor == null)
            {
                return;
            }

            Scene scene = self.Scene();
            if (!UISkillHelper.TryResolveSkillPanelUnitConfigId(scene, out int unitConfigId))
            {
                Log.Error("[UISkill] 无法解析技能面板 UnitConfigId");
                return;
            }

            if (UISkillPanelHelper.GetSkillConfigsByUnitId(unitConfigId).Count == 0)
            {
                Log.Warning($"[UISkill] UnitId={unitConfigId} 无技能配置，不加载 SkillRoot");
                return;
            }

            string assetPath = UISkillHelper.GetSkillRootAssetPath(unitConfigId);
            ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>()
                ?? scene.Root().GetComponent<ResourcesLoaderComponent>();
            if (loader == null)
            {
                Log.Error("[UISkill] ResourcesLoaderComponent 为空，无法加载技能面板");
                return;
            }

            GameObject prefab = await loader.LoadAssetAsync<GameObject>(assetPath);
            if (self == null || self.IsDisposed)
            {
                return;
            }

            if (prefab == null)
            {
                Log.Warning($"[UISkill] 找不到 SkillRoot 预制体: {assetPath} (UnitId={unitConfigId})");
                return;
            }

            self.ClearSkillPanel();

            GameObject instance = UnityEngine.Object.Instantiate(prefab, self.SkillRootAnchor, false);
            instance.name = $"SkillRoot{unitConfigId}";

            RectTransform rectTransform = instance.transform as RectTransform;
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.localRotation = Quaternion.identity;
                rectTransform.localScale = Vector3.one;
            }

            self.SkillPanelInstance = instance;
            self.SkillPanelUnitConfigId = unitConfigId;
            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (!UISkillPanelHelper.TryInitializeSkillRoot(instance, unitConfigId, myUnit, scene))
            {
                self.ClearSkillPanel();
                return;
            }

            UISkillPanelHelper.RunSkillRootModules(instance, unitConfigId, myUnit, scene, self, SkillRootPanelPhase.Init);
            self.SkillPanelCollector = instance.GetComponent<ReferenceCollector>();
            self.RefreshRemainingSkillPointsText();
            self.RefreshSkillCountText();
        }

        public static void RefreshSkillPanel(this UISkillComponent self)
        {
            if (self?.SkillPanelInstance == null || self.SkillPanelUnitConfigId <= 0)
            {
                return;
            }

            Scene scene = self.Scene();
            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            UISkillPanelHelper.TryInitializeSkillRoot(self.SkillPanelInstance, self.SkillPanelUnitConfigId, myUnit, scene);
            UISkillPanelHelper.RunSkillRootModules(self.SkillPanelInstance, self.SkillPanelUnitConfigId, myUnit, scene, self,
                SkillRootPanelPhase.Refresh);
            self.RefreshRemainingSkillPointsText();
            self.RefreshSkillCountText();
        }

        public static void SetSkillAddRequestInFlight(this UISkillComponent self, bool inFlight)
        {
            if (self == null)
            {
                return;
            }

            self.SkillAddRequestInFlight = inFlight;
            if (self.SkillPanelInstance != null && self.SkillPanelUnitConfigId > 0)
            {
                Scene scene = self.Scene();
                Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
                UISkillPanelHelper.RunSkillRootModules(self.SkillPanelInstance, self.SkillPanelUnitConfigId, myUnit, scene,
                    self, SkillRootPanelPhase.Refresh);
            }
        }

        public static void RefreshRemainingSkillPointsText(this UISkillComponent self)
        {
            if (self?.m_textShengYu == null)
            {
                return;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
            NumericComponent numeric = myUnit?.GetComponent<NumericComponent>();
            int remaining = numeric?.GetAsInt(NumericType.RemainingSkillPoints) ?? 0;
            self.m_textShengYu.text = remaining.ToString();
        }

        private static void RefreshSkillCountText(this UISkillComponent self)
        {
            if (self?.m_textSkillCount == null || self.SkillPanelUnitConfigId <= 0)
            {
                return;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
            if (!UISkillPanelHelper.TryGetSkillPointSummary(self.SkillPanelUnitConfigId, myUnit, out int currentPoints, out int maxPoints))
            {
                self.m_textSkillCount.text = string.Empty;
                return;
            }

            self.m_textSkillCount.text = $"{currentPoints}/{maxPoints}";
        }
    }
}