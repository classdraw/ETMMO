using Unity.Mathematics;

namespace ET.Server
{
    /// <summary>M2C_Stop.Error 含义（与 <see cref="MoveHelper.SendStop"/> / <see cref="MoveHelper.Stop"/> 一致）。</summary>
    public static class MoveStopError
    {
        public const int MoveFinish = 0;
        /// <summary>施法、客户端主动停等（<see cref="CastHelper"/> / C2M_Stop）。</summary>
        public const int CastOrClientStop = 1;
        public const int SpeedZeroOrForbidMove = 2;
        public const int PathPointsTooFew = 3;
    }

    public static class MoveLogHelper
    {
        public static void LogPathRequest(Unit unit, float3 target)
        {
            if (!StateSyncDebugLog.MoveEnabled)
            {
                return;
            }

            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            StateSyncDebugLog.LogMove($"[Move] 单位 {unit.Id} 寻路目标 ({target.x:F2},{target.y:F2},{target.z:F2})");
        }

        public static void LogStop(Unit unit, int error)
        {
            if (!StateSyncDebugLog.MoveEnabled)
            {
                return;
            }

            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            StateSyncDebugLog.LogMove(
                $"[Move] 单位 {unit.Id} Stop error={error} pos=({unit.Position.x:F2},{unit.Position.y:F2},{unit.Position.z:F2})");
        }

        public static void LogForbidMove(Unit unit)
        {
            if (!StateSyncDebugLog.MoveEnabled)
            {
                return;
            }

            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            StateSyncDebugLog.LogMove($"[Move] 单位 {unit.Id} 移动被禁止（ForbidMove）");
        }

        public static void LogMoveRejected(Unit unit, int error)
        {
            if (!StateSyncDebugLog.MoveEnabled)
            {
                return;
            }

            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            StateSyncDebugLog.LogMove($"[Move] 单位 {unit.Id} 移动被拒绝，Error={error}");
        }
    }
}