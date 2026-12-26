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
            self.m_imgSkillEquip1 = m_bindComponent.GetComponent<Image>(0);
            self.m_btnEquip1 = m_bindComponent.GetComponent<Button>(1);
            self.m_btnEquip1.onClick.AddListener(() => { self.OnEquip1(); });
            self.m_btnNoEquip1 = m_bindComponent.GetComponent<Button>(2);
            self.m_btnNoEquip1.onClick.AddListener(() => { self.OnNoEquip1(); });
            self.m_imgSkillEquip2 = m_bindComponent.GetComponent<Image>(3);
            self.m_btnEquip2 = m_bindComponent.GetComponent<Button>(4);
            self.m_btnEquip2.onClick.AddListener(() => { self.OnEquip2(); });
            self.m_btnNoEquip2 = m_bindComponent.GetComponent<Button>(5);
            self.m_btnNoEquip2.onClick.AddListener(() => { self.OnNoEquip2(); });
            self.m_imgSkillEquip3 = m_bindComponent.GetComponent<Image>(6);
            self.m_btnEquip3 = m_bindComponent.GetComponent<Button>(7);
            self.m_btnEquip3.onClick.AddListener(() => { self.OnEquip3(); });
            self.m_btnNoEquip3 = m_bindComponent.GetComponent<Button>(8);
            self.m_btnNoEquip3.onClick.AddListener(() => { self.OnNoEquip3(); });
            self.m_textShengYu = m_bindComponent.GetComponent<Text>(9);
            self.m_btnClose = m_bindComponent.GetComponent<Button>(10);
            self.m_btnClose.onClick.AddListener(() => { self.OnClose(); });
            self.m_textSkillCount = m_bindComponent.GetComponent<Text>(11);

            Transform skillRoot = self.GetParent<UI>().GameObject.transform.Find(SkillRootNodePath);
            if (skillRoot == null)
            {
                Log.Error($"[UISkill] 未找到挂点节点: {SkillRootNodePath}");
                return;
            }

            self.SkillRootAnchor = skillRoot;
            self.PendingEquipSlotIndex = -1;
            self.RefreshRemainingSkillPointsText();
            self.RefreshSkillEquipSlots();
            LoadCharacterSkillPanelAsync(self).Coroutine();
        }

        [EntitySystem]
        private static void Destroy(this UISkillComponent self)
        {
            if (self.m_btnClose != null)
            {
                self.m_btnClose.onClick.RemoveAllListeners();
            }

            self.RemoveEquipButtonListeners();
            self.PendingEquipSlotIndex = -1;
            self.ClearSkillPanel();
        }

        private static void RemoveEquipButtonListeners(this UISkillComponent self)
        {
            self.m_btnEquip1?.onClick.RemoveAllListeners();
            self.m_btnNoEquip1?.onClick.RemoveAllListeners();
            self.m_btnEquip2?.onClick.RemoveAllListeners();
            self.m_btnNoEquip2?.onClick.RemoveAllListeners();
            self.m_btnEquip3?.onClick.RemoveAllListeners();
            self.m_btnNoEquip3?.onClick.RemoveAllListeners();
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
            self.RefreshSkillEquipSlots();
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
            self.RefreshSkillEquipSlots();
        }

        public static void RefreshSkillEquipSlots(this UISkillComponent self)
        {
            UISkillEquipSlotHelper.RefreshAllSlots(self);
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
        
        public static void OnEquip1(this UISkillComponent self)
        {
            self.BeginEquipSlot(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(0));
        }

        public static void OnNoEquip1(this UISkillComponent self)
        {
            self.TryUnequipSlotAsync(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(0)).Coroutine();
        }

        public static void OnEquip2(this UISkillComponent self)
        {
            self.BeginEquipSlot(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(1));
        }

        public static void OnNoEquip2(this UISkillComponent self)
        {
            self.TryUnequipSlotAsync(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(1)).Coroutine();
        }

        public static void OnEquip3(this UISkillComponent self)
        {
            self.BeginEquipSlot(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(2));
        }

        public static void OnNoEquip3(this UISkillComponent self)
        {
            self.TryUnequipSlotAsync(SkillEquipDefine.SkillSettingPanelIndexToEquipSlot(2)).Coroutine();
        }

        private static void BeginEquipSlot(this UISkillComponent self, int slotIndex)
        {
            if (self == null || !SkillEquipDefine.IsManualEquipSlot(slotIndex))
            {
                return;
            }

            if (self.SkillEquipRequestInFlight)
            {
                return;
            }

            self.PendingEquipSlotIndex = slotIndex;
            self.RefreshSkillRootForEquipPick();
            Log.Info($"[UISkill] 请在左侧点击要装配到槽位 {slotIndex} 的技能图标");
        }

        public static void RefreshSkillRootForEquipPick(this UISkillComponent self)
        {
            if (self?.SkillPanelInstance == null || self.SkillPanelUnitConfigId <= 0)
            {
                return;
            }

            Scene scene = self.Scene();
            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            UISkillPanelHelper.RunSkillRootModules(self.SkillPanelInstance, self.SkillPanelUnitConfigId, myUnit, scene, self,
                SkillRootPanelPhase.Refresh);
        }

        private static async ETTask TryUnequipSlotAsync(this UISkillComponent self, int slotIndex)
        {
            if (self == null || !SkillEquipDefine.IsManualEquipSlot(slotIndex) || self.SkillEquipRequestInFlight)
            {
                return;
            }

            Unit unit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
            ClientSkillStatusComponent skillStatus = unit?.GetComponent<ClientSkillStatusComponent>();
            if (skillStatus == null || skillStatus.GetEquippedSkill(slotIndex) <= 0)
            {
                return;
            }

            self.SkillEquipRequestInFlight = true;
            try
            {
                Scene root = self.Scene().Root();
                if (!await SkillEquipHelper.SetSkillEquipSlot(root, slotIndex, 0))
                {
                    return;
                }

                if (self.PendingEquipSlotIndex == slotIndex)
                {
                    self.PendingEquipSlotIndex = -1;
                }

                self.RefreshSkillEquipSlots();
            }
            finally
            {
                self.SkillEquipRequestInFlight = false;
            }
        }
    }
}