namespace ET.Server
{
    public static class UnitLoadHelper
    {
        public static async ETTask<(bool, Unit)> LoadUnit(Player player)
        {
            GateMapComponent gateMapComponent = player.AddComponent<GateMapComponent>();
            gateMapComponent.Scene = await GateMapFactory.Create(gateMapComponent, player.Id, IdGenerater.Instance.GenerateInstanceId(), "GateMap");
            Unit unit = await UnitCacheHelper.GetUnitCache(player.Root(), gateMapComponent.Scene, player.UnitId);
            bool isNewUnit = unit == null;
            if (isNewUnit)
            {
                int unitConfigId = player.ConfigId > 0 ? player.ConfigId : ExternalDisplayHelper.DefaultUnitConfigId;
                unit = UnitFactory.Create(
                    gateMapComponent.Scene,
                    player.Id,
                    unitConfigId,
                    player.Name,
                    UnitType.Player);
                player.ApplyProfileToUnit(unit);
            }
            else
            {
                if (unit.GetComponent<UnitDBSaveComponent>() == null)
                {
                    unit.AddComponent<UnitDBSaveComponent>();
                }

                player.ApplyProfileToUnit(unit);

                if (unit.GetComponent<CastComponent>() == null)
                {
                    unit.AddComponent<CastComponent>();
                }

                if (unit.GetComponent<SkillStatusComponent>() == null)
                {
                    unit.AddComponent<SkillStatusComponent>();
                }

                if (unit.GetComponent<BuffComponent>() == null)
                {
                    unit.AddComponent<BuffComponent>();
                }

                if (unit.GetComponent<FactionComponent>() == null)
                {
                    unit.AddComponent<FactionComponent>();
                }
            }

            UnitLoginSceneInitHelper.Apply(unit, persistToCache: !isNewUnit);

            // 新号：须在 EnsureBornSkills 等登录初始化之后再落库，否则 SkillLevels 为空
            if (isNewUnit)
            {
                UnitCacheHelper.AddOrUpdateUnitAllCache(unit);
            }

            return (isNewUnit, unit);
        }
    }
}
