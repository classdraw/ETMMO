namespace ET
{
    public static class DayNightMapConfigHelper
    {
        public static MapConfig TryGetByLogicName(string logicName)
        {
            if (string.IsNullOrEmpty(logicName))
            {
                return null;
            }

            MapConfigCategory category = MapConfigCategory.Instance;
            if (category == null)
            {
                return null;
            }

            foreach (MapConfig mapConfig in category.GetAll().Values)
            {
                if (mapConfig.LogicName == logicName)
                {
                    return mapConfig;
                }
            }

            return null;
        }
    }
}