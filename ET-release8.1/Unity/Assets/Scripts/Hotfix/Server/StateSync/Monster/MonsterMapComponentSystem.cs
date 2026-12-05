using System;
using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(MonsterCreateInfo))]
    [Invoke(TimerInvokeType.CreateMonsterTimer)]
    public class CreateMonsterTimerHandler: ATimer<MonsterCreateInfo>
    {
        protected override void Run(MonsterCreateInfo self)
        {
            try
            {
                if (self == null || self.IsDisposed)
                {
                    return;
                }

                self.GetParent<MonsterMapComponent>().CreateMonster(self.MonsterConfigId);
                self.Dispose();
            }
            catch (Exception e)
            {
                Log.Error($"MonsterMapComponent CreateMonsterTimer error: {self.Id}\n{e}");
            }
        }
    }
    
    

    [Invoke(TimerInvokeType.DeadMonsterTimer)]
    public class DeadMonsterTimerHandler: ATimer<Unit>
    {
        protected override void Run(Unit self)
        {
            try
            {
                if (self == null || self.IsDisposed)
                {
                    return;
                }

                long unitId = self.Id;
                Scene scene = self.Scene();

                // 先通知客户端移除，再销毁服务端 Unit（避免仅 Dispose 导致客户端残留）
                MapMessageHelper.NoticeUnitRemoveBroadcast(self);
                scene?.GetComponent<UnitComponent>()?.Remove(unitId);
            }
            catch (Exception e)
            {
                Log.Error($"Unit DeadMonsterTimerHandler error: {self?.Id}\n{e}");
            }
        }
    }
    
    [EntitySystemOf(typeof(MonsterMapComponent))]
    [FriendOf(typeof(MonsterMapComponent))]
    public static partial class MonsterMapComponentSystem
    {
        [EntitySystem]
        private static void Awake(this ET.Server.MonsterMapComponent self)
        {
        }

        [EntitySystem]
        private static void Destroy(this ET.Server.MonsterMapComponent self)
        {
            self.MapConfigId = 0;
        }

        public static void InitByMapConfig(this MonsterMapComponent self, int mapConfigId)
        {
            self.MapConfigId = mapConfigId;
            MapConfig mapConfig = MapConfigCategory.Instance.Get(mapConfigId);
            Log.Console($"[MonsterMap] 初始化刷怪器，地图={mapConfigId}，名称={mapConfig.Title}");

            int spawnCount = 0;
            foreach (MonsterConfig monsterConfig in MonsterConfigCategory.Instance.GetAll().Values)
            {
                // GroupId<=0：不参与地图自动刷怪，仅 GM / CreateMonsterAt 等按坐标动态创建
                if (monsterConfig.GroupId <= 0)
                {
                    continue;
                }

                if (!MonsterGroupConfigCategory.Instance.Contain(monsterConfig.GroupId))
                {
                    Log.Error($"MonsterConfig {monsterConfig.Id} GroupId {monsterConfig.GroupId} not found");
                    continue;
                }

                MonsterGroupConfig groupConfig = MonsterGroupConfigCategory.Instance.Get(monsterConfig.GroupId);
                if (groupConfig.mapId != mapConfigId)
                {
                    continue;
                }

                if (self.CreateMonster(monsterConfig.Id) != null)
                {
                    spawnCount++;
                }
            }

            Log.Console($"[MonsterMap] 地图={mapConfigId} 刷怪完成，数量={spawnCount}");
        }


        public static void UnitCallDestroy(this MonsterMapComponent self,int monsterConfigId,int groupId)
        {
            if (groupId <= 0)
            {
                return;
            }

            if (self == null || self.IsDisposed || self.IScene == null || self.IScene.Fiber == null)
            {
                return;
            }

            Scene root = self.Root();
            if (root == null || root.IsDisposed)
            {
                return;
            }

            TimerComponent timerComponent = root.GetComponent<TimerComponent>();
            if (timerComponent == null || timerComponent.IsDisposed)
            {
                return;
            }

            long now = TimeInfo.Instance.ServerFrameTime();
            timerComponent.NewOnceTimer(now+3000, (int)TimerInvokeType.CreateMonsterTimer, self.AddChild<MonsterCreateInfo,int>(monsterConfigId));
        }

        public static Unit CreateMonster(this MonsterMapComponent self,int monsterConfigId)
        {
            MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(monsterConfigId);
            MonsterGroupConfig groupConfig = MonsterGroupConfigCategory.Instance.Get(monsterConfig.GroupId);
            if (groupConfig.Pos == null || groupConfig.Pos.Length < 3)
            {
                Log.Error($"MonsterGroupConfig {monsterConfig.GroupId} Pos invalid");
                return null;
            }

            float3 pos = new float3(groupConfig.Pos[0], groupConfig.Pos[1], groupConfig.Pos[2]);
            pos += new float3(RandomGenerator.RandomNumber(-groupConfig.Range, groupConfig.Range)/1000f, 0f, RandomGenerator.RandomNumber(-groupConfig.Range, groupConfig.Range)/1000f);

            Unit unit = UnitFactory.CreateMonster(self.Scene(), monsterConfig, pos);
            unit.MapId = self.MapConfigId;
            CampHelper.ApplyMapFaction(unit, self.MapConfigId);
            unit.AddComponent<MonsterFlag,int,int>(monsterConfigId,monsterConfig.GroupId);
            UnitFactory.AddBattleUnitAoi(unit, pos);
            return unit;
        }

        /// <summary>指定坐标刷压测机器人（9101 / Robot），行为由 AIConfig + AIComponent 驱动。</summary>
        public static Unit CreatePressureRobotAt(this MonsterMapComponent self, float3 pos, int aiConfigId, string name = null)
        {
            Unit unit = UnitFactory.CreatePressureRobot(self.Scene(), pos, name);
            unit.MapId = self.MapConfigId;
            CampHelper.ApplyMapFaction(unit, self.MapConfigId);
            PressureRobotAiSetupHelper.Setup(unit, aiConfigId, pos);
            UnitFactory.AddBattleUnitAoi(unit, pos);
            return unit;
        }

        /// <summary>指定坐标刷怪；阵营按地图怪物规则（CampB 等）。</summary>
        public static Unit CreateMonsterAt(this MonsterMapComponent self, int monsterConfigId, float3 pos)
        {
            return self.CreateMonsterAt(monsterConfigId, pos, null, 0);
        }

        /// <summary>GM：<paramref name="factionId"/> 为 0 时与 gmPlayer 同阵营，&gt;0 为指定阵营（须在进 AOI 前设置）。</summary>
        public static Unit CreateMonsterAt(this MonsterMapComponent self, int monsterConfigId, float3 pos, Unit gmPlayer, int factionId)
        {
            if (!MonsterConfigCategory.Instance.Contain(monsterConfigId))
            {
                Log.Error($"CreateMonsterAt MonsterConfig not found: {monsterConfigId}");
                return null;
            }

            MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(monsterConfigId);
            Unit unit = UnitFactory.CreateMonster(self.Scene(), monsterConfig, pos);
            unit.MapId = self.MapConfigId;

            if (factionId > 0)
            {
                CampHelper.SetFactionId(unit, factionId);
            }
            else if (gmPlayer != null)
            {
                CampHelper.CopyFactionFromUnit(unit, gmPlayer);
            }
            else
            {
                CampHelper.ApplyMapFaction(unit, self.MapConfigId);
            }

            if (monsterConfig.GroupId > 0)
            {
                unit.AddComponent<MonsterFlag, int, int>(monsterConfigId, monsterConfig.GroupId);
            }

            UnitFactory.AddBattleUnitAoi(unit, pos);
            return unit;
        }

    }
}

