using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Server
{
    public static partial class MoveHelper
    {
        /// <summary>
        /// snapNavMesh 为 true 时：Nav 射线截断遇障 + 贴最近可走点。
        /// </summary>
        public static float3 ResolveSnapNavMeshDestination(this Unit unit, float3 straightDestination, bool snapNavMesh)
        {
            if (!snapNavMesh)
            {
                return straightDestination;
            }

            PathfindingComponent pathfinding = unit.GetComponent<PathfindingComponent>();
            if (pathfinding == null)
            {
                return straightDestination;
            }

            pathfinding.TryClampDestinationByNavRaycast(unit.Position, straightDestination, out float3 clamped);
            return pathfinding.RecastFindNearestPoint(clamped);
        }

        /// <summary>
        /// 技能位移：有 Path 则寻路移动，否则 ActionStepSetPosition。
        /// </summary>
        public static void ActionDisplacementMove(this Unit unit, float3 destination, bool snapNavMesh)
        {
            destination = unit.ResolveSnapNavMeshDestination(destination, snapNavMesh);
            if (unit.GetComponent<PathfindingComponent>() != null)
            {
                unit.FindPathMoveToAsync(destination).Coroutine();
                return;
            }

            unit.ActionStepSetPosition(destination, snapNavMesh);
        }

        // 可以多次调用，多次调用的话会取消上一次的协程
        public static async ETTask FindPathMoveToAsync(this Unit unit, float3 target)
        {
            if (unit.IsForbidMove())
            {
                MoveComponent move = unit.GetComponent<MoveComponent>();
                if (move != null && !move.IsArrived())
                {
                    unit.Stop(2);
                }

                return;
            }

            PathfindingComponent pathfindingComponent = unit.GetComponent<PathfindingComponent>();
            if (pathfindingComponent == null)
            {
                unit.ActionStepSetPosition(target, true);
                return;
            }

            MoveComponent moveComponent = unit.GetComponent<MoveComponent>();
            if (moveComponent == null)
            {
                unit.ActionStepSetPosition(target, true);
                return;
            }

            float speed = unit.GetComponent<NumericComponent>().GetAsFloat(NumericType.Speed);
            if (speed < 0.01)
            {
                unit.SendStop(MoveStopError.SpeedZeroOrForbidMove);
                return;
            }

            M2C_PathfindingResult m2CPathfindingResult = M2C_PathfindingResult.Create();
            pathfindingComponent.Find(unit.Position, target, m2CPathfindingResult.Points);

            if (m2CPathfindingResult.Points.Count < 2)
            {
                unit.SendStop(MoveStopError.PathPointsTooFew);
                return;
            }
                
            // 广播寻路路径
            m2CPathfindingResult.Id = unit.Id;
            MapMessageHelper.Broadcast(unit, m2CPathfindingResult);

            bool ret = await moveComponent.MoveToAsync(m2CPathfindingResult.Points, speed);
            if (ret) // 如果返回false，说明被其它移动取消了，这时候不需要通知客户端stop
            {
                unit.SendStop(MoveStopError.MoveFinish);
            }
        }

        public static void Stop(this Unit unit, int error)
        {
            unit.GetComponent<MoveComponent>().Stop(error == 0);
            unit.SendStop(error);
        }

        // error: 0表示协程走完正常停止
        public static void SendStop(this Unit unit, int error)
        {
            MoveLogHelper.LogStop(unit, error);
            M2C_Stop m2CStop = M2C_Stop.Create();
            m2CStop.Error = error;
            m2CStop.Id = unit.Id;
            m2CStop.Position = unit.Position;
            m2CStop.Rotation = unit.Rotation;
            
            MapMessageHelper.Broadcast(unit, m2CStop);
        }
    }
}
