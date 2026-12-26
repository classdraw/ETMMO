using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [FriendOfAttribute(typeof(ET.Client.UISkillComponent))]
    public static class SkillRootPanelBindHelper
    {
        private static string GetAddButtonChildName(int skillConfigId)
        {
            return $"m_btnSkill{skillConfigId}Add";
        }

        public static void HandlePhase(SkillRootPanelContext ctx)
        {
            switch (ctx.Phase)
            {
                case SkillRootPanelPhase.Init:
                    BindSkillAddButtons(ctx);
                    RefreshAddButtonStates(ctx);
                    break;
                case SkillRootPanelPhase.Refresh:
                    RefreshAddButtonStates(ctx);
                    break;
                case SkillRootPanelPhase.Destroy:
                    UnbindSkillAddButtons(ctx);
                    break;
            }
        }

        private static void ForEachAddButton(SkillRootPanelContext ctx, System.Action<Button, int> action)
        {
            if (ctx.SkillRoot == null || action == null)
            {
                return;
            }

            ReferenceCollector panelCollector = ctx.SkillRoot.GetComponent<ReferenceCollector>();
            if (panelCollector == null)
            {
                return;
            }

            List<SkillConfig> unitSkills = UISkillPanelHelper.GetSkillConfigsByUnitId(ctx.UnitConfigId);
            foreach (SkillConfig skillConfig in unitSkills)
            {
                GameObject slotRoot = panelCollector.Get<GameObject>(skillConfig.Id.ToString());
                if (slotRoot == null)
                {
                    continue;
                }

                Transform addNode = slotRoot.transform.Find(GetAddButtonChildName(skillConfig.Id));
                if (addNode == null)
                {
                    continue;
                }

                Button button = addNode.GetComponent<Button>();
                if (button == null)
                {
                    continue;
                }

                action(button, skillConfig.Id);
            }
        }

        private static void BindSkillAddButtons(SkillRootPanelContext ctx)
        {
            UISkillComponent owner = ctx.Owner;
            Scene scene = ctx.Scene;
            ForEachAddButton(ctx, (button, skillConfigId) =>
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => { OnSkillAddClicked(scene, owner, skillConfigId).Coroutine(); });
            });
        }

        private static void RefreshAddButtonStates(SkillRootPanelContext ctx)
        {
            Unit unit = ctx.Unit;
            bool hasSkillPoint = false;
            if (unit != null && !unit.IsDisposed)
            {
                NumericComponent numeric = unit.GetComponent<NumericComponent>();
                hasSkillPoint = numeric != null && numeric.GetAsInt(NumericType.RemainingSkillPoints) > 0;
            }

            bool blockClicks = ctx.Owner != null && ctx.Owner.SkillAddRequestInFlight;

            ForEachAddButton(ctx, (button, skillConfigId) =>
            {
                GameObject addGo = button.gameObject;
                if (blockClicks)
                {
                    button.interactable = false;
                    return;
                }

                if (!hasSkillPoint)
                {
                    addGo.SetActive(false);
                    return;
                }

                if (!SkillConfigCategory.Instance.Contain(skillConfigId))
                {
                    addGo.SetActive(false);
                    return;
                }

                SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
                if (skillConfig.BornSkill)
                {
                    addGo.SetActive(false);
                    return;
                }

                int maxLevel = skillConfig.MaxLevel > 0 ? skillConfig.MaxLevel : 1;
                int currentLevel = UISkillPanelHelper.GetUnitSkillLevel(unit, skillConfigId);
                bool canAdd = currentLevel < maxLevel;
                addGo.SetActive(canAdd);
                if (canAdd)
                {
                    button.interactable = true;
                }
            });
        }

        private static void UnbindSkillAddButtons(SkillRootPanelContext ctx)
        {
            ForEachAddButton(ctx, (button, _) => { button.onClick.RemoveAllListeners(); });
        }

        private static async ETTask OnSkillAddClicked(Scene scene, UISkillComponent owner, int skillConfigId)
        {
            if (owner != null && owner.SkillAddRequestInFlight)
            {
                return;
            }

            await UISkillPanelActionHelper.TryAddSkillLevelAsync(scene, owner, skillConfigId);
        }
    }
}