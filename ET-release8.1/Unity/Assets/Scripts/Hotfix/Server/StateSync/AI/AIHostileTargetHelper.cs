using Unity.Mathematics;

namespace ET.Server
{
    /// <summary>AI 选敌对单位（巡逻追击 / 自动施法共用）。</summary>
    public static class AIHostileTargetHelper
    {
        public static bool IsHostileTarget(Unit self, Unit target)
        {
            if (target == null || target.IsDisposed || target == self)
            {
                return false;
            }

            if (!target.IsBattleSelect())
            {
                return false;
            }

            return CampHelper.IsHostile(self, target);
        }

        public static Unit FindNearestHostile(Unit selfUnit, float maxRange)
        {
            if (selfUnit == null || maxRange <= 0f)
            {
                return null;
            }

            float maxDistSqr = maxRange * maxRange;
            Unit nearest = null;
            float nearestDistSqr = maxDistSqr;

            AOIEntity selfAoi = selfUnit.GetComponent<AOIEntity>();
            if (selfAoi != null)
            {
                foreach (AOIEntity seen in selfAoi.GetSeeUnits().Values)
                {
                    Unit unit = seen?.Unit;
                    if (!IsHostileTarget(selfUnit, unit))
                    {
                        continue;
                    }

                    float distSqr = math.lengthsq(unit.Position - selfUnit.Position);
                    if (distSqr <= nearestDistSqr)
                    {
                        nearestDistSqr = distSqr;
                        nearest = unit;
                    }
                }

                if (nearest != null)
                {
                    return nearest;
                }
            }

            UnitComponent unitComponent = selfUnit.Scene()?.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return null;
            }

            foreach (Entity entity in unitComponent.Children.Values)
            {
                if (entity is not Unit unit)
                {
                    continue;
                }

                if (!IsHostileTarget(selfUnit, unit))
                {
                    continue;
                }

                float distSqr = math.lengthsq(unit.Position - selfUnit.Position);
                if (distSqr <= nearestDistSqr)
                {
                    nearestDistSqr = distSqr;
                    nearest = unit;
                }
            }

            return nearest;
        }
    }
}