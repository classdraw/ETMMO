using System;

namespace ET
{
    /// <summary>RO 经典玩家人物战斗派生公式（与 <c>NumericHelper</c> 服务端实现一致）。</summary>
    public static class RoClassicPlayerCombatHelper
    {
        public static int SumFromOneToN(int n)
        {
            if (n < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(n), n, "n 必须为非负整数");
            }

            return n * (n + 1) / 2;
        }

        public static int CalcHpResult(int level, int vit, double jobHp)
        {
            int levelAdd = SumFromOneToN(level);
            double baseHp = 35d + level * 5d + levelAdd * jobHp;
            double maxHp = baseHp * (1d + vit / 100d);
            return (int)maxHp;
        }

        public static int CalcSpResult(int level, int intell, double jobSp)
        {
            double baseSp = 10d + level * jobSp;
            double maxSp = baseSp * (1d + intell / 100d);
            return (int)maxSp;
        }

        public static int CalcPlayerMeleeAtk(int str, int dex, int luk)
        {
            return str + (str / 10) * (str / 10) + dex / 5 + luk / 5;
        }

        public static int CalcPlayerRangedAtk(int dex, int str, int luk)
        {
            return dex + (dex / 10) * (dex / 10) + str / 5 + luk / 5;
        }

        public static int CalcPlayerDef(int vit)
        {
            return (int)(vit * 0.8d);
        }

        public static int CalcPlayerMAtkMin(int intell)
        {
            return intell + (intell / 7) * (intell / 7);
        }

        public static int CalcPlayerMAtkMax(int intell)
        {
            return intell + (intell / 5) * (intell / 5);
        }

        public static int CalcPlayerMDef(int intell)
        {
            return intell / 2;
        }

        public static int CalcPlayerHit(int level, int dex)
        {
            return level + dex;
        }

        public static int CalcPlayerFlee(int level, int agi)
        {
            return level + agi;
        }

        public const int MinAttackIntervalMs = 250;

        /// <summary>策划武器表：徒手／兽形 <c>T_base_ms</c>（装备系统接入前默认空手）。</summary>
        public const int UnarmedAttackIntervalBaseMs = 850;

        /// <summary>玩家未识别武器时的普攻基础间隔，当前等同空手。</summary>
        public const int DefaultWeaponAttackIntervalMs = UnarmedAttackIntervalBaseMs;

        /// <summary>新角色默认空手；装备系统上线后在此按主手武器返回 <c>T_base_ms</c>。</summary>
        public static int GetPlayerWeaponBaseIntervalMs()
        {
            return UnarmedAttackIntervalBaseMs;
        }

        public static int AttackSpeedBp(int agi, int dex, int bonusBp = 0)
        {
            int agiUsed = Math.Clamp(agi, 0, 200);
            int dexUsed = Math.Clamp(dex, 0, 200);
            return Math.Clamp(30 * agiUsed + 10 * dexUsed + bonusBp, -5000, 5000);
        }

        /// <summary>普攻间隔毫秒（策划文档 T_attack_ms；与 Skill CD 无关）。</summary>
        public static int CalcAttackIntervalMs(int agi, int dex, int weaponBaseMs = DefaultWeaponAttackIntervalMs, int bonusBp = 0)
        {
            weaponBaseMs = Math.Max(1, weaponBaseMs);
            int bp = AttackSpeedBp(agi, dex, bonusBp);
            long scaled = ((long)weaponBaseMs * (10000 - bp) + 9999) / 10000;
            return (int)Math.Max(MinAttackIntervalMs, scaled);
        }

        /// <summary>面板展示：每秒攻击次数（默认空手 <c>T_base</c>）。</summary>
        public static float CalcPlayerAtkSpeed(int agi, int dex)
        {
            return CalcPlayerAtkSpeed(agi, dex, GetPlayerWeaponBaseIntervalMs());
        }

        public static float CalcPlayerAtkSpeed(int agi, int dex, int weaponBaseMs)
        {
            int intervalMs = CalcAttackIntervalMs(agi, dex, weaponBaseMs);
            return 1000f / intervalMs;
        }
    }
}