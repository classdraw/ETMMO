using System.Collections.Generic;

namespace ET.Client
{
    /// <summary>
    /// 客户端的cast
    /// </summary>
    [ChildOf(typeof(ClientCastComponent))]
    public class ClientCast:Entity,IAwake<int>,IDestroy
    {
        public int ConfigId;
        public CastConfig Config => CastConfigCategory.Instance.Get(this.ConfigId);

        public long CasterId;

        public List<long> TargetsId = new List<long>();

        /// <summary>服务端动态时间轴下发的命中段数；0 表示使用 Cast 表静态 HitEffect。</summary>
        public int RuntimeHitCount;

        /// <summary>坐标施法落点。</summary>
        public Unity.Mathematics.float3 InputPos;
    }
}

