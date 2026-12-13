namespace ET.Client
{
    [EntitySystemOf(typeof(DayNightPendingLightingComponent))]
    [FriendOf(typeof(DayNightPendingLightingComponent))]
    public static partial class DayNightPendingLightingComponentSystem
    {
        [EntitySystem]
        private static void Awake(this DayNightPendingLightingComponent self)
        {
            self.ClearPending();
        }

        public static void SavePending(this DayNightPendingLightingComponent self, float r, float g, float b, float intensity)
        {
            self.ToR = r;
            self.ToG = g;
            self.ToB = b;
            self.ToIntensity = intensity;
            self.HasPending = true;
        }

        public static void ClearPending(this DayNightPendingLightingComponent self)
        {
            self.HasPending = false;
        }
    }
}