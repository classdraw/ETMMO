using System;

namespace ET.Server
{
    [FriendOfAttribute(typeof(ET.Server.ReliveComponent))]
    [FriendOfAttribute(typeof(ET.Server.Cast))]
    [FriendOfAttribute(typeof(ET.Server.Buff))]
    public static class BattleHelper
    {
        /// <summary>
        /// 结算战斗
        ///  必须同步，不可以改成异步，否则复杂度高还有问题
        /// 可以用携程，但是不可把整个战斗计算改成异步
        /// </summary>
        public static void CalcAttack(Unit attacker, Unit target, Actions actions)
        {
            int[] param = actions.Config.ActionsParam;
            if (param == null || param.Length < 3)
            {
                Log.Error($"CalcAttack ActionsParam invalid: configId={actions.Config.Id}");
                return;
            }

            int skillConfigId = ResolveSkillConfigId(actions);
            int damage = CalcDamage(attacker, skillConfigId, param, actions);
            if (damage == 0)
            {
                return;
            }

            NumericComponent numericComponent = target.GetComponent<NumericComponent>();
            if (numericComponent == null)
            {
                return;
            }

            long oldHp = numericComponent[NumericType.Hp];
            // damage < 0 扣血，damage > 0 加血
            long targetHp = numericComponent[NumericType.Hp] + damage;
            numericComponent[NumericType.HpBase] = Math.Clamp(targetHp, 0, numericComponent[NumericType.MaxHp]);

            long newHp = numericComponent[NumericType.Hp];
            long realDamage = newHp - oldHp;

            if (realDamage != 0)
            {
                //广播
                M2C_BattleResult m2CBattleResult = M2C_BattleResult.Create();
                m2CBattleResult.AttackerId = attacker.Id;
                m2CBattleResult.TargetId = target.Id;
                m2CBattleResult.Damage = realDamage;
                m2CBattleResult.IsCrit = false;
                MapMessageHelper.SendClient(target, m2CBattleResult, NoticeClientType.Broadcast);//客户端飘字
            }

            //死亡逻辑
            if (oldHp > 0 && newHp == 0)
            {
                Kill(attacker, target);
            }
        }

        /// <summary>
        /// 命中、结束动作同步执行，此时 Cast 还在。子弹和 Buff 在 Cast 销毁后结算是正常的，伤害仍然要打。
        /// Cast：优先 <see cref="Cast.SkillConfigId"/>，否则按已学/配表反查。
        /// Buff：仅追溯公式用 skillId（<see cref="Buff.AddCastConfigId"/> + 来源单位已学/配表）；等级用 <see cref="Buff.SkillLevel"/> 快照，不读 SkillStatus。
        /// </summary>
        private static int ResolveSkillConfigId(Actions actions)
        {
            Cast cast = actions.CastSelf;
            if (cast != null && !cast.IsDisposed)
            {
                if (cast.SkillConfigId > 0)
                {
                    return cast.SkillConfigId;
                }

                Unit caster = cast.Caster;
                SkillStatusComponent skillStatus = caster?.GetComponent<SkillStatusComponent>();
                if (skillStatus != null && !skillStatus.IsDisposed
                    && skillStatus.TryGetLearnedSkillIdByCastId(cast.ConfigId, out int learnedSkillId))
                {
                    return learnedSkillId;
                }

                if (SkillConfigLookup.TryGetSkillIdByCastId(cast.ConfigId, out int skillConfigId))
                {
                    return skillConfigId;
                }
            }

            Buff buff = actions.BuffSelf;
            if (buff != null && buff.AddCastConfigId > 0)
            {
                if (buff.AddUnitId > 0)
                {
                    Unit addUnit = buff.Scene()?.GetComponent<UnitComponent>()?.Get(buff.AddUnitId);
                    SkillStatusComponent addSkillStatus = addUnit?.GetComponent<SkillStatusComponent>();
                    if (addSkillStatus != null && !addSkillStatus.IsDisposed
                        && addSkillStatus.TryGetLearnedSkillIdByCastId(buff.AddCastConfigId, out int learnedSkillId))
                    {
                        return learnedSkillId;
                    }
                }

                if (SkillConfigLookup.TryGetSkillIdByCastId(buff.AddCastConfigId, out int buffSkillId))
                {
                    return buffSkillId;
                }
            }

            return 0;
        }

        private const int DamageFuncKeyIndex = 2;

        /// <summary>
        /// 伤害 ActionsParam：A 属性，B <see cref="DamageAttackType"/>，C Func 编号，其后为 Func 参数。A/B/C 必填。
        /// 整段参数作为 args 传入，函数编号取下标 2。返回 int 即伤害，负数扣血。
        /// </summary>
        private static int CalcDamage(Unit attacker, int skillConfigId, int[] param, Actions actions)
        {
            int skillConfigLevel = 0;
            Buff buff = actions?.BuffSelf;
            if (buff != null && buff.SkillLevel >= SkillStatusComponentSystem.DefaultSkillLevel)
            {
                skillConfigLevel = buff.SkillLevel;
            }
            else if (skillConfigId > 0)
            {
                SkillStatusComponent skillStatus = attacker.GetComponent<SkillStatusComponent>();
                if (skillStatus != null && !skillStatus.IsDisposed)
                {
                    skillConfigLevel = skillStatus.GetSkillLevel(skillConfigId);
                }
            }

            return SkillFunctionHelper.RunFunc(attacker, skillConfigId, param, DamageFuncKeyIndex, skillConfigLevel);
        }

        /// <summary>
        /// 击杀
        /// </summary>
        /// <param name="killer">击杀者</param>
        /// <param name="killed">死亡者</param>
        public static void Kill(Unit killer, Unit killed)
        {
            //红名，pk值，记录被杀仇恨列表，击杀排行榜
            OnDead(killed);
        }

        public static void OnDead(Unit killed)
        {
            if (killed == null || killed.IsDisposed)
            {
                return;
            }

            ReliveComponent reliveComponent = killed.GetComponent<ReliveComponent>();
            if (reliveComponent == null)
            {
                return;
            }
            //已经死亡
            if (!killed.IsAlive())
            {
                return;
            }

            killed.Stop(0);//停止移动
            reliveComponent.Alive = false;
            switch (killed.Type())
            {
                case UnitType.Player:
                    {
                        //被动死亡buff等
                        break;
                    }
                case UnitType.Monster:
                case UnitType.Robot:
                    {
                        TimerComponent timerComponent = killed.Root().GetComponent<TimerComponent>();
                        long now = TimeInfo.Instance.ServerFrameTime();
                        timerComponent.NewOnceTimer(now + 1000, TimerInvokeType.DeadMonsterTimer, killed);
                        break;
                    }
            }
        }
    }
}

