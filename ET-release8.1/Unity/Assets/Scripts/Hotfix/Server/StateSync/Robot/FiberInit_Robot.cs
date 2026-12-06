namespace ET.Server
{
    /// <summary>
    /// Process=2 压测纤程：Run 3 在此纤程控制台执行，需 MessageSender 跨进程 Call MapManager。
    /// </summary>
    [Invoke((long)SceneType.Robot)]
    [FriendOfAttribute(typeof(ET.ModeContex))]
    public class FiberInit_Robot : AInvokeHandler<FiberInit, ETTask>
    {
        public override async ETTask Handle(FiberInit fiberInit)
        {
            Scene root = fiberInit.Fiber.Root;
            root.AddComponent<MailBoxComponent, MailBoxType>(MailBoxType.UnOrderedMessage);
            root.AddComponent<TimerComponent>();
            root.AddComponent<CoroutineLockComponent>();
            root.AddComponent<ProcessInnerSender>();

            if (Options.Instance.Console == 1)
            {
                root.AddComponent<MessageSender>();
                ConsoleComponent consoleComponent = root.AddComponent<ConsoleComponent>();
                root.AddComponent<RobotCaseComponent>();
                ModeContex modeContex = consoleComponent.AddComponent<ModeContex>();
                modeContex.Mode = ConsoleMode.Robot;
                Log.Console("[Robot] Process=2 Robot 纤程已挂载控制台与 MessageSender（读取 Bin/RobotRun.args）");
            }

            await ETTask.CompletedTask;
        }
    }
}