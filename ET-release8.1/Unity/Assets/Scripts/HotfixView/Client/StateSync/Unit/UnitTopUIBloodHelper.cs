using XEngine.Hud;

namespace ET.Client
{
    public static class UnitTopUIBloodHelper
    {
        /// <summary>相对本地玩家：敌对红条，友方绿条（与遥感 CampHelper 阵营一致）。</summary>
        public static Enum_HudBloodType ResolveBloodType(Unit unit)
        {
            if (unit == null || unit.IsDisposed)
            {
                return Enum_HudBloodType.Blood_Green;
            }

            Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(unit.Scene());
            if (myUnit == null || myUnit.IsDisposed || unit.Id == myUnit.Id)
            {
                return Enum_HudBloodType.Blood_Green;
            }

            if (CampHelper.IsHostile(myUnit, unit))
            {
                return Enum_HudBloodType.Blood_Red;
            }

            return Enum_HudBloodType.Blood_Green;
        }
    }
}