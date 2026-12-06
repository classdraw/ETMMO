namespace ET.Server
{
    public struct RobotSpawnContext
    {
        public int MapConfigId;
        public int AiConfigId;
        public float BaseX;
        public float BaseY;
        public float BaseZ;
        /// <summary>随机半径（毫米）；0 表示固定在 Base 坐标。</summary>
        public int RadiusMm;
    }
}