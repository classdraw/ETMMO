using UnityEngine;

namespace ET.Client
{
    [FriendOfAttribute(typeof(ET.Client.UIMainComponent))]
    [FriendOfAttribute(typeof(ET.Client.DayNightClockComponent))]/// <summary>
                                                                 /// 主界面小地图旁昼夜图标：<c>Map_icon_time_{DayNightValue}</c> 与 <see cref="DayNightPhase"/> 1~6 一一对应。
                                                                 /// </summary>
    internal static class UIMainDayNightIconHelper
    {
        public const string SpriteFolder = "Assets/Res/UI/DarkUI_Atlas";

        private static string GetSpriteLocation(int dayNightValue) =>
            $"{SpriteFolder}/Map_icon_time_{dayNightValue}.png";

        public static async ETTask RefreshIconAsync(UIMainComponent self, int dayNightValue)
        {
            if (self == null || self.IsDisposed || self.m_imgDayNightIcon == null)
            {
                return;
            }

            if (dayNightValue <= (int)DayNightPhase.None || dayNightValue > (int)DayNightPhase.BeforeDawn)
            {
                self.m_imgDayNightIcon.enabled = false;
                self.LastDayNightIconValue = 0;
                return;
            }

            if (self.LastDayNightIconValue == dayNightValue && self.m_imgDayNightIcon.sprite != null)
            {
                return;
            }

            ResourcesLoaderComponent loader = self.Root().GetComponent<ResourcesLoaderComponent>();
            if (loader == null)
            {
                Log.Warning("[DayNight] 昼夜图标刷新失败：ResourcesLoaderComponent 为空");
                return;
            }

            string location = GetSpriteLocation(dayNightValue);
            Sprite sprite = await loader.LoadAssetAsync<Sprite>(location);
            if (sprite == null)
            {
                Log.Warning($"[DayNight] 昼夜图标加载失败 location={location}");
                return;
            }

            self.m_imgDayNightIcon.sprite = sprite;
            self.m_imgDayNightIcon.enabled = true;
            self.LastDayNightIconValue = dayNightValue;
        }

        public static void TryRefreshFromSceneClock(UIMainComponent self, Scene currentScene)
        {
            if (self == null || self.IsDisposed || currentScene == null)
            {
                return;
            }

            DayNightClockComponent clock = currentScene.GetComponent<DayNightClockComponent>();
            if (clock == null || clock.DayNightValue <= (int)DayNightPhase.None)
            {
                return;
            }

            RefreshIconAsync(self, clock.DayNightValue).Coroutine();
        }
    }
}