using System;
using System.IO;

namespace ET
{
    /// <summary>编辑器写入 <see cref="PendingArgsFileName"/>，Process=2 启动后自动刷机器人。</summary>
    public static class RobotConsoleParamHelper
    {
        public const string PendingArgsFileName = "RobotRun.args";

        /// <summary>读取并删除 Bin 目录下待执行的逗号参数行。</summary>
        public static bool TryConsumePendingArgs(out string commaOrRunLine)
        {
            commaOrRunLine = null;
            string path = Path.Combine(AppContext.BaseDirectory, PendingArgsFileName);
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                commaOrRunLine = File.ReadAllText(path).Trim();
                File.Delete(path);
            }
            catch (Exception e)
            {
                Log.Warning($"[Robot] 读取 {PendingArgsFileName} 失败: {e.Message}");
                return false;
            }

            return !string.IsNullOrWhiteSpace(commaOrRunLine);
        }

        /// <summary>已是 <c>Run ...</c> 则原样返回；否则解析 <c>3,数量,地图Id,x,y,z</c>。</summary>
        public static bool TryToRunCommandLine(string commaOrRunLine, out string runLine)
        {
            runLine = null;
            if (string.IsNullOrWhiteSpace(commaOrRunLine))
            {
                return false;
            }

            string text = commaOrRunLine.Trim();
            if (text.StartsWith("Run "))
            {
                runLine = text;
                return true;
            }

            string[] parts = text.Split(',');
            if (parts.Length != 6)
            {
                return false;
            }

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = parts[i].Trim();
            }

            if (parts[0] != "3")
            {
                return false;
            }

            runLine = $"Run {parts[0]} {parts[1]} {parts[2]} {parts[3]} {parts[4]} {parts[5]}";
            return true;
        }
    }
}