using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 技能遥感扇形指示器（仅客户端表现），挂在 <see cref="SceneType.Current"/>。
    /// </summary>
    [ComponentOf(typeof(Scene))]
    public class SkillJoystickIndicatorComponent : Entity, IAwake, IDestroy
    {
        public const byte ModeNone = 0;
        public const byte ModeFan = 1;
        public const byte ModePositionCircle = 2;

        public byte Mode;
        public int ActiveSkillConfigId;
        public int RadiusMm;
        public int AngleDeg;
        public int MarkerDiameterMm;
        public int BgDiameterMm;
        public long SelectedTargetId;
        public float3 SelectedInputPos;
        public bool HasValidInputPos;
        public Vector2 LastJoystickValue;

        public GameObject ConeGo;
        public GameObject BeamGo;
        public GameObject CircleBgGo;
        public GameObject CircleMarkerGo;
        public string ConePoolKey;
        public string BeamPoolKey;
        public string CircleBgPoolKey;
        public string CircleMarkerPoolKey;

        /// <summary>光柱异步加载中，防止每帧重复 GetEffect。</summary>
        public bool BeamLoading;
    }
}