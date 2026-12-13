namespace ET.Client
{
    /// <summary>当前地图是否已至少成功套用过一次昼夜平行光（首刷用瞬时，避免从默认 1 过渡）。</summary>
    [ComponentOf(typeof(Scene))]
    public class DayNightSceneLightingStateComponent : Entity, IAwake, IUpdate
    {
        public bool HasApplied;

        /// <summary>平行光颜色/强度需重新同步到当前活动场景实例。</summary>
        public bool LightingDirty;

        /// <summary>上次成功套光时的 <see cref="SceneDirectionalLight.InstanceVersion"/>；与当前值不等即脏数据。</summary>
        public int AppliedInstanceVersion;
    }
}