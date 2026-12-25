using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    /// <summary>SkillRoot 角色技能面板：按 SkillConfig.UnitId 与 RC 槽位 SkillConfig.Id 刷新各技能节点。</summary>
    public static class UISkillPanelHelper
    {
        private const string ChildNameText = "NameText";
        private const string ChildProcessText = "ProcessText";
        private const string ChildBack = "Back";

        public static List<SkillConfig> GetSkillConfigsByUnitId(int unitConfigId)
        {
            List<SkillConfig> list = new List<SkillConfig>();
            if (unitConfigId <= 0 || SkillConfigCategory.Instance == null)
            {
                return list;
            }

            foreach (SkillConfig skillConfig in SkillConfigCategory.Instance.GetAll().Values)
            {
                if (skillConfig.UnitId == unitConfigId)
                {
                    list.Add(skillConfig);
                }
            }

            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>传入已实例化的 SkillRoot（如 SkillRoot1001），校验并刷新；失败则 return false。</summary>
        public static bool TryInitializeSkillRoot(GameObject skillRoot, int unitConfigId, Scene scene)
        {
            Unit unit = scene == null ? null : UnitHelper.GetMyUnitFromCurrentScene(scene);
            return TryInitializeSkillRoot(skillRoot, unitConfigId, unit, scene);
        }

        /// <summary>
        /// 校验：SkillConfig 中存在该 UnitId 的技能，且面板 RC 至少有一个对应槽位（key = SkillConfig.Id）。
        /// 各技能节点用 Transform.Find + GetComponent 写入 NameText / ProcessText（不处理 Icon）。
        /// </summary>
        public static bool TryInitializeSkillRoot(GameObject skillRoot, int unitConfigId, Unit unit, Scene scene = null)
        {
            if (skillRoot == null || unitConfigId <= 0)
            {
                return false;
            }

            List<SkillConfig> unitSkills = GetSkillConfigsByUnitId(unitConfigId);
            if (unitSkills.Count == 0)
            {
                Log.Warning($"[UISkill] SkillConfig 中不存在 UnitId={unitConfigId} 的技能，跳过面板初始化");
                return false;
            }

            ReferenceCollector panelCollector = skillRoot.GetComponent<ReferenceCollector>();
            if (panelCollector == null)
            {
                Log.Warning($"[UISkill] {skillRoot.name} 未挂载 ReferenceCollector，跳过面板初始化");
                return false;
            }

            if (!HasAnySkillSlot(panelCollector, unitSkills))
            {
                Log.Warning($"[UISkill] {skillRoot.name} 中未找到 UnitId={unitConfigId} 对应的技能槽位");
                return false;
            }

            foreach (SkillConfig skillConfig in unitSkills)
            {
                GameObject slotRoot = panelCollector.Get<GameObject>(skillConfig.Id.ToString());
                if (slotRoot == null)
                {
                    continue;
                }

                RefreshSkillSlot(slotRoot, unit, skillConfig, scene);
            }

            return true;
        }

        /// <summary>刷新槽位文本/Tip 后，驱动 SkillRoot 模块（Init 或 Refresh）。</summary>
        public static void RunSkillRootModules(GameObject skillRoot, int unitConfigId, Unit unit, Scene scene,
            UISkillComponent owner, SkillRootPanelPhase phase)
        {
            if (skillRoot == null)
            {
                return;
            }

            SkillRootPanelContext ctx = new SkillRootPanelContext
            {
                Phase = phase,
                SkillRoot = skillRoot,
                UnitConfigId = unitConfigId,
                Unit = unit,
                Scene = scene,
                Owner = owner,
            };
            SkillRootPanelDispatcher.Run(ctx);
        }

        /// <summary>统计该职业技能树已投入点数与可投入总点数（各技能当前等级之和 / 各技能 MaxLevel 之和）。</summary>
        public static bool TryGetSkillPointSummary(int unitConfigId, Unit unit, out int currentPoints, out int maxPoints)
        {
            currentPoints = 0;
            maxPoints = 0;

            List<SkillConfig> unitSkills = GetSkillConfigsByUnitId(unitConfigId);
            if (unitSkills.Count == 0)
            {
                return false;
            }

            foreach (SkillConfig skillConfig in unitSkills)
            {
                int maxLevel = skillConfig.MaxLevel > 0 ? skillConfig.MaxLevel : 1;
                maxPoints += maxLevel;
                currentPoints += GetUnitSkillLevel(unit, skillConfig.Id);
            }

            return true;
        }

        private static bool HasAnySkillSlot(ReferenceCollector panelCollector, List<SkillConfig> unitSkills)
        {
            foreach (SkillConfig skillConfig in unitSkills)
            {
                if (panelCollector.Get<GameObject>(skillConfig.Id.ToString()) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RefreshSkillSlot(GameObject skillSlotRoot, Unit unit, SkillConfig skillConfig, Scene scene)
        {
            if (skillSlotRoot == null || skillConfig == null)
            {
                return;
            }

            Transform slotTransform = skillSlotRoot.transform;

            Transform nameNode = slotTransform.Find(ChildNameText);
            if (nameNode != null)
            {
                SetTextOnNode(nameNode, skillConfig.Title ?? string.Empty);
            }

            Transform processNode = slotTransform.Find(ChildProcessText);
            if (processNode != null)
            {
                int maxLevel = skillConfig.MaxLevel > 0 ? skillConfig.MaxLevel : 1;
                int currentLevel = GetUnitSkillLevel(unit, skillConfig.Id);
                SetTextOnNode(processNode, $"{currentLevel}/{maxLevel}");
            }

            if (scene != null)
            {
                BindSkillSlotTipClick(slotTransform, scene, skillConfig);
            }
        }

        private static void BindSkillSlotTipClick(Transform slotTransform, Scene scene, SkillConfig skillConfig)
        {
            Transform backNode = slotTransform.Find(ChildBack);
            if (backNode == null)
            {
                return;
            }

            Button button = backNode.GetComponent<Button>();
            if (button == null)
            {
                button = backNode.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
            }

            button.onClick.RemoveAllListeners();
            RectTransform slotRect = slotTransform as RectTransform;
            int skillConfigId = skillConfig.Id;
            button.onClick.AddListener(() => OnSkillSlotTipClicked(scene, slotRect, skillConfigId));
        }

        private static void OnSkillSlotTipClicked(Scene scene, RectTransform slotRect, int skillConfigId)
        {
            if (scene == null || slotRect == null || skillConfigId <= 0)
            {
                return;
            }

            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            string title = skillConfig.Title ?? string.Empty;
            if (TryGetSkillTipDesc(skillConfig, out string desc))
            {
                UITipHelper.Show(scene, slotRect, title, desc, showBgClose: false);
            }
            else
            {
                UITipHelper.Show(scene, slotRect, title, showBgClose: false);
            }
        }

        private static bool TryGetSkillTipDesc(SkillConfig skillConfig, out string desc)
        {
            desc = skillConfig?.Desc;
            return !string.IsNullOrWhiteSpace(desc);
        }

        public static int GetUnitSkillLevel(Unit unit, int skillConfigId)
        {
            if (unit == null || unit.IsDisposed)
            {
                return 0;
            }

            ClientSkillStatusComponent skillStatus = unit.GetComponent<ClientSkillStatusComponent>();
            return skillStatus?.GetSkillLevel(skillConfigId) ?? 0;
        }

        private static void SetTextOnNode(Transform node, string text)
        {
            Text uiText = node.GetComponent<Text>();
            if (uiText != null)
            {
                uiText.text = text ?? string.Empty;
            }
        }
    }
}