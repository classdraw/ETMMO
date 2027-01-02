using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(Actions))]
    [FriendOf(typeof(Cast))]
    [FriendOf(typeof(Buff))]
    [FriendOf(typeof(BulletComponent))]
    public static class ActionsHelper
    {
        public static IActions GetIActions(Scene scene, int actionsType)
        {
            ActionsDispatcherComponent actionsDispatcherComponent = scene.GetComponent<ActionsDispatcherComponent>();
            if (actionsDispatcherComponent == null)
            {
                return null;
            }

            return actionsDispatcherComponent.Get(actionsType);
        }

        public static Actions CreateActions(this ActionsTempComponent self, int configId)
        {
            return self.AddChild<Actions, int>(configId);
        }

        public static Actions CreateActions(this BulletComponent bulletComponent, int configId, Unit target, Unit caster,
            ActionsRunType actionsRunType, bool autoRun = true, bool autoDispose = true)
        {
            Actions actions = bulletComponent.GetComponent<ActionsTempComponent>().CreateActions(configId);
            actions.Caster = caster;
            actions.Owner = target;
            RunActions(bulletComponent.Root(), actions, actionsRunType, autoRun, autoDispose);
            if (actions.IsDisposed)
            {
                return null;
            }

            return actions;
        }

        public static Actions CreateActions(this Cast cast, int configId, Unit owner, ActionsRunType actionsRunType, bool castSelfHit = false,
            bool autoRun = true, bool autoDispose = true)
        {
            Actions actions = cast.GetComponent<ActionsTempComponent>().CreateActions(configId);
            actions.Caster = cast.Caster;
            actions.Owner = owner;
            actions.CastSelfHit = castSelfHit;
            RunActions(cast.Root(), actions, actionsRunType, autoRun, autoDispose);
            if (actions.IsDisposed)
            {
                return null;
            }

            return actions;
        }

        public static Actions CreateActions(this Buff buff, int configId, ActionsRunType actionsRunType, bool autoRun = true,
            bool autoDispose = true)
        {
            Actions actions = buff.GetComponent<ActionsTempComponent>().CreateActions(configId);
            actions.Owner = buff.Owner;
            if (buff.AddUnitId > 0)
            {
                actions.Caster = buff.Scene().GetComponent<UnitComponent>().Get(buff.AddUnitId);
            }
            
            RunActions(buff.Root(), actions, actionsRunType, autoRun, autoDispose);
            if (actions.IsDisposed)
            {
                return null;
            }

            return actions;
        }

        public static void RunActions(Scene scene, Actions actions, ActionsRunType actionsRunType, bool autoRun = true, bool autoDispose = true)
        {
            if (!autoRun)
            {
                return;
            }

            if (autoDispose)
            {
                using (actions)
                {
                    RunActionsInner(scene, actions, actionsRunType);
                }
            }
            else
            {
                RunActionsInner(scene, actions, actionsRunType);
            }
        }

        public static void RunActionsInner(Scene scene, Actions actions, ActionsRunType actionsRunType)
        {
            IActions iActions = GetIActions(scene, actions.Config.Type);
            if (iActions == null)
            {
                Log.Error($"Actions not found: {actions.ConfigId}");
                return;
            }

            iActions.Run(actions, actionsRunType);
        }

        public static void CollectActionTargets(this Actions actions, ActionsRunType actionsRunType, List<Unit> output)
        {
            output.Clear();
            UnitComponent unitComponent = actions.Scene()?.GetComponent<UnitComponent>();
            if (unitComponent == null)
            {
                return;
            }

            switch (actionsRunType)
            {
                case ActionsRunType.CastHit:
                {
                    if (TryCollectHitFlyTargets(actions, actionsRunType, output))
                    {
                        break;
                    }

                    Cast cast = actions.CastSelf;
                    if (cast == null)
                    {
                        break;
                    }

                    if (actions.CastSelfHit)
                    {
                        TryAddCollectedUnit(output, actions.Caster);
                    }
                    else
                    {
                        foreach (long targetId in cast.Targets)
                        {
                            TryAddCollectedUnit(output, unitComponent.Get(targetId));
                        }
                    }

                    break;
                }
                case ActionsRunType.BuffAdd:
                case ActionsRunType.BuffRemove:
                case ActionsRunType.BuffTick:
                {
                    if (TryCollectHitFlyTargets(actions, actionsRunType, output))
                    {
                        break;
                    }

                    TryAddCollectedUnit(output, actions.Owner);
                    break;
                }
                case ActionsRunType.BulletAwake:
                case ActionsRunType.BulletDestroy:
                case ActionsRunType.BulletTick:
                {
                    BulletComponent bulletComponent = actions.BulletSelf;
                    if (bulletComponent == null)
                    {
                        break;
                    }

                    foreach (long targetId in bulletComponent.Targets)
                    {
                        TryAddCollectedUnit(output, unitComponent.Get(targetId));
                    }

                    break;
                }
            }

            FilterCollectedTargets(actions, output);
        }

        private static void TryAddCollectedUnit(List<Unit> output, Unit unit)
        {
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            output.Add(unit);
        }

        /// <summary>
        /// 收集完成后统一过滤：击飞/吸引用 <see cref="ReliveHelper.IsBattleSelect"/>，其余 Action 用 <see cref="UnitSystem.IsBattleUnit"/>。
        /// </summary>
        private static void FilterCollectedTargets(Actions actions, List<Unit> output)
        {
            bool useBattleSelect = actions.Config.Type == ActionsType.HitFlyTarget
                || actions.Config.Type == ActionsType.Attract;

            for (int i = output.Count - 1; i >= 0; i--)
            {
                Unit unit = output[i];
                if (unit == null || unit.IsDisposed)
                {
                    output.RemoveAt(i);
                    continue;
                }

                bool valid = useBattleSelect ? unit.IsBattleSelect() : unit.IsBattleUnit();
                if (!valid)
                {
                    output.RemoveAt(i);
                }
            }
        }

        private static bool TryCollectHitFlyTargets(Actions actions, ActionsRunType actionsRunType, List<Unit> output)
        {
            if (actions.Config.Type != ActionsType.HitFlyTarget)
            {
                return false;
            }

            if (actionsRunType != ActionsRunType.CastHit && actionsRunType != ActionsRunType.BuffTick)
            {
                return false;
            }

            Unit center = actionsRunType == ActionsRunType.CastHit ? actions.Caster : actions.Owner;
            if (center == null || center.IsDisposed)
            {
                return true;
            }

            ActionsConfig config = actions.Config;
            if (config.ActionsParam == null || config.ActionsParam.Length < 1)
            {
                return true;
            }

            float range = config.ActionsParam[0] / 1000f;
            float rangeSq = range * range;
            CollectBeSeeUnitsInRange(center, rangeSq, output);
            return true;
        }

        private static void CollectBeSeeUnitsInRange(Unit center, float rangeSq, List<Unit> output)
        {
            Dictionary<long, EntityRef<AOIEntity>> beSeeUnits = center.GetBeSeeUnits();
            if (beSeeUnits == null || beSeeUnits.Count == 0)
            {
                return;
            }

            float3 casterPos = center.Position;
            foreach (AOIEntity aoiEntity in beSeeUnits.Values)
            {
                if (aoiEntity == null || aoiEntity.IsDisposed)
                {
                    continue;
                }

                Unit unit = aoiEntity.GetParent<Unit>();
                if (unit == null || unit.IsDisposed || unit.Id == center.Id)
                {
                    continue;
                }

                if (math.lengthsq(unit.Position - casterPos) > rangeSq)
                {
                    continue;
                }

                TryAddCollectedUnit(output, unit);
            }
        }

        /// <summary>以施法者为中心、按阵营筛选，收集范围内战斗单位（MoveToTarget 步进蹭伤等）。</summary>
        public static void CollectUnitsInRangeByCamp(Unit center, float rangeMm, SelectCampType camp, List<Unit> output)
        {
            if (center == null || center.IsDisposed || output == null)
            {
                return;
            }

            float rangeSq = (rangeMm / 1000f) * (rangeMm / 1000f);
            using (ListComponent<Unit> inRange = ListComponent<Unit>.Create())
            {
                CollectBeSeeUnitsInRange(center, rangeSq, inRange);
                foreach (Unit unit in inRange)
                {
                    if (unit == null || unit.IsDisposed || !unit.IsBattleUnit())
                    {
                        continue;
                    }

                    bool match = camp switch
                    {
                        SelectCampType.Ally => CampHelper.IsAlly(center, unit),
                        SelectCampType.Hostile => CampHelper.IsHostile(center, unit),
                        _ => false,
                    };
                    if (match)
                    {
                        TryAddCollectedUnit(output, unit);
                    }
                }
            }
        }

        /// <summary>对单个目标执行 Cast 下某 Damage Action（临时改写 Targets，避免污染落点选敌）。</summary>
        public static void RunCastDamageOnUnit(Cast cast, int damageActionId, Unit caster, Unit target)
        {
            if (cast == null || cast.IsDisposed || caster == null || target == null || target.IsDisposed || damageActionId == 0)
            {
                return;
            }

            using (ListComponent<long> savedTargets = ListComponent<long>.Create())
            {
                savedTargets.AddRange(cast.Targets);
                cast.Targets.Clear();
                cast.Targets.Add(target.Id);
                cast.CreateActions(damageActionId, caster, ActionsRunType.CastHit, false);
                cast.Targets.Clear();
                cast.Targets.AddRange(savedTargets);
            }
        }
    }
}
