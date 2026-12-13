namespace ET.Client
{
    [EntitySystemOf(typeof(DayNightSceneLightingStateComponent))]
    [FriendOf(typeof(DayNightSceneLightingStateComponent))]
    [FriendOf(typeof(DayNightClockComponent))]
    [FriendOf(typeof(DayNightPendingLightingComponent))]
    public static partial class DayNightSceneLightingStateComponentSystem
    {
        [EntitySystem]
        private static void Awake(this DayNightSceneLightingStateComponent self)
        {
            self.HasApplied = false;
            self.LightingDirty = true;
            self.AppliedInstanceVersion = 0;
        }

        [EntitySystem]
        private static void Update(this DayNightSceneLightingStateComponent self)
        {
            Scene scene = self.Scene();
            if (scene == null || scene.IsDisposed)
            {
                return;
            }

            self.ApplyInstanceVersionDirtyRule();
            DayNightSceneLightingHelper.TryRefreshIfDirty(scene);
        }

        /// <summary>static Instance 重新赋值会使 <see cref="SceneDirectionalLight.InstanceVersion"/> 变化，一律视为脏数据。</summary>
        public static void ApplyInstanceVersionDirtyRule(this DayNightSceneLightingStateComponent self)
        {
            if (self.AppliedInstanceVersion == SceneDirectionalLight.InstanceVersion)
            {
                return;
            }

            self.LightingDirty = true;
            self.HasApplied = false;
        }

        public static void MarkLightingDirty(this DayNightSceneLightingStateComponent self)
        {
            self.LightingDirty = true;
            self.HasApplied = false;
            self.AppliedInstanceVersion = 0;
        }

        public static bool NeedsResync(this DayNightSceneLightingStateComponent self)
        {
            if (self.LightingDirty)
            {
                return true;
            }

            if (!self.HasApplied)
            {
                return true;
            }

            return self.AppliedInstanceVersion != SceneDirectionalLight.InstanceVersion;
        }
    }
}