namespace ET
{
    public static class DayNightConstantHelper
    {
        /// <summary>未配表时光照过渡毫秒回退（2 秒）。</summary>
        public const int DefaultLightingTransitionMs = 2000;

        /// <summary>平行光切换过渡秒数（ConstantConfig.IntValue 毫秒 / 1000）。</summary>
        public static float GetLightingTransitionSeconds()
        {
            int ms = GetLightingTransitionMilliseconds();
            return ms / 1000f;
        }

        public static int GetLightingTransitionMilliseconds()
        {
            ConstantConfigCategory category = ConstantConfigCategory.Instance;
            if (category == null || !category.Contain(ConstantConfigKeys.DefaultTransitionSecondsConfigId))
            {
                return DefaultLightingTransitionMs;
            }

            int value = category.Get(ConstantConfigKeys.DefaultTransitionSecondsConfigId).IntValue;
            return value > 0 ? value : DefaultLightingTransitionMs;
        }
    }
}