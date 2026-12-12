using System;
using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Options;
using System.ComponentModel;

namespace ET
{
    [Config]
    public partial class DayNightConfigCategory : Singleton<DayNightConfigCategory>, IMerge
    {
        [BsonElement]
        [BsonDictionaryOptions(DictionaryRepresentation.ArrayOfArrays)]
        private Dictionary<int, DayNightConfig> dict = new();
		
        public void Merge(object o)
        {
            DayNightConfigCategory s = o as DayNightConfigCategory;
            foreach (var kv in s.dict)
            {
                this.dict.Add(kv.Key, kv.Value);
            }
        }
		
        public DayNightConfig Get(int id)
        {
            this.dict.TryGetValue(id, out DayNightConfig item);

            if (item == null)
            {
                throw new Exception($"配置找不到，配置表名: {nameof (DayNightConfig)}，配置id: {id}");
            }

            return item;
        }
		
        public bool Contain(int id)
        {
            return this.dict.ContainsKey(id);
        }

        public Dictionary<int, DayNightConfig> GetAll()
        {
            return this.dict;
        }

        public DayNightConfig GetOne()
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

	public partial class DayNightConfig: ProtoObject, IConfig
	{
		/// <summary>Id</summary>
		public int Id { get; set; }
		/// <summary>经过时间</summary>
		public int ElapsedTime { get; set; }
		/// <summary>时间枚举</summary>
		public int DayNightValue { get; set; }
		/// <summary>节点参数</summary>
		public float[] _NodeParams;
		
		[BsonIgnore]
		public float[] NodeParams
		{
			get
			{
				if(_NodeParams == null)
					_NodeParams = new float[] { };
				return _NodeParams;
			}
		}

	}
}
