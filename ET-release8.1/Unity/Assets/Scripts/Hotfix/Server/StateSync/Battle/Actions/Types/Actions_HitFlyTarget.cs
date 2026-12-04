using Unity.Mathematics;

namespace ET.Server
{
    [Actions(ActionsType.HitFlyTarget)]
    [FriendOf(typeof(Actions))]
    [FriendOf(typeof(Cast))]
    [FriendOf(typeof(Buff))]
    public class Actions_HitFlyTarget : IActions
    {
        public void Run(Actions actions, ActionsRunType actionsRunType)
        {
            if (actionsRunType != ActionsRunType.CastHit && actionsRunType != ActionsRunType.BuffTick)
            {
                return;
            }

            if (!TryGetBuffContext(actions, actionsRunType, out long addUnitId, out int addCastConfigId, out int skillLevel))
            {
                return;
            }

            Unit caster = actionsRunType == ActionsRunType.CastHit ? actions.Caster : actions.Owner;
            if (caster == null || caster.IsDisposed || !caster.IsBattleUnit())
            {
                return;
            }

            ActionsConfig config = actions.Config;
            if (config.ActionsParam == null || config.ActionsParam.Length < 2)
            {
                Log.Error($"Actions_HitFlyTarget ActionsParam invalid: configId={config.Id}");
                return;
            }

            float dir = config.ActionsParam[1] / 1000f;
            int buffId = config.ActionsParam.Length > 2 ? config.ActionsParam[2] : 0;
            bool snapNavMesh = config.ActionsParam.Length >= 4
                && (MoveToTargetNavSnap)config.ActionsParam[3] == MoveToTargetNavSnap.SnapNavMesh;

            float3 forwardDir = caster.Forward;
            forwardDir.y = 0;
            if (math.lengthsq(forwardDir) <= 0.001f)
            {
                return;
            }

            forwardDir = math.normalize(forwardDir);

            using (ListComponent<Unit> targets = ListComponent<Unit>.Create())
            {
                actions.CollectActionTargets(actionsRunType, targets);
                foreach (Unit target in targets)
                {
                    ApplyHitFly(target, forwardDir, dir, buffId, addUnitId, addCastConfigId, skillLevel, snapNavMesh);
                }
            }
        }

        private static bool TryGetBuffContext(Actions actions, ActionsRunType actionsRunType, out long addUnitId, out int addCastConfigId,
            out int skillLevel)
        {
            addUnitId = 0;
            addCastConfigId = 0;
            skillLevel = 0;

            if (actionsRunType == ActionsRunType.BuffTick)
            {
                Buff buff = actions.BuffSelf;
                if (buff == null)
                {
                    return false;
                }

                addUnitId = buff.AddUnitId;
                addCastConfigId = buff.AddCastConfigId;
                skillLevel = buff.SkillLevel;
                if (skillLevel < SkillStatusComponentSystem.DefaultSkillLevel)
                {
                    skillLevel = SkillStatusComponentSystem.DefaultSkillLevel;
                }

                return true;
            }

            Cast cast = actions.CastSelf;
            if (cast == null)
            {
                return false;
            }

            Unit caster = cast.Caster;
            if (caster != null && !caster.IsDisposed)
            {
                addUnitId = caster.Id;
            }

            addCastConfigId = cast.ConfigId;
            if (cast.SkillConfigId <= 0)
            {
                return false;
            }

            SkillStatusComponent skillStatus = caster?.GetComponent<SkillStatusComponent>();
            skillLevel = skillStatus?.GetSkillLevel(cast.SkillConfigId) ?? 0;
            if (skillLevel < SkillStatusComponentSystem.DefaultSkillLevel)
            {
                skillLevel = SkillStatusComponentSystem.DefaultSkillLevel;
            }

            return true;
        }

        private static void ApplyHitFly(Unit unit, float3 forwardDir, float dir, int buffId, long addUnitId, int addCastConfigId, int skillLevel,
            bool snapNavMesh)
        {
            float3 unitPos = unit.Position;
            float3 newPos = unitPos + forwardDir * dir;
            newPos.y = unitPos.y;
            unit.ActionDisplacementMove(newPos, snapNavMesh);

            if (buffId != 0)
            {
                unit.GetComponent<BuffComponent>()?.CreateAndAdd(buffId, addUnitId, addCastConfigId, skillLevel);
            }
        }
    }
}
