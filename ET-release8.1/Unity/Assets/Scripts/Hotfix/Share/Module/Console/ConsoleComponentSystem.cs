using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ET
{
    [EntitySystemOf(typeof(ConsoleComponent))]
    [FriendOf(typeof(ConsoleComponent))]
    [FriendOf(typeof(ModeContex))]
    public static partial class ConsoleComponentSystem
    {
        [EntitySystem]
        private static void Awake(this ConsoleComponent self)
        {
            if (Options.Instance.Process != 2)
            {
                self.Start().Coroutine();
            }

            if (Options.Instance.Process == 2 && RobotConsoleParamHelper.TryConsumePendingArgs(out string pending))
            {
                self.RunBootstrapRobotCommand(pending).Coroutine();
            }
        }

        private static async ETTask RunBootstrapRobotCommand(this ConsoleComponent self, string robotRunArg)
        {
            if (!RobotConsoleParamHelper.TryToRunCommandLine(robotRunArg, out string line))
            {
                Log.Console($"[Robot] 参数格式错误（须 3,数量,地图Id,x,y,z）: {robotRunArg}");
                return;
            }

            // 等待 Process=1 游戏服 MapManager/NetInner 就绪
            await Task.Delay(8000);
            if (!ConsoleDispatcher.Instance.TryGet(ConsoleMode.Robot, out IConsoleHandler robotHandler))
            {
                Log.Console($"[Robot] 自动执行失败，未注册 Robot 控制台: {line}");
                return;
            }

            ModeContex modeContex = self.EnsureModeContex(ConsoleMode.Robot);
            Log.Console($"[Robot] 自动执行: {line}");
            await robotHandler.Run(self.Fiber(), modeContex, line);
        }

        
        private static async ETTask Start(this ConsoleComponent self)
        {
            self.CancellationTokenSource = new CancellationTokenSource();

            while (true)
            {
                try
                {
                    ModeContex modeContex = self.GetComponent<ModeContex>();
                    string line = await Task.Factory.StartNew(() =>
                    {
                        Console.Write($"{modeContex?.Mode ?? ""}> ");
                        Console.Out.Flush();
                        return Console.In.ReadLine();
                    }, self.CancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                    
                    line = line.Trim();
                    // ReadLine 阻塞期间可能已添加 ModeContex（如 Process=2 初始化），必须重新取
                    modeContex = self.GetComponent<ModeContex>();

                    switch (line)
                    {
                        case "":
                            break;
                        case "exit":
                            self.RemoveComponent<ModeContex>();
                            break;
                        default:
                        {
                            string[] lines = line.Split(" ");
                            string mode = modeContex == null? lines[0] : modeContex.Mode;

                            if (modeContex == null && line.StartsWith("Run 3 "))
                            {
                                if (ConsoleDispatcher.Instance.TryGet(ConsoleMode.Robot, out IConsoleHandler robotHandler))
                                {
                                    modeContex = self.EnsureModeContex(ConsoleMode.Robot);
                                    mode = ConsoleMode.Robot;
                                    await robotHandler.Run(self.Fiber(), modeContex, line);
                                    break;
                                }
                            }

                            if (!ConsoleDispatcher.Instance.TryGet(mode, out IConsoleHandler iConsoleHandler))
                            {
                                if (modeContex == null && mode == "Run")
                                {
                                    Log.Console("机器人: Run 3 <数量> <地图Id> [x y z]  例: Run 3 1 10001 76 0 -51");
                                }
                                else
                                {
                                    Log.Console($"未知控制台命令: {mode}，可用模式例如: Robot");
                                }
                                break;
                            }
                            modeContex = self.EnsureModeContex(mode);
                            await iConsoleHandler.Run(self.Fiber(), modeContex, line);
                            break;
                        }
                    }


                }
                catch (Exception e)
                {
                    Log.Console(e.ToString());
                }
            }
        }

        private static ModeContex EnsureModeContex(this ConsoleComponent self, string mode)
        {
            ModeContex modeContex = self.GetComponent<ModeContex>();
            if (modeContex == null)
            {
                modeContex = self.AddComponent<ModeContex>();
            }

            modeContex.Mode = mode;
            return modeContex;
        }
    }
}