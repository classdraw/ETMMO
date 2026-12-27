using UnityEngine;
using XEngine.Hud;

namespace ET.Client
{
    [EntitySystemOf(typeof(UnitTopUIComponent))]
    [FriendOf(typeof(UnitTopUIComponent))]
    public static partial class UnitTopUIComponentSystem
    {
        [EntitySystem]
        private static void Awake(this UnitTopUIComponent self)
        {
            var gameObject = self.GetParent<Unit>().GetComponent<GameObjectComponent>().GameObject;
            Transform hudParent = gameObject.transform;
            float titleOffsetY = 1.5f;

            ReferenceCollector referenceCollector = gameObject.GetComponent<ReferenceCollector>();
            GameObject hudAnchor = referenceCollector?.Get<GameObject>("Hud");
            if (hudAnchor != null)
            {
                hudParent = hudAnchor.transform;
                titleOffsetY = 0f;
            }

            self.HudInfoObj = new GameObject("HudInfoObj");
            self.HudInfoObj.transform.SetParent(hudParent, false);
            self.HudInfoObj.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            self.HudInfoScript = self.HudInfoObj.AddComponent<HudInfo>();
            self.HudInfoScript.TitleWorldOffsetY = titleOffsetY;

            var unit = self.GetParent<Unit>();
            string displayName = UnitTopUINameHelper.GetDisplayName(unit);
            Enum_HudBloodType bloodType = UnitTopUIBloodHelper.ResolveBloodType(unit);
            if (unit.IsMonster())
            {
                self.HudInfoScript.DisplayMonster(displayName, bloodType);
            }
            else
            {
                self.HudInfoScript.DisplayPlayer(displayName, bloodType);
            }

            self.RefreshHpBar();
        }
        [EntitySystem]
        private static void Destroy(this UnitTopUIComponent self)
        {
            self.HudInfoScript?.Release();
            if (self.HudInfoObj!=null)
            {
                GameObject.Destroy(self.HudInfoObj);
            }
            self.HudInfoObj = null;
            self.HudInfoScript = null;
        }

        public static void RefreshHpBar(this UnitTopUIComponent self)
        {
            if (self == null || self.IsDisposed || self.HudInfoScript == null)
            {
                return;
            }

            Unit unit = self.GetParent<Unit>();
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            self.HudInfoScript.RefreshHpLv(unit.GetHpLv());
        }
    }
}

