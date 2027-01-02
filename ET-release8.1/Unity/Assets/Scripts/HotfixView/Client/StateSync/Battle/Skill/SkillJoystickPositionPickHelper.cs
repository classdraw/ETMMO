using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    [FriendOfAttribute(typeof(ET.Client.CameraPlayComponent))]    /// <summary>
                                                                  /// 遥感选落点（仅 HotfixView，可引用 UnityEngine）。逻辑层见 <see cref="SkillJoystickSelectHelper.TryGetJoystickPositionCircleParam"/>。
                                                                  /// </summary>
    public static class SkillJoystickPositionPickHelper
    {
        private const float MinPickDirectionSqr = 0.0225f;

        public static bool TryComputeInputPosition(Scene scene, Unit caster, Vector2 joystickValue, int rangeMm, out float3 inputPos)
        {
            inputPos = default;
            if (caster == null || caster.IsDisposed || rangeMm <= 0)
            {
                return false;
            }

            if (joystickValue.sqrMagnitude < MinPickDirectionSqr)
            {
                return false;
            }

            float maxRangeM = rangeMm / 1000f;
            Vector3 worldDir = ResolveJoystickWorldDirectionVec3(scene, joystickValue, caster);
            if (worldDir.sqrMagnitude < MinPickDirectionSqr)
            {
                return false;
            }

            float stick01 = math.clamp(math.length(joystickValue), 0f, 1f);
            worldDir.Normalize();
            Vector3 offset = worldDir * (stick01 * maxRangeM);
            inputPos = caster.Position + new float3(offset.x, 0f, offset.z);
            inputPos.y = caster.Position.y;
            return true;
        }

        private static Vector3 ResolveJoystickWorldDirectionVec3(Scene scene, Vector2 value, Unit player)
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            Camera camera = GetPlayCamera(scene?.Root());
            if (camera != null)
            {
                forward = camera.transform.forward;
                right = camera.transform.right;
                forward.y = 0f;
                right.y = 0f;
            }

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }
            else
            {
                forward.Normalize();
            }

            if (right.sqrMagnitude < 0.0001f)
            {
                right = Vector3.right;
            }
            else
            {
                right.Normalize();
            }

            Vector3 move = right * value.x + forward * value.y;
            if (move.sqrMagnitude > 0.01f)
            {
                return move;
            }

            if (player == null || player.IsDisposed)
            {
                return Vector3.zero;
            }

            float3 unitForward = player.Forward;
            unitForward.y = 0;
            if (math.lengthsq(unitForward) <= 0.001f)
            {
                return Vector3.zero;
            }

            unitForward = math.normalize(unitForward);
            return new Vector3(unitForward.x, 0f, unitForward.z);
        }

        private static Camera GetPlayCamera(Scene root)
        {
            CameraPlayComponent cameraPlay = root?.GetComponent<CameraPlayComponent>();
            if (cameraPlay?.MainCameraObj != null)
            {
                Camera playCamera = cameraPlay.MainCameraObj.GetComponent<Camera>();
                if (playCamera != null)
                {
                    return playCamera;
                }
            }

            return Camera.main;
        }
    }
}