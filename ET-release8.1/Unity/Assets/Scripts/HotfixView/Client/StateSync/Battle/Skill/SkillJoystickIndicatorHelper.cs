using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 技能遥感指示器对外入口；UI / 输入层仅依赖本类，不直接访问指示器 Component。
    /// </summary>
    public static class SkillJoystickIndicatorHelper
    {
        public static bool IsSupported(Scene currentScene, int skillConfigId)
        {
            if (currentScene == null || skillConfigId <= 0 || !SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return false;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            return SkillJoystickSelectHelper.TryGetJoystickFanParam(skillConfig, out _, out _)
                || SkillJoystickSelectHelper.TryGetJoystickPositionCircleParam(skillConfig, out _, out _, out _);
        }

        public static async ETTask BeginAsync(Scene currentScene, int skillConfigId)
        {
            SkillJoystickIndicatorComponent component = GetComponentOrNull(currentScene);
            if (component == null)
            {
                return;
            }

            await component.BeginAsync(skillConfigId);
        }

        public static void UpdateJoystick(Scene currentScene, Vector2 joystickValue)
        {
            SkillJoystickIndicatorComponent component = GetComponentOrNull(currentScene);
            component?.UpdateJoystick(joystickValue);
        }

        /// <summary>结束预览并回收特效，返回本次锁定的目标 Id（无则 0）。</summary>
        public static long EndAndGetTargetId(Scene currentScene)
        {
            SkillJoystickIndicatorComponent component = GetComponentOrNull(currentScene);
            if (component == null)
            {
                return 0;
            }

            return component.EndAndGetTargetId();
        }

        public static void Cancel(Scene currentScene)
        {
            SkillJoystickIndicatorComponent component = GetComponentOrNull(currentScene);
            component?.Cancel();
        }

        public static bool EndAndTryGetInputPosition(Scene currentScene, out float3 inputPos)
        {
            inputPos = default;
            SkillJoystickIndicatorComponent component = GetComponentOrNull(currentScene);
            if (component == null)
            {
                return false;
            }

            return component.EndAndTryGetInputPosition(out inputPos);
        }

        private static SkillJoystickIndicatorComponent GetComponentOrNull(Scene currentScene)
        {
            return currentScene?.GetComponent<SkillJoystickIndicatorComponent>();
        }
    }
}