using System.Collections.Generic;

namespace ET.Client
{
    [ComponentOf(typeof(Unit))]
    public class ClientSkillStatusComponent : Entity, IAwake, IDestroy
    {
        /// <summary>与服务端 SkillStatusComponent.CurrentSkill 对应，仅行为技能（UnBreakTime&gt;=0）。</summary>
        public long CurrentSkillCastInstanceId;

        /// <summary>SkillConfig.Id → CD 结束时间。</summary>
        public Dictionary<int, long> CoolDownEndTimes = new Dictionary<int, long>();

        /// <summary>SkillConfig.Id → CD 开始时间。</summary>
        public Dictionary<int, long> CoolDownStartTimes = new Dictionary<int, long>();

        /// <summary>SkillConfig.Id → 技能等级（与服务端 SkillStatusComponent.SkillLevels 对齐，用于 UI）。</summary>
        public Dictionary<int, int> SkillLevels = new Dictionary<int, int>();

        /// <summary>技能装配槽：槽位下标(0起) → SkillConfig.Id。</summary>
        public Dictionary<int, int> EquippedSlots = new Dictionary<int, int>();
    }
}
