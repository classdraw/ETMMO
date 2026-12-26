using System;
using System.Collections.Generic;

namespace ET
{
    /// <summary>Cast 时间轴按攻速缩放（<see cref="CastConfig.ScaleTimelineByAtkSpeed"/>；不改变 Skill CD）。</summary>
    public static class CastTimelineHelper
    {
        /// <summary>普攻 <c>T_attack_ms</c>；玩家固定空手 <see cref="RoClassicPlayerCombatHelper.UnarmedAttackIntervalBaseMs"/>，怪物用面板 <see cref="NumericType.AtkSpeed"/>。</summary>
        public static int GetUnitAttackIntervalMs(Unit unit)
        {
            if (unit == null || unit.IsDisposed)
            {
                return RoClassicPlayerCombatHelper.GetPlayerWeaponBaseIntervalMs();
            }

            NumericComponent numeric = unit.GetComponent<NumericComponent>();
            if (numeric == null || numeric.IsDisposed)
            {
                return RoClassicPlayerCombatHelper.GetPlayerWeaponBaseIntervalMs();
            }

            UnitType unitType = (UnitType)UnitConfigCategory.Instance.Get(unit.ConfigId).Type;
            if (unitType != UnitType.Player)
            {
                float atkSpeed = numeric.GetAsFloat(NumericType.AtkSpeed);
                if (atkSpeed > 0.0001f)
                {
                    int fromAps = (int)Math.Ceiling(1000f / atkSpeed);
                    return Math.Max(RoClassicPlayerCombatHelper.MinAttackIntervalMs, fromAps);
                }
            }

            // 玩家：新角色默认空手 T_base=850；装备/BUFF 的 bp 后续再接
            int weaponBase = RoClassicPlayerCombatHelper.GetPlayerWeaponBaseIntervalMs();
            return RoClassicPlayerCombatHelper.CalcAttackIntervalMs(
                numeric.GetAsInt(NumericType.AGI),
                numeric.GetAsInt(NumericType.DEX),
                weaponBase,
                bonusBp: 0);
        }

        public static int ScaleTimelineMs(int configMs, int attackIntervalMs, int timelineBaseMs)
        {
            if (configMs <= 0)
            {
                return 0;
            }

            if (timelineBaseMs <= 0)
            {
                return configMs;
            }

            return (int)(((long)configMs * attackIntervalMs + timelineBaseMs - 1) / timelineBaseMs);
        }

        public static int ResolveTimelineBaseMs(CastConfig config)
        {
            if (config.TotalTime > 0)
            {
                return config.TotalTime;
            }

            return 1000;
        }

        public static void ResolveScaledTimeline(
            CastConfig config,
            int attackIntervalMs,
            out int effectiveTotalMs,
            out int effectiveUnBreakMs,
            List<int> sortedTimes,
            MultiMap<int, CastActionTimes> timesDict)
        {
            int timelineBaseMs = ResolveTimelineBaseMs(config);
            attackIntervalMs = Math.Max(RoClassicPlayerCombatHelper.MinAttackIntervalMs, attackIntervalMs);
            effectiveTotalMs = attackIntervalMs;
            effectiveUnBreakMs = ScaleTimelineMs(config.UnBreakTime, attackIntervalMs, timelineBaseMs);
            if (config.UnBreakTime > 0 && effectiveUnBreakMs > effectiveTotalMs)
            {
                effectiveUnBreakMs = effectiveTotalMs;
            }

            sortedTimes.Clear();
            timesDict.Clear();

            AppendScaledHitTimes(config.SelfHitActionTimes, true, attackIntervalMs, timelineBaseMs, sortedTimes, timesDict);
            AppendScaledHitTimes(config.HitActionTimes, false, attackIntervalMs, timelineBaseMs, sortedTimes, timesDict);
            sortedTimes.Sort();
        }

        private static void AppendScaledHitTimes(
            int[] configTimes,
            bool isSelfHit,
            int attackIntervalMs,
            int timelineBaseMs,
            List<int> sortedTimes,
            MultiMap<int, CastActionTimes> timesDict)
        {
            for (int i = 0; i < configTimes.Length; i++)
            {
                int time = ScaleTimelineMs(configTimes[i], attackIntervalMs, timelineBaseMs);
                if (!sortedTimes.Contains(time))
                {
                    sortedTimes.Add(time);
                }

                timesDict.Add(time, new CastActionTimes { Index = i, IsSelfHit = isSelfHit });
            }
        }
    }
}