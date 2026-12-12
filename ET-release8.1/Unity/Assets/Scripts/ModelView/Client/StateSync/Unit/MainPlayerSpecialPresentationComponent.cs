using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 主角显示层特殊表现（单一 Entity 组件）。挂到 Unit 上即生效，移除组件则表现收回。
    /// </summary>
    [ComponentOf(typeof(Unit))]
    public class MainPlayerSpecialPresentationComponent : Entity, IAwake, IDestroy
    {
        public const string SelfFakeLightPrefabAssetPath = "Assets/Bundles/Tools/SelfFakeLight.prefab";

        public const string SelfFakeLightChildName = "SelfFakeLight";

        public GameObject SelfFakeLightInstance;
    }
}