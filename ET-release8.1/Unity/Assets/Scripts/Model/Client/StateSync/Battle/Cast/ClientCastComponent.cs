using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    public struct ClientCastViewSnapshot
    {
        public int ConfigId;
        public float3 InputPos;
        public int RuntimeHitCount;
    }

    [ComponentOf(typeof(Unit))]
    public class ClientCastComponent:Entity,IAwake,IDestroy
    {
        public Dictionary<long, EntityRef<ClientCast>> Casts = new Dictionary<long, EntityRef<ClientCast>>();

        /// <summary>CastFinish 后 M2C_CastHit 可能晚到，保留表现所需字段直到同 CastId 再次施法。</summary>
        public Dictionary<long, ClientCastViewSnapshot> FinishedCastViewSnapshots =
            new Dictionary<long, ClientCastViewSnapshot>();
    }
}

