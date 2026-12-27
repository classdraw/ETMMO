using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 技能遥感扇形指示器（仅客户端表现），挂在 <see cref="SceneType.Current"/>。
    /// </summary>
    [ComponentOf(typeof(Scene))]
    public class SkillJoystickIndicatorComponent : Entity, IAwake, IDestroy
    {
        public int ActiveSkillConfigId;
        public int RadiusMm;
        public int AngleDeg;
        public long SelectedTargetId;

        public GameObject ConeGo;
        public GameObject BeamGo;
        public string ConePoolKey;
        public string BeamPoolKey;

        /// <summary>光柱异步加载中，防止每帧重复 GetEffect。</summary>
        public bool BeamLoading;
    }
}