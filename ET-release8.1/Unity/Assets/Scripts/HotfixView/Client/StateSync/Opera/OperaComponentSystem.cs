using UnityEngine;

namespace ET.Client
{
    [EntitySystemOf(typeof(OperaComponent))]
    [FriendOf(typeof(OperaComponent))]
    [FriendOf(typeof(CameraPlayComponent))]
    public static partial class OperaComponentSystem
    {
        [EntitySystem]
        private static void Awake(this OperaComponent self)
        {
            self.mapMask = LayerMask.GetMask(PickLogicColliderHelper.GroundLayerName);
            self.roleMask = LayerMask.GetMask(PickLogicColliderHelper.RoleLayerName);
            PickLogicColliderHelper.ConfigurePickOnlyPhysicsLayers();
        }

        [EntitySystem]
        private static void Update(this OperaComponent self)
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (!IsPointerOverUi())
                {
                    self.HandleLeftClick();
                }
            }

            if (Input.GetMouseButtonDown(1) && !IsPointerOverUi() && self.TryGetClickWorldPosition(out Vector3 clickPosition))
            {
                Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(self.Root().CurrentScene());
                if (myUnit != null && !myUnit.IsDisposed && !myUnit.IsCasting() && !myUnit.IsForbidMove())
                {
                    C2M_PathfindingResult c2MPathfindingResult = C2M_PathfindingResult.Create();
                    c2MPathfindingResult.Position = clickPosition;
                    self.Root().GetComponent<ClientSenderComponent>().Send(c2MPathfindingResult);
                }
            }
            
            if (Input.GetKeyDown(KeyCode.Q))
            {
                self.Test1().Coroutine();
            }

             
            if (Input.GetKeyDown(KeyCode.W))
            {
                self.Test2().Coroutine();
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                self.Test3().Coroutine();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                BattleHelper.GMSetHPSPFull(self.Root()).Coroutine();
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                C2M_TransferMap c2MTransferMap = C2M_TransferMap.Create();
                c2MTransferMap.MapConfigId = 10002;
                c2MTransferMap.MapFiberId = 0;//去指定分区地图用到
                
                self.Root().GetComponent<ClientSenderComponent>().Call(c2MTransferMap).Coroutine();
            }
            if (Input.GetKeyDown(KeyCode.M))
            {
                C2M_TransferMap c2MTransferMap = C2M_TransferMap.Create();
                c2MTransferMap.MapConfigId = 10001;
                c2MTransferMap.MapFiberId = 0;//去指定分区地图用到
                self.Root().GetComponent<ClientSenderComponent>().Call(c2MTransferMap).Coroutine();
            }

