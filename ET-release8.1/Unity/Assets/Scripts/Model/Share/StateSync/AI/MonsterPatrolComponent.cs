using Unity.Mathematics;

namespace ET
{
    /// <summary>怪物/压测机器人巡逻（出生点半径内随机点）；表参数见 MonsterPatrolNodeParamHelper。</summary>
    [ComponentOf(typeof(Unit))]
    public class MonsterPatrolComponent : Entity, IAwake
    {
        public float3 SpawnCenter;

        /// <summary>A/1000：巡逻半径。</summary>
        public float PatrolRadiusM;

        /// <summary>B/1000：巡逻间隔（毫秒）。</summary>
        public int PatrolIntervalMs;

        public long NextMoveTime;

        /// <summary>0 待机；1 已下发寻路，等待到达。</summary>
        public byte PatrolPhase;

        /// <summary>C=1 时追击玩家。</summary>
        public bool ChaseEnabled;

        /// <summary>D/1000：警戒范围（怪物与玩家水平距离），进入后开始追击；0 不限制（仅 C=1）。</summary>
        public float AlertRangeM;

        /// <summary>E/1000：追击范围（相对出生点），超出则脱战回巢；0 不限制（仅 C=1）。</summary>
        public float ChaseRangeM;

        /// <summary>F/1000：追击间隔/休息时间（毫秒，仅 C=1）。</summary>
        public int ChaseRestMs;

        /// <summary>G/1000：追击时与玩家最近停靠距离（仅 C=1）。</summary>
        public float ChaseMinDistanceM;

        /// <summary>0 巡逻；1 追击；2 返回出生点。</summary>
        public byte MoveIntent;

        public long ChaseTargetId;
    }
}
