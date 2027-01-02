namespace ET.Client
{
    /// <summary>SkillConfig.JoystickType，仅客户端 UI 使用。</summary>
    public static class SkillJoystickTypeDefine
    {
        /// <summary>无遥感：点击抬起后按 DisplaySelectType 自动选最近目标并施法。</summary>
        public const int Instant = 1;

        /// <summary>扇形遥感：锁定扇内单体目标。</summary>
        public const int Joystick = 2;

        /// <summary>双圈指示选地面落点（<see cref="SkillConfig.JoystickSelectParam"/>：射程 mm、落点标记圆 mm）。</summary>
        public const int PositionCircle = 3;
    }
}