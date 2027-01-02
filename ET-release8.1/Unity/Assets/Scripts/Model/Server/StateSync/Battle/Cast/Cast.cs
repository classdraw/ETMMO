using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using Unity.Mathematics;

namespace ET.Server
{
    [ChildOf(typeof(CastComponent))]
    public class Cast:Entity,IAwake<int>,IDestroy
    {
        public int ConfigId;//cast表id

        /// <summary>本次施法对应的 SkillConfig.Id；成功释放前由 <see cref="ET.Server.CastHelper"/> 写入，释放时须 &gt; 0。</summary>
        [BsonIgnore]
        public int SkillConfigId;

        [BsonIgnore]
        public CastConfig Config
        {
            get
            {
                return CastConfigCategory.Instance.Get(this.ConfigId);
            }
        }
        
        [BsonIgnore]
        public EntityRef<Unit> Caster;//释放者
        [BsonIgnore]
        public EntityRef<Unit> InputUnit;//释放者
        
        [BsonIgnore]
        public List<long> Targets = new List<long>();//技能目标


        public long InputUnitId;//输入的id
        public float3 InputPos;
        public long StartTime;//技能开始时间

        [BsonIgnore]
        public bool ScaleTimelineByAtkSpeed;

        [BsonIgnore]
        public int EffectiveTotalTime;

        [BsonIgnore]
        public int EffectiveUnBreakTime;

        [BsonIgnore]
        public List<int> EffectiveTimes = new();

        [BsonIgnore]
        public MultiMap<int, CastActionTimes> EffectiveTimesDict = new();

        [BsonIgnore]
        public int PlayDurationMs;

        /// <summary>本次施法使用动态随机时间轴（见 <see cref="CastDynamicTimelineHelper"/>）。</summary>
        [BsonIgnore]
        public bool UseDynamicTimeline;

        /// <summary>与 <see cref="EffectiveTimesDict"/> 中 Index 对应，长度即随机段数。</summary>
        [BsonIgnore]
        public int[] RuntimeHitActions;

        /// <summary>本次施法 MoveToTarget 蹭伤已结算过的单位（每名敌人至多 1 次途经伤）。</summary>
        [BsonIgnore]
        public HashSet<long> PathTouchHitUnitIds = new();
    }
}

