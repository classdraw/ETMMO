using UnityEngine;

namespace ET.Client
{
    [EntitySystemOf(typeof(MainPlayerSpecialPresentationComponent))]
    [FriendOf(typeof(MainPlayerSpecialPresentationComponent))]
    [FriendOf(typeof(GameObjectComponent))]
    public static partial class MainPlayerSpecialPresentationComponentSystem
    {
        [EntitySystem]
        private static void Awake(this MainPlayerSpecialPresentationComponent self)
        {
        }

        [EntitySystem]
        private static void Destroy(this MainPlayerSpecialPresentationComponent self)
        {
            self.DestroySelfFakeLight();
        }

        public static async ETTask InitAsync(this MainPlayerSpecialPresentationComponent self, ResourcesLoaderComponent loader)
        {
            if (self.SelfFakeLightInstance != null)
            {
                return;
            }

            Unit unit = self.GetParent<Unit>();
            GameObjectComponent gameObjectComponent = unit.GetComponent<GameObjectComponent>();
            if (gameObjectComponent == null || gameObjectComponent.GameObject == null)
            {
                return;
            }

            Transform parent = gameObjectComponent.GameObject.transform;
            Transform existing = parent.Find(MainPlayerSpecialPresentationComponent.SelfFakeLightChildName);
            if (existing != null)
            {
                self.SelfFakeLightInstance = existing.gameObject;
                return;
            }

            if (loader == null)
            {
                return;
            }

            GameObject prefab = await loader.LoadAssetAsync<GameObject>(
                MainPlayerSpecialPresentationComponent.SelfFakeLightPrefabAssetPath);
            if (prefab == null)
            {
                Log.Error($"MainPlayerSpecialPresentation: prefab not found {MainPlayerSpecialPresentationComponent.SelfFakeLightPrefabAssetPath}");
                return;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent);
            instance.name = MainPlayerSpecialPresentationComponent.SelfFakeLightChildName;
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;
            self.SelfFakeLightInstance = instance;
        }

        private static void DestroySelfFakeLight(this MainPlayerSpecialPresentationComponent self)
        {
            if (self.SelfFakeLightInstance == null)
            {
                Unit unit = self.GetParent<Unit>();
                GameObjectComponent gameObjectComponent = unit?.GetComponent<GameObjectComponent>();
                if (gameObjectComponent?.GameObject != null)
                {
                    Transform stray = gameObjectComponent.GameObject.transform.Find(
                        MainPlayerSpecialPresentationComponent.SelfFakeLightChildName);
                    if (stray != null)
                    {
                        self.SelfFakeLightInstance = stray.gameObject;
                    }
                }
            }

            if (self.SelfFakeLightInstance == null)
            {
                return;
            }

            UnityEngine.Object.Destroy(self.SelfFakeLightInstance);
            self.SelfFakeLightInstance = null;
        }
    }
}