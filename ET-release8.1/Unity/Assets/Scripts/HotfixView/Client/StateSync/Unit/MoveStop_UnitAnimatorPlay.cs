using ET;

namespace ET.Client
{
    [Event(SceneType.Current)]
    [FriendOf(typeof(Animator2DComponent))]
    public class MoveStop_UnitAnimatorPlay : AEvent<Scene, MoveStop>
    {
        protected override async ETTask Run(Scene scene, MoveStop args)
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
                if (unit.IsCasting())
                {
                    await ETTask.CompletedTask;
                    return;
                }

                UnitViewAnimatorHelper.TryPlayMotion(unit, MotionType.Idle, 1f);
                await ETTask.CompletedTask;
                return;
            }

            Animator2DComponent animator = unit.GetComponent<Animator2DComponent>();
            if (animator == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            if (Animator2DComponentSystem.ShouldSuppressLocomotionAnimation(unit, animator, MotionType.Idle))
            {
                await ETTask.CompletedTask;
                return;
            }

            animator.Play(MotionType.Idle, 1f);
            await ETTask.CompletedTask;
        }
    }
}
