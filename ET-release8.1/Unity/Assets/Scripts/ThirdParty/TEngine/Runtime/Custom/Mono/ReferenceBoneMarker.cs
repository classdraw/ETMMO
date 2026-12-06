using UnityEngine;

namespace ET
{
    /// <summary>
    /// 与 <see cref="ReferenceCollector"/> 配合：挂在骨骼/挂点物体上，点击 Inspector「角色骨骼」时按 key 写入引用列表。
    /// key 可手填；留空则按 <see cref="boneKeyType"/>，为 FromObjectName 时使用物体名。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/Reference Bone Marker")]
    public class ReferenceBoneMarker : MonoBehaviour
    {
        [Tooltip("ReferenceCollector 中的 key；非空时优先使用。")]
        public string key;

        [Tooltip("key 为空且非 FromObjectName 时，使用该枚举名作为 key（与 BindBoneType 一致）。")]
        public ReferenceBindBoneKeyType boneKeyType = ReferenceBindBoneKeyType.FromObjectName;

        public string ResolveKey()
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                return key.Trim();
            }

            if (boneKeyType != ReferenceBindBoneKeyType.FromObjectName)
            {
                return boneKeyType.ToString();
            }

            return gameObject.name;
        }
    }

    /// <summary>与业务 <see cref="BindBoneType"/> 数值一致，供 TEngine 程序集内标记骨骼 key。</summary>
    public enum ReferenceBindBoneKeyType : byte
    {
        Body = 0,
        Head = 1,
        Foot = 2,
        LeftHand = 3,
        RightHand = 4,
        FromObjectName = 255,
    }
}