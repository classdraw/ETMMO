namespace ET.Client
{
    /// <summary>技能界面开关。仅与 <see cref="UIBagHelper"/> 互斥；装备等其它弹窗不受影响。</summary>
    public static class UISkillHelper
    {
        public const string SkillRootBundleFolder = "Assets/Bundles/UI/UISkill";

        public static void Open(Scene scene)
        {
            OpenAsync(scene).Coroutine();
        }

        private static async ETTask OpenAsync(Scene scene)
        {
            if (scene == null)
            {
                Log.Error("UISkill 打开失败：CurrentScene 为空");
                return;
            }

            UIComponent uiComponent = scene.GetComponent<UIComponent>();
            if (uiComponent?.Get(UIType.UISkill) != null)
            {
                await UIHelper.Remove(scene, UIType.UISkill);
                return;
            }

            if (uiComponent.Get(UIType.UIBag) != null)
            {
                await UIHelper.Remove(scene, UIType.UIBag);
            }

            UI ui = await UIHelper.Create(scene, UIType.UISkill);
            if (ui == null)
            {
                Log.Error("UISkill 创建失败");
                return;
            }

            if (ui.GetComponent<UISkillComponent>() == null)
            {
                Log.Error("[UISkill] 创建 UI 成功但未挂载 UISkillComponent");
            }
        }

        public static string GetSkillRootAssetPath(int unitConfigId)
        {
            return $"{SkillRootBundleFolder}/SkillRoot{unitConfigId}.prefab";
        }

        /// <summary>解析当前角色技能面板使用的 UnitConfig Id（与 SkillRoot1001 等预制体后缀一致）。</summary>
        public static bool TryResolveSkillPanelUnitConfigId(Scene scene, out int unitConfigId)
        {
            unitConfigId = 0;
            if (scene == null)
            {
                return false;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (myUnit != null && !myUnit.IsDisposed && myUnit.ConfigId > 0)
            {
                unitConfigId = myUnit.ConfigId;
                return true;
            }

            if (myUnit != null
                && RoleCreateProfileHelper.TryParseProfileString(myUnit.BaseExternalDisplay, out ExternalDisplayAppearance profile)
                && profile.Job > 0)
            {
                int job = JobConfigHelper.NormalizeJobId(profile.Job);
                if (JobConfigHelper.TryGetUnitConfigId(job, out unitConfigId))
                {
                    return true;
                }
            }

            if (JobConfigHelper.TryGetUnitConfigId(JobConfigHelper.GetDefaultJobId(), out unitConfigId))
            {
                return true;
            }

            unitConfigId = 1001;
            return false;
        }
    }
}