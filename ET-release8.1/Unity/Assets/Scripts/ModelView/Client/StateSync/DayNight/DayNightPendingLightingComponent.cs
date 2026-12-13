namespace ET.Client
{
    /// <summary>平行光未就绪时暂存目标颜色与强度（CurrentScene）。</summary>
    [ComponentOf(typeof(Scene))]
    public class DayNightPendingLightingComponent : Entity, IAwake
    {
        public bool HasPending;
        public float ToR;
        public float ToG;
        public float ToB;
        public float ToIntensity;
    }
}