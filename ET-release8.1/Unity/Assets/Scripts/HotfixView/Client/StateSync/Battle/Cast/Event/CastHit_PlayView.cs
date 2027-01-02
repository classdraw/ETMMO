using System;
using Unity.Mathematics;

namespace ET.Client
{
    //技能命中逻辑
    [Event(SceneType.Current)]
    [FriendOf(typeof(ClientCastComponent))]
    [FriendOf(typeof(ClientCast))]
    [FriendOfAttribute(typeof(ET.Client.Animator2DComponent))]
    public class CastHit_PlayView : AEvent<Scene, CastHit>
    {
        protected override async ETTask Run(Scene scene, CastHit args)
        {
            UnitComponent unitComponent = scene.GetComponent<UnitComponent>();
            Unit caster = unitComponent.Get(args.CasterId);
            if (caster == null || caster.IsDisposed)
            {
                return;
            }

            ClientCastComponent clientCastComponent = caster.GetComponent<ClientCastComponent>();
            if (clientCastComponent == null || clientCastComponent.IsDisposed)
            {
                return;
            }

            if (!TryGetCastConfig(args, clientCastComponent, out CastConfig castConfig))
            {
                return;
            }

            ClientCast clientCast = clientCastComponent.Get(args.CastId);
            int runtimeHitCount = args.RuntimeHitCount;
            if (clientCast != null && !clientCast.IsDisposed)
            {
                runtimeHitCount = clientCast.RuntimeHitCount;
            }
            else if (runtimeHitCount == 0
                     && clientCastComponent.FinishedCastViewSnapshots.TryGetValue(args.CastId,
                         out ClientCastViewSnapshot snapshot))
            {
                runtimeHitCount = snapshot.RuntimeHitCount;
            }

            if (args.IsSelf)
            {
                PlayHitAnimation(castConfig, true, caster);
                await PlayHitEffect(castConfig, runtimeHitCount, true, args.HitIndex, caster);
            }
            else if (args.TargetId == 0 && (SelectType)castConfig.SelectType == SelectType.Position)
            {
                int effectId = ResolveHitEffectId(castConfig, runtimeHitCount, false, args.HitIndex);
                float3 inputPos = clientCast != null && !clientCast.IsDisposed ? clientCast.InputPos : args.InputPos;
                if (effectId != 0 && math.lengthsq(inputPos) > 0.001f)
                {
                    float3 pos = inputPos;
                    pos.y = caster.Position.y;
                    await EffectHelper.PlayWorldEffectAsync(scene, effectId, pos);
                }

                PlayHitAnimation(castConfig, false, caster);
            }
            else
            {
                Unit target = unitComponent.Get(args.TargetId);
                if (target == null || target.IsDisposed)
                {
                    return;
                }

                if ((SelectType)castConfig.SelectType == SelectType.Position)
                {
                    return;
                }

                PlayHitAnimation(castConfig, false, target);
                await PlayHitEffect(castConfig, runtimeHitCount, false, args.HitIndex, target);
            }
        }

        private static bool TryGetCastConfig(CastHit args, ClientCastComponent clientCastComponent, out CastConfig castConfig)
        {
            castConfig = null;
            int configId = args.CastConfigId;
            if (configId <= 0 && clientCastComponent != null)
            {
                ClientCast clientCast = clientCastComponent.Get(args.CastId);
                if (clientCast != null && !clientCast.IsDisposed && clientCast.ConfigId > 0)
                {
                    configId = clientCast.ConfigId;
                }
                else if (clientCastComponent.FinishedCastViewSnapshots.TryGetValue(args.CastId,
                             out ClientCastViewSnapshot snapshot))
                {
                    configId = snapshot.ConfigId;
                }
            }

            if (configId <= 0 || !CastConfigCategory.Instance.Contain(configId))
            {
                return false;
            }

            castConfig = CastConfigCategory.Instance.Get(configId);
            return true;
        }

        private static void PlayHitAnimation(CastConfig castConfig, bool isSelf, Unit unit)
        {
            int animation = isSelf ? castConfig.SelfHitAnimation : castConfig.HitAnimation;
            bool useDefaultHit = animation <= 0;
            MotionType motionType;
            if (useDefaultHit)
            {
                // 自己受击仍看配置；目标没配时默认 Hit，怪物控制器里有这个状态。
                if (isSelf)
                {
                    return;
                }

                motionType = MotionType.Hit;
            }
            else if (!Enum.IsDefined(typeof(MotionType), animation))
            {
                Log.Error($"CastHit_PlayView invalid hit animation: {animation}, castConfigId={castConfig.Id}");
                return;
            }
            else
            {
                motionType = (MotionType)animation;
                if (motionType == MotionType.None)
                {
                    return;
                }
            }

            if (UnitViewAnimatorHelper.Uses3DAnimator(unit))
            {
                AnimatorComponent animator3D = unit.GetComponent<AnimatorComponent>();
                if (animator3D == null || !animator3D.TryGetClipLength(motionType, out _))
                {
                    if (!useDefaultHit)
                    {
                        Log.Warning($"CastHit_PlayView 找不到受击动作 {motionType}, unitId={unit.Id}, castConfigId={castConfig.Id}");
                    }

                    return;
                }

                UnitViewAnimatorHelper.TryPlayMotionInTime(unit, motionType, UnitViewAnimatorHelper.HitPlayDurationMs);
                return;
            }

            Animator2DComponent animator = unit.GetComponent<Animator2DComponent>();
            if (animator == null || animator.IsDisposed || animator.AnimPlayer == null)
            {
                return;
            }

            if (animator.AnimationTime(motionType) <= 0f)
            {
                if (!useDefaultHit)
                {
                    Log.Warning($"CastHit_PlayView 找不到2D受击动作 {motionType}, unitId={unit.Id}, castConfigId={castConfig.Id}");
                }

                return;
            }

            animator.PlayInTime(motionType, UnitViewAnimatorHelper.HitPlayDurationMs / 1000f);
        }

        private static async ETTask PlayHitEffect(CastConfig castConfig, int runtimeHitCount, bool isSelf, int hitIndex, Unit effectUnit)
        {
            int effectConfigId = ResolveHitEffectId(castConfig, runtimeHitCount, isSelf, hitIndex);
            if (effectConfigId == 0)
            {
                return;
            }

            MountComponent mountComponent = effectUnit.GetComponent<MountComponent>();
            if (mountComponent == null || mountComponent.IsDisposed)
            {
                return;
            }

            await mountComponent.MountEffect(effectConfigId);
        }

        private static int ResolveHitEffectId(CastConfig castConfig, int runtimeHitCount, bool isSelf, int hitIndex)
        {
            if (isSelf)
            {
                int[] selfEffects = castConfig.SelfHitEffect;
                if (selfEffects == null || hitIndex < 0 || hitIndex >= selfEffects.Length)
                {
                    return 0;
                }

                return selfEffects[hitIndex];
            }

            if (runtimeHitCount > 0 && CastDynamicTimelineHelper.IsRandomTimeline(castConfig))
            {
                if (hitIndex < 0 || hitIndex >= runtimeHitCount)
                {
                    return 0;
                }

                return CastDynamicTimelineHelper.GetRandomHitEffectId(castConfig);
            }

            int[] effectIds = castConfig.HitEffect;
            if (effectIds == null || hitIndex < 0 || hitIndex >= effectIds.Length)
            {
                return 0;
            }

            return effectIds[hitIndex];
        }
    }
}