            self.ClearTargetIfUnavailable();
        }
        
        /// <summary>设置点选目标（可为自身）；无效 Id 或单位不存在时不改变当前目标。</summary>
        public static bool SetTargetUnit(this OperaComponent self, long unitId)
        {
            Scene scene = self.ResolveOperaScene();
            if (scene == null)
            {
                return false;
            }

            if (unitId != 0)
            {
                Unit unit = scene.GetComponent<UnitComponent>()?.Get(unitId);
                if (unit == null || unit.IsDisposed)
                {
                    return false;
                }
            }

            self.TargetUnitId = unitId;
            RefreshUIMainTargetFrame(scene);
            return true;
        }

        /// <summary>目标已从场景移除（离开 AOI 等）时清空选中；死亡不处理。</summary>
        public static void ClearTargetIfUnavailable(this OperaComponent self)
        {
            if (self.TargetUnitId == 0)
            {
                return;
            }

            Scene scene = self.ResolveOperaScene();
            Unit target = scene?.GetComponent<UnitComponent>()?.Get(self.TargetUnitId);
            if (IsTargetAvailableForOpera(target))
            {
                return;
            }

            self.SetTargetUnit(0);
        }

        private static void RefreshUIMainTargetFrame(Scene currentScene)
        {
            if (currentScene == null)
            {
                return;
            }

            UI mainUi = currentScene.GetComponent<UIComponent>()?.Get(UIType.UIMain);
            mainUi?.GetComponent<UIMainComponent>()?.RefreshTargetFrame();
        }

        private static bool IsTargetAvailableForOpera(Unit target)
        {
            if (target == null || target.IsDisposed)
            {
                return false;
            }

            GameObjectComponent view = target.GetComponent<GameObjectComponent>();
            return view != null && view.GameObject != null;
        }

        private static Scene ResolveOperaScene(this OperaComponent self)
        {
            return self.Scene() ?? self.Root().CurrentScene();
        }

        /// <summary>当前指针是否在 UI 上（摇杆、按钮等）；命中 UI 时不做点选/点地。</summary>
        private static bool IsPointerOverUi()
        {
            UnityEngine.EventSystems.EventSystem unityEventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (unityEventSystem == null)
            {
                return false;
            }

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                return unityEventSystem.IsPointerOverGameObject(touch.fingerId);
            }

            return unityEventSystem.IsPointerOverGameObject(-1);
        }

        /// <summary>左键：仅处理 Role / Ground 射线命中（最近优先）。</summary>
        private static void HandleLeftClick(this OperaComponent self)
        {
            Camera camera = self.GetPlayCamera();
            if (camera == null)
            {
                return;
            }

            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
            int pickMask = self.roleMask | self.mapMask;
            RaycastHit[] hits = Physics.RaycastAll(ray, 1000f, pickMask, QueryTriggerInteraction.Collide);
            if (hits.Length > 1)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            }

            foreach (RaycastHit hit in hits)
            {
                int layerMask = 1 << hit.collider.gameObject.layer;
                if ((layerMask & self.roleMask) != 0)
                {
                    if (!PickIdentity.TryGet(hit.collider.gameObject, out PickIdentity identity))
                    {
                        continue;
                    }

                    if (!self.TryResolvePickUnit(hit.collider.gameObject, identity, out Unit pickUnit))
                    {
                        Log.Warning($"[Pick] 命中 Role 但无法解析 Unit, collider={hit.collider.name}, unitId={identity.unitId}");
                        continue;
                    }

                    if (self.SetTargetUnit(pickUnit.Id))
                    {
                        Log.Info($"[Pick] collider={hit.collider.name}, identityRoot={identity.gameObject.name}\n{identity.FormatDetails()}");
                    }

                    self.RequestAttackOnPickedUnit(pickUnit).Coroutine();
                    return;
                }

                if ((layerMask & self.mapMask) != 0)
                {
                    self.SetTargetUnit(0);
                    return;
                }
            }
        }

        /// <summary>identity.unitId 失效时，用命中 Collider 所属单位视图反查 Unit（点自己/子网格）。</summary>
        private static bool TryResolvePickUnit(this OperaComponent self, GameObject hitObject, PickIdentity identity, out Unit unit)
        {
            unit = null;
            Scene scene = self.ResolveOperaScene();
            UnitComponent unitComponent = scene?.GetComponent<UnitComponent>();
            if (unitComponent == null || hitObject == null)
            {
                return false;
            }

            if (identity != null && identity.HasUnitId)
            {
                unit = unitComponent.Get(identity.unitId);
                if (unit != null && !unit.IsDisposed)
                {
                    return true;
                }
            }

            foreach (Entity child in unitComponent.Children.Values)
            {
                if (child is not Unit candidate || candidate.IsDisposed)
                {
                    continue;
                }

                GameObjectComponent view = candidate.GetComponent<GameObjectComponent>();
                if (view?.GameObject == null)
                {
                    continue;
                }

                Transform hitTransform = hitObject.transform;
                if (hitTransform == view.GameObject.transform || hitTransform.IsChildOf(view.GameObject.transform))
                {
                    unit = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>右键寻路落点：仅 Ground 层 Collider。</summary>
        private static bool TryGetClickWorldPosition(this OperaComponent self, out Vector3 clickPosition)
        {
            clickPosition = Vector3.zero;
            Camera camera = self.GetPlayCamera();
            if (camera == null)
            {
                return false;
            }

            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, self.mapMask, QueryTriggerInteraction.Collide))
            {
                clickPosition = hit.point;
                return true;
            }

            return false;
        }

        private static Camera GetPlayCamera(this OperaComponent self)
        {
            CameraPlayComponent cameraPlay = self.Root().GetComponent<CameraPlayComponent>();
            if (cameraPlay != null && cameraPlay.MainCameraObj != null)
            {
                Camera playCamera = cameraPlay.MainCameraObj.GetComponent<Camera>();
                if (playCamera != null)
                {
                    return playCamera;
                }
            }

            return Camera.main;
        }

        private static async ETTask RequestAttackOnPickedUnit(this OperaComponent self, Unit pickUnit)
        {
            Scene scene = self.ResolveOperaScene();
            if (scene == null)
            {
                return;
            }

            await BattleHelper.RequestBornSkillAttackOnTarget(self.Root(), pickUnit);
        }

        /// <summary>Q：GM 施法骑士普攻 SkillConfig Id=90。</summary>
        private static async ETTask Test1(this OperaComponent self)
        {
            await BattleHelper.GMCastSimple(self.Root(), 90);
        }

        /// <summary>W：GM 施法 SkillConfig Id=2。</summary>
        private static async ETTask Test2(this OperaComponent self)
        {
            await BattleHelper.GMCastSimple(self.Root(), 2);
        }

        /// <summary>E：GM 施法 SkillConfig Id=3。</summary>
        private static async ETTask Test3(this OperaComponent self)
        {
            await BattleHelper.GMCastSimple(self.Root(), 3);
        }

        /// <summary>GM：SkillConfig → Cast 66004（SelfHit 创建 Bullet 30002）。</summary>
        private static async ETTask Test4(this OperaComponent self)
        {
            await BattleHelper.GMCastSimple(self.Root(), 4);
        }

        /// <summary>GM：SkillConfig → Cast 66008 等（需在 SkillConfig 表配置 CastId）。</summary>
        private static async ETTask Test5(this OperaComponent self)
        {
            await BattleHelper.GMCastSimple(self.Root(), 5);
        }
    }
}