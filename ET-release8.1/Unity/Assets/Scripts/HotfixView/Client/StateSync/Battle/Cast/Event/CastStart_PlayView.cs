using System;
using Unity.Mathematics;

namespace ET.Client
{
    //技能开始释放逻辑
    [Event(SceneType.Current)]
    [FriendOfAttribute(typeof(ET.Client.Animator2DComponent))]
    public class CastStart_PlayView : AEvent<Scene, CastStart>
    {
        protected override async ETTask Run(Scene scene, CastStart args)
        {
            Unit unit = scene.GetComponent<UnitComponent>().Get(args.CasterId);
            if (unit == null || unit.IsDisposed)
            {
                return;
            }
            //播放动画
            PlayStartAnimation(unit, args);
            TryShowDynamicTimelineHitCount(scene, unit, args);
            await PlayStartEffect(unit, args.CasterConfigId);
            await PlayInputPosStartEffect(scene, unit, args);

            await ETTask.CompletedTask;
        }

        private static async ETTask PlayInputPosStartEffect(Scene scene, Unit unit, CastStart args)
        {
            if (!CastConfigCategory.Instance.Contain(args.CasterConfigId))
            {
                return;
            }

            CastConfig castConfig = CastConfigCategory.Instance.Get(args.CasterConfigId);
            if ((SelectType)castConfig.SelectType != SelectType.Position)
            {
                return;
            }

            int[] startEffects = castConfig.StartEffect;
            if (startEffects == null || startEffects.Length == 0 || startEffects[0] == 0)
            {
                return;
            }

            if (math.lengthsq(args.InputPos) <= 0.001f)
            {
                return;
            }

            float3 pos = args.InputPos;
            pos.y = unit.Position.y;
            await EffectHelper.PlayWorldEffectAsync(scene, startEffects[0], pos);
        }

        private static void TryShowDynamicTimelineHitCount(Scene scene, Unit unit, CastStart args)
        {
            if (!CastConfigCategory.Instance.Contain(args.CasterConfigId))
            {
                return;
            }

            CastConfig castConfig = CastConfigCategory.Instance.Get(args.CasterConfigId);
            BattleHudHelper.TryShowDynamicTimelineRandomHitCount(scene, unit, castConfig, args.RuntimeHitCount);
        }

        private static async ETTask PlayStartEffect(Unit unit, int castConfigId)
        {
            if (!CastConfigCategory.Instance.Contain(castConfigId))
            {
                Log.Error($"CastStart_PlayView CastConfig not found: {castConfigId}");
                return;
            }

            CastConfig castConfig = CastConfigCategory.Instance.Get(castConfigId);
            if ((SelectType)castConfig.SelectType == SelectType.Position)
            {
                return;
            }

            int[] startEffects = castConfig.StartEffect;
            if (startEffects == null || startEffects.Length == 0)
            {
                return;
            }

            MountComponent mountComponent = unit.GetComponent<MountComponent>();
            if (mountComponent == null || mountComponent.IsDisposed)
            {
                return;
            }

            foreach (int effectConfigId in startEffects)
            {
                if (effectConfigId == 0)
                {
                    continue;
                }

                await mountComponent.MountEffect(effectConfigId);
            }
        }

        private static void PlayStartAnimation(Unit unit, CastStart args)
        {
            if (!CastConfigCategory.Instance.Contain(args.CasterConfigId))
            {
                Log.Error($"CastStart_PlayView CastConfig not found: {args.CasterConfigId}");
                return;
            }

            CastConfig castConfig = CastConfigCategory.Instance.Get(args.CasterConfigId);
            int playDurationMs = args.PlayDurationMs > 0 ? args.PlayDurationMs : castConfig.TotalTime;
            if (castConfig.StartAnimation <= 0)
            {
                return;
            }

            if (!Enum.IsDefined(typeof(MotionType), castConfig.StartAnimation))
            {
                Log.Error($"CastStart_PlayView invalid StartAnimation: {castConfig.StartAnimation}, castConfigId={args.CasterConfigId}");
                return;
            }

            MotionType motionType = (MotionType)castConfig.StartAnimation;
            if (motionType == MotionType.None)
            {
                return;
            }

            if (UnitViewAnimatorHelper.Uses3DAnimator(unit))
            {
                UnitViewAnimatorHelper.TryPlayMotionInTime(unit, motionType, playDurationMs);
                return;
            }

            Animator2DComponent animator = unit.GetComponent<Animator2DComponent>();
            if (animator == null || animator.IsDisposed || animator.AnimPlayer == null)
            {
                return;
            }

            if (!animator.HasAnim(motionType))
            {
                if (motionType is MotionType.AttackShield01 or MotionType.AttackShield02 && animator.HasAnim(MotionType.Attack1))
                {
                    motionType = MotionType.Attack1;
                }
                else if (!animator.HasAnim(motionType))
                {
                    Log.Warning(
                        $"CastStart_PlayView HasAnim failed, motionType={motionType}, castConfigId={args.CasterConfigId}, unitId={unit.Id}");
                    return;
                }
            }

            // 立即播放，避免 MoveStart/MoveStop 在同一帧覆盖 MotionType 队列。
            animator.SyncFacingFromUnit();
            float speed = 1f;
            float clipDuration = animator.AnimationTime(motionType);
            if (playDurationMs > 0 && clipDuration > 0f)
            {
                speed = clipDuration / (playDurationMs / 1000f);
                if (speed < 0.01f || speed > 1000f)
                {
                    Log.Error($"motionSpeed数值异常, {speed}, 动作 {motionType} 按原速播放");
                    speed = 1f;
                }
            }

            animator.AnimPlayer.Play((int)motionType, animator.Facing, speed);
        }
    }
}
