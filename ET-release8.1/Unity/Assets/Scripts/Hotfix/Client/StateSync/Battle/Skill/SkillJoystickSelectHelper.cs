using System;
using Unity.Mathematics;

namespace ET.Client
{
    /// <summary>
    /// 技能遥感指示：仅客户端预览选目标（<see cref="SkillConfig.JoystickSelectParam"/>）。
    /// </summary>
    public static class SkillJoystickSelectHelper
    {
        private const float MinDirectionSqr = 0.01f;
        private const float DotTieEpsilon = 0.0001f;

        public static bool TryGetJoystickFanParam(SkillConfig skillConfig, out int radiusMm, out int angleDeg)
        {
            radiusMm = 0;
            angleDeg = 0;
            if (skillConfig == null || skillConfig.JoystickType != SkillJoystickTypeDefine.Joystick)
            {
                return false;
            }

            int[] param = skillConfig.JoystickSelectParam;
            if (param == null || param.Length < 2 || param[0] <= 0 || param[1] <= 0)
            {
                return false;
            }

            radiusMm = param[0];
            angleDeg = param[1];
            return true;
        }

        /// <summary>
        /// 类型 3（Piloto 圆环 prefab scale=1 地径约 1m，显示倍率 = 地径mm/1000）。
        /// 填 2 个：param[0] 脚下大圈地径(mm)，param[1] 摇杆半径(mm)；落点小圈地径与 param[1] 相同。
        /// 填 3 个：param[0] 大圈地径，param[1] 落点小圈地径，param[2] 摇杆拖拽半径(mm)。
        /// </summary>
        public static bool TryGetJoystickPositionCircleParam(SkillConfig skillConfig, out int rangeMm, out int markerDiameterMm,
            out int bgDiameterMm)
        {
            rangeMm = 0;
            markerDiameterMm = 0;
            bgDiameterMm = 0;
            if (skillConfig == null || skillConfig.JoystickType != SkillJoystickTypeDefine.PositionCircle)
            {
                return false;
            }

            int[] param = skillConfig.JoystickSelectParam;
            if (param == null || param.Length < 2 || param[0] <= 0 || param[1] <= 0)
            {
                return false;
            }

            if (param.Length == 2)
            {
                bgDiameterMm = param[0];
                rangeMm = param[1];
                markerDiameterMm = param[1];
                return true;
            }

            bgDiameterMm = param[0];
            markerDiameterMm = param[1];
            rangeMm = param[2] > 0 ? param[2] : param[1];
            int maxDragMm = bgDiameterMm > 0 ? bgDiameterMm / 2 : rangeMm;
            if (rangeMm > maxDragMm)
            {
                rangeMm = maxDragMm;
            }

            return true;
        }

        /// <summary>扇形内到中轴线垂直距离最小者；同线时取平面距离更近。CampBranch 友/敌同一池按中轴选，施法时再分支 Cast。</summary>
        public static Unit PickFanTarget(Unit caster, DisplaySelectType displayType, int radiusMm, int angleDeg, float3 forward)
        {
            if (caster == null || caster.IsDisposed)
            {
                return null;
            }

            if (!TryNormalizeFanForward(caster, ref forward, out float fwdX, out float fwdZ, out float cosHalfAngle, out float radiusSqr,
                    out float originX, out float originZ, radiusMm, angleDeg))
            {
                return null;
            }

            UnitComponent unitComponent = caster.Scene()?.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return null;
            }

            return PickBestInFan(unitComponent, caster, originX, originZ, fwdX, fwdZ, cosHalfAngle, radiusSqr, unit =>
                IsPreviewTargetValid(caster, unit, displayType));
        }

        private static bool TryNormalizeFanForward(Unit caster, ref float3 forward, out float fwdX, out float fwdZ,
            out float cosHalfAngle, out float radiusSqr, out float originX, out float originZ, int radiusMm, int angleDeg)
        {
            forward.y = 0;
            if (math.lengthsq(forward) <= MinDirectionSqr)
            {
                forward = caster.Forward;
                forward.y = 0;
            }

            if (math.lengthsq(forward) <= MinDirectionSqr)
            {
                forward = new float3(0, 0, 1);
            }
            else
            {
                forward = math.normalize(forward);
            }

            float halfAngleDeg = angleDeg * 0.5f;
            cosHalfAngle = math.cos(math.radians(halfAngleDeg));
            float radiusM = radiusMm / 1000f;
            radiusSqr = radiusM * radiusM;
            originX = caster.Position.x;
            originZ = caster.Position.z;
            fwdX = forward.x;
            fwdZ = forward.z;
            return true;
        }

        private static Unit PickBestInFan(UnitComponent unitComponent, Unit caster, float originX, float originZ, float fwdX,
            float fwdZ, float cosHalfAngle, float radiusSqr, Func<Unit, bool> matchCamp)
        {
            if (unitComponent == null || matchCamp == null)
            {
                return null;
            }

            Unit best = null;
            float bestPerpDistSqr = float.MaxValue;
            float bestDistSqr = float.MaxValue;

            foreach (Entity entity in unitComponent.Children.Values)
            {
                if (entity is not Unit unit || unit.IsDisposed || unit.Id == caster.Id)
                {
                    continue;
                }

                if (!unit.IsBattleUnit() || !IsAliveUnit(unit) || !matchCamp(unit))
                {
                    continue;
                }

                float dx = unit.Position.x - originX;
                float dz = unit.Position.z - originZ;
                float distSqr = dx * dx + dz * dz;
                if (distSqr > radiusSqr || distSqr <= MinDirectionSqr)
                {
                    continue;
                }

                float axisDot = (fwdX * dx + fwdZ * dz) * math.rsqrt(distSqr);
                if (axisDot < cosHalfAngle)
                {
                    continue;
                }

                // 中轴距离：单位 forward 下，到射线原点→forward 的垂直距离平方（比单纯比夹角更符合「贴中线」）
                float proj = fwdX * dx + fwdZ * dz;
                float perpDistSqr = distSqr - proj * proj;
                if (perpDistSqr < 0f)
                {
                    perpDistSqr = 0f;
                }

                if (perpDistSqr < bestPerpDistSqr - DotTieEpsilon ||
                    (perpDistSqr <= bestPerpDistSqr + DotTieEpsilon && distSqr < bestDistSqr))
                {
                    bestPerpDistSqr = perpDistSqr;
                    bestDistSqr = distSqr;
                    best = unit;
                }
            }

            return best;
        }

        private static bool IsPreviewTargetValid(Unit caster, Unit target, DisplaySelectType displayType)
        {
            if (!target.IsBattleUnit() || !IsAliveUnit(target))
            {
                return false;
            }

            return displayType switch
            {
                DisplaySelectType.FriendlyTarget => CampHelper.IsAlly(caster, target),
                DisplaySelectType.EnemyTarget => CampHelper.IsHostile(caster, target),
                DisplaySelectType.All => true,
                DisplaySelectType.CampBranch => target.Id != caster.Id &&
                    (CampHelper.IsAlly(caster, target) || CampHelper.IsHostile(caster, target)),
                _ => false,
            };
        }

        private static bool IsAliveUnit(Unit unit)
        {
            NumericComponent numericComponent = unit?.GetComponent<NumericComponent>();
            if (numericComponent == null)
            {
                return true;
            }

            return numericComponent[NumericType.Hp] > 0;
        }
    }
}