using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(MoveComponent))]
    [FriendOf(typeof(NumericComponent))]
    [FriendOf(typeof(MonsterMapComponent))]
    [FriendOf(typeof(SkillStatusComponent))]
    public static class UnitInfoHelper
    {
        public static UnitInfo CreateUnitInfo(Unit unit)
        {
            UnitInfo unitInfo = UnitInfo.Create();
            NumericComponent nc = unit.GetComponent<NumericComponent>();
            unitInfo.UnitId = unit.Id;
            unitInfo.Name = unit.Name;
            unitInfo.ConfigId = unit.ConfigId;
            unitInfo.TableConfigId = unit.TableConfigId;
            unitInfo.BaseExternalDisplay = unit.BaseExternalDisplay ?? string.Empty;
            unitInfo.Race = unit.Race;
            unitInfo.Gender = unit.Gender;
            unitInfo.Type = (int)unit.Type();
            unitInfo.OwnerId = unit.OwnerId;
            unitInfo.TeamId = unit.TeamId;
            unitInfo.Position = unit.Position;
            unitInfo.Forward = unit.Forward;
            unitInfo.MapId = unit.MapId;
            SyncFactionBeforeUnitInfo(unit);
            unitInfo.CampType = CampHelper.GetFactionId(unit);

            MoveComponent moveComponent = unit.GetComponent<MoveComponent>();
            if (moveComponent != null)
            {
                if (!moveComponent.IsArrived())
                {
                    unitInfo.MoveInfo = MoveInfo.Create();
                    unitInfo.MoveInfo.Points.Add(unit.Position);
                    for (int i = moveComponent.N; i < moveComponent.Targets.Count; ++i)
                    {
                        float3 pos = moveComponent.Targets[i];
                        unitInfo.MoveInfo.Points.Add(pos);
                    }
                }
            }

            if (nc != null && nc.NumericDic != null)
            {
                foreach ((int key, long value) in nc.NumericDic)
                {
                    unitInfo.KV.Add(key, value);
                }
            }

            SkillStatusComponent skillStatus = unit.GetComponent<SkillStatusComponent>();
            if (skillStatus?.SkillLevels != null)
            {
                foreach ((int skillConfigId, int level) in skillStatus.SkillLevels)
                {
                    unitInfo.SkillLevels[skillConfigId] = level;
                }
            }

            if (skillStatus?.EquippedSlots != null)
            {
                foreach ((int slotIndex, int skillConfigId) in skillStatus.EquippedSlots)
                {
                    if (skillConfigId > 0)
                    {
                        unitInfo.SkillEquipSlots[slotIndex] = skillConfigId;
                    }
                }
            }

            return unitInfo;
        }

        /// <summary>AOI 同步前保证阵营已按地图写入（压测 Robot 无 UnitDBSave，按怪物侧分配）。</summary>
        private static void SyncFactionBeforeUnitInfo(Unit unit)
        {
            int mapConfigId = ResolveMapConfigId(unit);
            if (mapConfigId <= 0)
            {
                return;
            }

            // 怪物在刷怪/GM 创建时已 ApplyMapFaction 或 CopyFaction；此处再 Apply 会把同盟怪盖回 CampB(2)
            if (unit.IsMonster())
            {
                return;
            }

            CampHelper.ApplyMapFaction(unit, mapConfigId);
        }

        private static int ResolveMapConfigId(Unit unit)
        {
            if (unit.MapId > 0)
            {
                return unit.MapId;
            }

            MonsterMapComponent monsterMap = unit.Scene()?.GetComponent<MonsterMapComponent>();
            return monsterMap != null ? monsterMap.MapConfigId : 0;
        }
    }
}
