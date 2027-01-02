using ET;
using UnityEngine;

namespace ET.Client
{
    [Event(SceneType.Current)]
    [FriendOf(typeof(Animator2DComponent))]
    [FriendOfAttribute(typeof(ET.Client.AnimatorComponent))]
    public class MoveStart_UnitAnimatorPlay : AEvent<Scene, MoveStart>
    {
        protected override async ETTask Run(Scene scene, MoveStart args)
        {
            Unit unit = args.Unit;
            if (unit == null || unit.IsDisposed)
            {
                await ETTask.CompletedTask;
                return;
            }

            if (unit.BlocksMoveWhileCasting())
            {
                await ETTask.CompletedTask;
                return;
            }

            if (UnitViewAnimatorHelper.Uses3DAnimator(unit))
            {
                // 位移施法（冲锋等）期间仍会有 MoveStart，不与 Rush 等起手抢 Animator。
                if (unit.IsCasting())
                {
                    await ETTask.CompletedTask;
                    return;
                }

                AnimatorComponent animator3D = unit.GetComponent<AnimatorComponent>();
                if (animator3D != null && animator3D.IsReady()
                    && animator3D.Animator.GetCurrentAnimatorStateInfo(0).IsName("Run"))
                {
                    await ETTask.CompletedTask;
                    return;
                }

                UnitViewAnimatorHelper.TryPlayMotion(unit, MotionType.Run, 1f);
                await ETTask.CompletedTask;
                return;
            }

            Animator2DComponent animator = unit.GetComponent<Animator2DComponent>();
            if (animator == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            if (Animator2DComponentSystem.ShouldSuppressLocomotionAnimation(unit, animator, MotionType.Run))
            {
                await ETTask.CompletedTask;
                return;
            }

            animator.SyncFacingFromUnit();
            animator.Play(MotionType.Run, 1f);
            await ETTask.CompletedTask;
        }
    }
}
