using UnityEngine;

namespace ET
{
    /// <summary>
    /// Role / Ground 上的 Collider 仅用于点选、寻路射线，不参与物理碰撞。
    /// </summary>
    public static class PickLogicColliderHelper
    {
        public const string RoleLayerName = "Role";
        public const string GroundLayerName = "Ground";

        /// <summary>客户端进图后调用一次：关闭 Role、Ground 与其它层的物理碰撞（射线仍命中）。</summary>
        public static void ConfigurePickOnlyPhysicsLayers()
        {
            DisableLayerPhysicsCollision(LayerMask.NameToLayer(RoleLayerName));
            DisableLayerPhysicsCollision(LayerMask.NameToLayer(GroundLayerName));
        }

        /// <summary>创建单位视图后：Role 层 Collider 强制为 Trigger，并消除刚体物理影响。</summary>
        public static void ApplyUnitPickColliders(GameObject unitRoot)
        {
            if (unitRoot == null)
            {
                return;
            }

            int roleLayer = LayerMask.NameToLayer(RoleLayerName);
            if (roleLayer < 0)
            {
                return;
            }

            Collider[] colliders = unitRoot.GetComponentsInChildren<Collider>(true);
            foreach (Collider col in colliders)
            {
                if (col.gameObject.layer != roleLayer)
                {
                    continue;
                }

                col.isTrigger = true;
            }

            Rigidbody[] rigidbodies = unitRoot.GetComponentsInChildren<Rigidbody>(true);
            foreach (Rigidbody rb in rigidbodies)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        private static void DisableLayerPhysicsCollision(int layer)
        {
            if (layer < 0)
            {
                return;
            }

            for (int other = 0; other < 32; other++)
            {
                Physics.IgnoreLayerCollision(layer, other, true);
            }
        }
    }
}