namespace ET.Client
{
    /// <summary>SkillConfig.JoystickType，仅客户端 UI 使用。</summary>
    public static class SkillJoystickTypeDefine
    {
        /// <summary>无遥感：点击抬起后按 DisplaySelectType 自动选最近目标并施法。</summary>
        public const int Instant = 1;

        /// <summary>按下显示遥感，抬起后自动选最近目标并施法（方向指示器后续扩展）。</summary>
        public const int Joystick = 2;
    }
}