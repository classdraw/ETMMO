namespace ET
{
    /// <summary>
    /// 客户端：按地图 <see cref="MapConfig.DayNightModel"/> 决定<strong>平行光</strong>是否/如何跟随全服昼夜。
    /// 虚拟 24 小时钟（<see cref="DayNightClockComponent"/> / UI 时间）与模式无关，一律按服务端锚点推进。
    /// </summary>
    public static class DayNightLightingHelper
    {
        /// <summary>与当前服时段一致，直接读 <see cref="DayNightConfig"/>。</summary>
        public const int ModelDirect = 1;

        /// <summary>按 <see cref="MapConfig.DayNightParam"/> 重映射光照来源时段。</summary>
        public const int ModelRemap = 2;

        /// <summary>忽略服务端时段同步，客户端平行光保持当前不变。</summary>
        public const int ModelFreeze = 3;

        /// <summary>是否根据昼夜同步更新场景平行光（模式 3 为否）。</summary>
        public static bool ShouldApplySceneLighting(MapConfig mapConfig)
        {
            return mapConfig == null || mapConfig.DayNightModel != ModelFreeze;
        }

        /// <summary>
        /// 解析服务端当前时段，得到应使用的光照配表 DayNightValue。
        /// </summary>
        public static int ResolveLightingDayNightValue(int serverDayNightValue, MapConfig mapConfig)
        {
            if (serverDayNightValue <= (int)DayNightPhase.None)
            {
                return serverDayNightValue;
            }

            if (mapConfig == null || mapConfig.DayNightModel <= 0 || mapConfig.DayNightModel == ModelDirect)
            {
                return serverDayNightValue;
            }

            if (mapConfig.DayNightModel == ModelRemap)
            {
                return ResolveRemapModel(serverDayNightValue, mapConfig.DayNightParam);
            }

            Log.Warning($"[DayNight] 未支持的 DayNightModel={mapConfig.DayNightModel}，回退为模式1 mapId={mapConfig.Id}");
            return serverDayNightValue;
        }

        /// <summary>
        /// 格式：<c>1,2,3;2|4,5,6;5</c> — 左侧逗号分隔的时段用右侧单一来源的光照。
        /// </summary>
        private static int ResolveRemapModel(int serverDayNightValue, string param)
        {
            if (string.IsNullOrWhiteSpace(param))
            {
                Log.Warning("[DayNight] DayNightModel=2 但 DayNightParam 为空，回退为服务端时段");
                return serverDayNightValue;
            }

            string[] groups = param.Split('|');
            foreach (string group in groups)
            {
                if (string.IsNullOrWhiteSpace(group))
                {
                    continue;
                }

                string trimmed = group.Trim();
                int semicolon = trimmed.IndexOf(';');
                if (semicolon <= 0 || semicolon >= trimmed.Length - 1)
                {
                    Log.Warning($"[DayNight] DayNightParam 分段无效: {trimmed}");
                    continue;
                }

                string targetsPart = trimmed.Substring(0, semicolon).Trim();
                string sourcePart = trimmed.Substring(semicolon + 1).Trim();
                if (!int.TryParse(sourcePart, out int sourceValue))
                {
                    Log.Warning($"[DayNight] DayNightParam 光源无效: {sourcePart}");
                    continue;
                }

                string[] targetTokens = targetsPart.Split(',');
                foreach (string token in targetTokens)
                {
                    if (!int.TryParse(token.Trim(), out int targetPhase))
                    {
                        continue;
                    }

                    if (targetPhase == serverDayNightValue)
                    {
                        return sourceValue;
                    }
                }
            }

            return serverDayNightValue;
        }
    }
}