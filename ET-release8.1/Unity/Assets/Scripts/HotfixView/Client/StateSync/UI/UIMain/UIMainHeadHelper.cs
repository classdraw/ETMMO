using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 主界面头像：按 Job 加载 <c>Head_Single/Avatar_{Job}_Male</c> 单图（不分性别，固定男性）。
    /// </summary>
    [FriendOfAttribute(typeof(ET.Client.UIMainComponent))]
    [FriendOfAttribute(typeof(ET.Client.ResourcesLoaderComponent))]
    internal static class UIMainHeadHelper
    {
        public const string SpriteFolder = "Assets/Bundles/Texture/Head_Single";

        public static string GetSpriteLocation(FrameRoleJobType jobType) =>
            $"{SpriteFolder}/Avatar_{jobType}_Male.png";

        public static void TryRefreshFromMyUnit(UIMainComponent self)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            Scene currentScene = self.Root().CurrentScene();
            if (currentScene == null)
            {
                return;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(currentScene);
            if (myUnit == null || myUnit.IsDisposed)
            {
                return;
            }

            RefreshFromUnitAsync(self, myUnit).Coroutine();
        }

        public static async ETTask RefreshFromUnitAsync(UIMainComponent self, Unit unit)
        {
            if (self == null || self.IsDisposed || self.m_imgHead == null || unit == null || unit.IsDisposed)
            {
                return;
            }

            if (!TryResolveJobType(unit, out FrameRoleJobType jobType) || jobType == FrameRoleJobType.None)
            {
                return;
            }

            if (self.LastHeadJobType == (int)jobType && self.m_imgHead.sprite != null)
            {
                return;
            }

            ResourcesLoaderComponent loader = self.Root().GetComponent<ResourcesLoaderComponent>();
            if (loader == null)
            {
                Log.Warning("[UIMainHead] 头像刷新失败：ResourcesLoaderComponent 为空");
                return;
            }

            string location = ResolveLocation(loader, jobType);
            if (string.IsNullOrEmpty(location))
            {
                Log.Warning($"[UIMainHead] 头像不在包内 job={jobType}");
                return;
            }

            Sprite sprite = await loader.LoadAssetAsync<Sprite>(location);
            if (self.IsDisposed || self.m_imgHead == null)
            {
                return;
            }

            if (sprite == null)
            {
                Log.Warning($"[UIMainHead] 头像加载失败 location={location}");
                return;
            }

            self.m_imgHead.sprite = sprite;
            self.m_imgHead.enabled = true;
            self.LastHeadJobType = (int)jobType;
            await ETTask.CompletedTask;
        }

        private static bool TryResolveJobType(Unit unit, out FrameRoleJobType jobType)
        {
            jobType = FrameRoleJobType.None;
            if (unit == null || unit.IsDisposed)
            {
                return false;
            }

            if (RoleCreateProfileHelper.TryParseProfileString(unit.BaseExternalDisplay, out ExternalDisplayAppearance profile)
                && profile.Job > 0
                && JobConfigHelper.TryGetJobType(profile.Job, out jobType))
            {
                return true;
            }

            return JobConfigHelper.TryGetJobTypeByUnitConfigId(unit.ConfigId, out jobType);
        }

        private static string ResolveLocation(ResourcesLoaderComponent loader, FrameRoleJobType jobType)
        {
            string path = GetSpriteLocation(jobType);
            string fileName = $"Avatar_{jobType}_Male";
            if (loader?.package == null)
            {
                return path;
            }

            if (loader.package.CheckLocationValid(path))
            {
                return path;
            }

            if (loader.package.CheckLocationValid(fileName))
            {
                return fileName;
            }

            if (loader.package.CheckLocationValid($"{fileName}.png"))
            {
                return $"{fileName}.png";
            }

            return null;
        }
    }
}
