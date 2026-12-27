using System;
using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Options;
using System.ComponentModel;

namespace ET
{
    [Config]
    public partial class SkillConfigCategory : Singleton<SkillConfigCategory>, IMerge
    {
        [BsonElement]
        [BsonDictionaryOptions(DictionaryRepresentation.ArrayOfArrays)]
        private Dictionary<int, SkillConfig> dict = new();
		
        public void Merge(object o)
        {
            SkillConfigCategory s = o as SkillConfigCategory;
            foreach (var kv in s.dict)
            {
                this.dict.Add(kv.Key, kv.Value);
            }
        }
		
        public SkillConfig Get(int id)
        {
            this.dict.TryGetValue(id, out SkillConfig item);

            if (item == null)
            {
                throw new Exception($"配置找不到，配置表名: {nameof (SkillConfig)}，配置id: {id}");
            }

            return item;
        }
		
        public bool Contain(int id)
        {
            return this.dict.ContainsKey(id);
        }

        public Dictionary<int, SkillConfig> GetAll()
        {
            return this.dict;
        }

        public SkillConfig GetOne()
        {
            if (this.dict == null || this.dict.Count <= 0)
            {
                return null;
            }
            
            var enumerator = this.dict.Values.GetEnumerator();
            enumerator.MoveNext();
            return enumerator.Current; 
        }
    }

	public partial class SkillConfig: ProtoObject, IConfig
	{
		/// <summary>Id</summary>
		public int Id { get; set; }
		/// <summary>目标选择方式</summary>
		public int DisplaySelectType { get; set; }
		/// <summary>出生技能</summary>
		public bool BornSkill { get; set; }
		/// <summary>所属UnitId</summary>
		public int UnitId { get; set; }
		/// <summary>施法表id</summary>
		public int[] _CastId;
		
		[BsonIgnore]
		public int[] CastId
		{
			get
			{
				if(_CastId == null)
					_CastId = new int[] { };
				return _CastId;
			}
		}
		/// <summary>名字</summary>
		public string Title { get; set; }
		/// <summary>技能冷却</summary>
		public int CoolDown { get; set; }
		/// <summary>最大等级</summary>
		public int MaxLevel { get; set; }
		/// <summary>描述</summary>
		public string Desc { get; set; }
		/// <summary>释放属性Check</summary>
		public float[] _CheckFunc;
		
		[BsonIgnore]
		public float[] CheckFunc
		{
			get
			{
				if(_CheckFunc == null)
					_CheckFunc = new float[] { };
				return _CheckFunc;
			}
		}
		/// <summary>释放消耗方法</summary>
		public float[] _ConsumeFunc;
		
		[BsonIgnore]
		public float[] ConsumeFunc
		{
			get
			{
				if(_ConsumeFunc == null)
					_ConsumeFunc = new float[] { };
				return _ConsumeFunc;
			}
		}
		/// <summary>遥感方式</summary>
		public int JoystickType { get; set; }
		/// <summary>指示器参数</summary>
		public int[] _JoystickSelectParam;
		
		[BsonIgnore]
		public int[] JoystickSelectParam
		{
			get
			{
				if(_JoystickSelectParam == null)
					_JoystickSelectParam = new int[] { };
				return _JoystickSelectParam;
			}
		}
		/// <summary>技能icon</summary>
		public string Icon { get; set; }

	}
}
