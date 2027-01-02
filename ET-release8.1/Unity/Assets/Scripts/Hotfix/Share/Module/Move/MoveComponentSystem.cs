using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace ET
{
    [EntitySystemOf(typeof(MoveComponent))]
    [FriendOf(typeof(MoveComponent))]
    public static partial class MoveComponentSystem
    {
        [Invoke(TimerInvokeType.MoveTimer)]
        public class MoveTimer: ATimer<MoveComponent>
        {
            protected override void Run(MoveComponent self)
            {
                try
                {
                    self.MoveForward(true);
                }
                catch (Exception e)
                {
                    Log.Error($"move timer error: {self.Id}\n{e}");
                }
            }
        }
    
        
        [EntitySystem]
        private static void Destroy(this MoveComponent self)
        {
            self.MoveFinish(false);
        }
        
        [EntitySystem]
        private static void Awake(this MoveComponent self)
        {
            self.StartTime = 0;
            self.StartPos = float3.zero;
            self.NeedTime = 0;
            self.MoveTimer = 0;
            self.tcs = null;
            self.Targets.Clear();
            self.Speed = 0;
            self.N = 0;
            self.TurnTime = 0;
            self.DisableMoveRotation = false;
            self.MoveSessionId = 0;
        }
        
        public static bool IsArrived(this MoveComponent self)
        {
            return self.Targets.Count == 0;
        }

        public static bool ChangeSpeed(this MoveComponent self, float speed)
        {
            if (self.IsArrived())
            {
                return false;
            }

            if (speed < 0.0001)
            {
                return false;
            }
            
            Unit unit = self.GetParent<Unit>();

            using ListComponent<float3> path = ListComponent<float3>.Create();
            
            self.MoveForward(false);
                
            path.Add(unit.Position); // 第一个是Unit的pos
            for (int i = self.N; i < self.Targets.Count; ++i)
            {
                path.Add(self.Targets[i]);
            }
            self.MoveToAsync(path, speed).Coroutine();
            return true;
        }

        // 该方法不需要用cancelToken的方式取消，因为即使不传入cancelToken，多次调用该方法也要取消之前的移动协程,上层可以stop取消
        public static async ETTask<bool> MoveToAsync(this MoveComponent self, List<float3> target, float speed, int turnTime = 100)
        {
            Unit unit = self.GetParent<Unit>();
            if (unit != null && !unit.IsDisposed && unit.IsForbidMove())
            {
                return false;
            }

            bool pathContinuation = self.StartTime != 0;
            int sessionId = ++self.MoveSessionId;
            self.Stop(false);

            foreach (float3 v in target)
            {
                self.Targets.Add(v);
            }

            self.IsTurnHorizontal = true;
            self.TurnTime = turnTime;
            self.Speed = speed;
            self.DisableMoveRotation = false;
            self.tcs = ETTask<bool>.Create(true);

            self.StartMove();

            if (!pathContinuation)
            {
                EventSystem.Instance.Publish(self.Scene(), new MoveStart() {Unit = self.GetParent<Unit>()});
            }

            bool moveRet = await self.tcs;
            if (self.MoveSessionId == sessionId)
            {
                EventSystem.Instance.Publish(self.Scene(), new MoveStop() {Unit = self.GetParent<Unit>()});
            }

            return moveRet;
        }

        // ret: 停止的时候，移动协程的返回值
        private static void MoveForward(this MoveComponent self, bool ret)
        {
            if (self.Targets.Count == 0 || self.N < 0 || self.N >= self.Targets.Count)
            {
                self.MoveFinish(ret);
                return;
            }

            Unit unit = self.GetParent<Unit>();
            if (unit != null && !unit.IsDisposed && unit.IsForbidMove())
            {
                // 禁移（晕眩/冰冻等）时不可再调 Stop：Stop 末尾会 MoveForward，会栈溢出
                self.MoveFinish(false);
                return;
            }

            long timeNow = TimeInfo.Instance.ClientNow();
            long moveTime = timeNow - self.StartTime;

            while (true)
            {
                if (moveTime <= 0)
                {
                    return;
                }
                
                long segmentElapsedMs = moveTime >= self.NeedTime ? self.NeedTime : moveTime;
                if (moveTime >= self.NeedTime)
                {
                    unit.Position = self.NextTarget;
                }
                else
                {
                    float amount = moveTime * 1f / self.NeedTime;
                    if (amount > 0)
                    {
                        float3 newPos = math.lerp(self.StartPos, self.NextTarget, amount);
                        unit.Position = newPos;
                    }
                }

                ApplyMoveRotation(self, unit, segmentElapsedMs);

                moveTime -= self.NeedTime;

                // 表示这个点还没走完，等下一帧再来
                if (moveTime < 0)
                {
                    return;
                }
                
                // 到这里说明这个点已经走完
                
                // 如果是最后一个点
                if (self.N >= self.Targets.Count - 1)
                {
                    unit.Position = self.NextTarget;

                    self.MoveFinish(ret);
                    return;
                }

                self.SetNextTarget();
            }
        }

        private static void StartMove(this MoveComponent self)
        {
            self.BeginTime = TimeInfo.Instance.ClientNow();
            self.StartTime = self.BeginTime;
            self.SetNextTarget();

            self.MoveTimer = self.Root().GetComponent<TimerComponent>().NewFrameTimer(TimerInvokeType.MoveTimer, self);
        }

        private static void SetNextTarget(this MoveComponent self)
        {

            Unit unit = self.GetParent<Unit>();

            ++self.N;

            // 时间计算用服务端的位置, 但是移动要用客户端的位置来插值
            float3 v = self.GetFaceV();
            float3 faceDir = v;
            faceDir.y = 0;
            if (!self.DisableMoveRotation && math.lengthsq(faceDir) > math.EPSILON && !unit.IsForbidRotation())
            {
                faceDir = math.normalize(faceDir);
                if (self.TurnTime <= 0)
                {
                    unit.Forward = faceDir;
                }
                else
                {
                    self.From = unit.Rotation;
                    self.To = quaternion.LookRotation(faceDir, math.up());
                }
            }

            float distance = math.length(v);
            
            // 插值的起始点要以unit的真实位置来算
            self.StartPos = unit.Position;

            self.StartTime += self.NeedTime;
            
            self.NeedTime = (long) (distance / self.Speed * 1000);
        }

        private static float3 GetFaceV(this MoveComponent self)
        {
            return self.NextTarget - self.PreTarget;
        }

        private static void ApplyMoveRotation(MoveComponent self, Unit unit, long segmentElapsedMs)
        {
            if (self.DisableMoveRotation || unit.IsForbidRotation())
            {
                return;
            }

            if (self.TurnTime > 0)
            {
                float t = math.clamp(segmentElapsedMs * 1f / self.TurnTime, 0f, 1f);
                unit.Rotation = math.slerp(self.From, self.To, t);
                return;
            }

            float3 faceDir = self.GetFaceV();
            faceDir.y = 0;
            if (math.lengthsq(faceDir) <= math.EPSILON)
            {
                return;
            }

            unit.Forward = math.normalize(faceDir);
        }

        public static bool FlashTo(this MoveComponent self, float3 target)
        {
            Unit unit = self.GetParent<Unit>();
            unit.Position = target;
            return true;
        }

        // ret: 停止的时候，移动协程的返回值
        public static void Stop(this MoveComponent self, bool ret)
        {
            self.Root().GetComponent<TimerComponent>()?.Remove(ref self.MoveTimer);

            if (self.Targets.Count > 0 && self.N >= 0 && self.N < self.Targets.Count)
            {
                self.MoveForward(ret);
            }

            self.MoveFinish(ret);
        }

        private static void MoveFinish(this MoveComponent self, bool ret)
        {
            if (self.StartTime == 0)
            {
                return;
            }
            
            self.StartTime = 0;
            self.StartPos = float3.zero;
            self.BeginTime = 0;
            self.NeedTime = 0;
            self.Targets.Clear();
            self.Speed = 0;
            self.N = 0;
            self.TurnTime = 0;
            self.IsTurnHorizontal = false;
            self.Root().GetComponent<TimerComponent>()?.Remove(ref self.MoveTimer);

            if (self.tcs != null)
            {
                var tcs = self.tcs;
                self.tcs = null;
                tcs.SetResult(ret);
            }
        }
    }
}