using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    [EntitySystemOf(typeof(SkillJoystickIndicatorComponent))]
    [FriendOf(typeof(SkillJoystickIndicatorComponent))]
    [FriendOfAttribute(typeof(ET.Client.CameraPlayComponent))]
    public static partial class SkillJoystickIndicatorComponentSystem
    {
        private const string ConeAssetPath = "Assets/Bundles/Effect/Indicator_Cone_Lines_Loop.prefab";
        private const string BeamAssetPath = "Assets/Bundles/Effect/Indicator_TargetSelect_Beam.prefab";
        private const string CircleBgAssetPath = "Assets/Bundles/Effect/Indicator_Circle_Tech_Bg_Loop.prefab";
        private const string CircleMarkerAssetPath = "Assets/Bundles/Effect/Indicator_Circle_Tech_Loop.prefab";
        private const float ConePrefabOuterRadiusM = 2f;
        private const float ConePrefabDefaultAngleDeg = 60f;

        [EntitySystem]
        private static void Awake(this SkillJoystickIndicatorComponent self)
        {
        }

        [EntitySystem]
        private static void Destroy(this SkillJoystickIndicatorComponent self)
        {
            self.Cancel();
        }

        public static async ETTask BeginAsync(this SkillJoystickIndicatorComponent self, int skillConfigId)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            self.Cancel();
            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            if (SkillJoystickSelectHelper.TryGetJoystickPositionCircleParam(skillConfig, out int rangeMm, out int markerDiameterMm,
                    out int bgDiameterMm))
            {
                await self.BeginPositionCircleAsync(skillConfigId, rangeMm, markerDiameterMm, bgDiameterMm);
                return;
            }

            if (!SkillJoystickSelectHelper.TryGetJoystickFanParam(skillConfig, out int radiusMm, out int angleDeg))
            {
                return;
            }

            self.Mode = SkillJoystickIndicatorComponent.ModeFan;
            self.ActiveSkillConfigId = skillConfigId;
            self.RadiusMm = radiusMm;
            self.AngleDeg = angleDeg;
            self.MarkerDiameterMm = 0;
            self.BgDiameterMm = 0;
            self.SelectedTargetId = 0;
            self.HasValidInputPos = false;

            Scene scene = self.Scene();
            GameObject coneGo = await EffectHelper.GetEffect(scene, ConeAssetPath);
            if (self.IsDisposed || self.ActiveSkillConfigId != skillConfigId)
            {
                EffectHelper.ReturnEffect(scene, ConeAssetPath, coneGo);
                return;
            }

            if (coneGo == null)
            {
                return;
            }

            self.ConeGo = coneGo;
            self.ConePoolKey = ConeAssetPath;
            ApplyConeShape(coneGo, radiusMm, angleDeg);
            self.UpdateJoystick(Vector2.zero);
        }

        public static void UpdateJoystick(this SkillJoystickIndicatorComponent self, Vector2 joystickValue)
        {
            if (self == null)
            {
                return;
            }

            self.LastJoystickValue = joystickValue;
            if (self.Mode == SkillJoystickIndicatorComponent.ModePositionCircle)
            {
                self.UpdatePositionCircle(joystickValue);
                return;
            }

            if (self.ConeGo == null)
            {
                return;
            }

            Scene scene = self.Scene();
            Unit player = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (player == null || player.IsDisposed)
            {
                return;
            }

            float3 forward = ResolveForward(scene, joystickValue, player);
            float3 origin = player.Position;
            origin.y = GetGroundY(player);
            Quaternion rotation = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z), Vector3.up);
            self.ConeGo.transform.SetPositionAndRotation(new Vector3(origin.x, origin.y, origin.z), rotation);

            if (!SkillConfigCategory.Instance.Contain(self.ActiveSkillConfigId))
            {
                self.UpdateBeam(null);
                return;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(self.ActiveSkillConfigId);
            DisplaySelectType displayType = (DisplaySelectType)skillConfig.DisplaySelectType;
            Unit target = SkillJoystickSelectHelper.PickFanTarget(player, displayType, self.RadiusMm, self.AngleDeg, forward);
            self.SelectedTargetId = target?.Id ?? 0;
            self.UpdateBeam(target);
        }

        public static long EndAndGetTargetId(this SkillJoystickIndicatorComponent self)
        {
            if (self == null)
            {
                return 0;
            }

            long targetId = self.SelectedTargetId;
            self.Cancel();
            return targetId;
        }

        public static bool EndAndTryGetInputPosition(this SkillJoystickIndicatorComponent self, out float3 inputPos)
        {
            inputPos = default;
            if (self == null)
            {
                return false;
            }

            if (self.Mode == SkillJoystickIndicatorComponent.ModePositionCircle)
            {
                if (self.HasValidInputPos)
                {
                    inputPos = self.SelectedInputPos;
                    self.Cancel();
                    return true;
                }

                Scene scene = self.Scene();
                Unit player = UnitHelper.GetMyUnitFromCurrentScene(scene);
                if (player != null && !player.IsDisposed && self.RadiusMm > 0
                    && SkillJoystickPositionPickHelper.TryComputeInputPosition(scene, player, self.LastJoystickValue, self.RadiusMm,
                        out float3 recomputed))
                {
                    inputPos = recomputed;
                    self.Cancel();
                    return true;
                }
            }

            self.Cancel();
            return false;
        }

        public static void Cancel(this SkillJoystickIndicatorComponent self)
        {
            if (self == null)
            {
                return;
            }

            Scene scene = self.Scene();
            if (self.ConeGo != null)
            {
                ResetConeShape(self.ConeGo);
            }

            ReturnEffect(scene, ref self.ConeGo, self.ConePoolKey);
            ReturnEffect(scene, ref self.BeamGo, self.BeamPoolKey);
            ReturnEffect(scene, ref self.CircleBgGo, self.CircleBgPoolKey);
            ReturnEffect(scene, ref self.CircleMarkerGo, self.CircleMarkerPoolKey);
            self.ConePoolKey = null;
            self.BeamPoolKey = null;
            self.CircleBgPoolKey = null;
            self.CircleMarkerPoolKey = null;
            self.Mode = SkillJoystickIndicatorComponent.ModeNone;
            self.ActiveSkillConfigId = 0;
            self.SelectedTargetId = 0;
            self.HasValidInputPos = false;
            self.BeamLoading = false;
        }

        private static async ETTask BeginPositionCircleAsync(this SkillJoystickIndicatorComponent self, int skillConfigId,
            int rangeMm, int markerDiameterMm, int bgDiameterMm)
        {
            self.Mode = SkillJoystickIndicatorComponent.ModePositionCircle;
            self.ActiveSkillConfigId = skillConfigId;
            self.RadiusMm = rangeMm;
            self.MarkerDiameterMm = markerDiameterMm;
            self.BgDiameterMm = bgDiameterMm;
            self.AngleDeg = 0;
            self.SelectedTargetId = 0;
            self.HasValidInputPos = false;
            self.LastJoystickValue = Vector2.zero;

            Scene scene = self.Scene();
            GameObject bgGo = await EffectHelper.GetEffect(scene, CircleBgAssetPath);
            GameObject markerGo = await EffectHelper.GetEffect(scene, CircleMarkerAssetPath);
            if (self.IsDisposed || self.ActiveSkillConfigId != skillConfigId)
            {
                EffectHelper.ReturnEffect(scene, CircleBgAssetPath, bgGo);
                EffectHelper.ReturnEffect(scene, CircleMarkerAssetPath, markerGo);
                return;
            }

            if (bgGo == null || markerGo == null)
            {
                EffectHelper.ReturnEffect(scene, CircleBgAssetPath, bgGo);
                EffectHelper.ReturnEffect(scene, CircleMarkerAssetPath, markerGo);
                return;
            }

            self.CircleBgGo = bgGo;
            self.CircleBgPoolKey = CircleBgAssetPath;
            self.CircleMarkerGo = markerGo;
            self.CircleMarkerPoolKey = CircleMarkerAssetPath;
            ApplyCircleIndicatorScale(bgGo, bgDiameterMm);
            ApplyCircleIndicatorScale(markerGo, markerDiameterMm);
            self.UpdatePositionCircle(Vector2.zero);
        }

        private static void UpdatePositionCircle(this SkillJoystickIndicatorComponent self, Vector2 joystickValue)
        {
            if (self.CircleBgGo == null || self.CircleMarkerGo == null)
            {
                return;
            }

            Scene scene = self.Scene();
            Unit player = UnitHelper.GetMyUnitFromCurrentScene(scene);
            if (player == null || player.IsDisposed)
            {
                return;
            }

            float3 origin = player.Position;
            origin.y = GetGroundY(player);
            self.CircleBgGo.transform.position = new Vector3(origin.x, origin.y, origin.z);

            bool hasPos = SkillJoystickPositionPickHelper.TryComputeInputPosition(scene, player, joystickValue, self.RadiusMm,
                out float3 inputPos);
            if (!hasPos)
            {
                self.HasValidInputPos = false;
                self.CircleMarkerGo.SetActive(true);
                self.CircleMarkerGo.transform.position = new Vector3(origin.x, origin.y, origin.z);
                return;
            }

            inputPos.y = origin.y;
            self.SelectedInputPos = inputPos;
            self.HasValidInputPos = true;
            self.CircleMarkerGo.SetActive(true);
            self.CircleMarkerGo.transform.position = new Vector3(inputPos.x, inputPos.y, inputPos.z);
        }

        /// <summary>Piloto 圆环 prefab 在 scale=1 时地径约 1m；sizeMm 为地径毫米。</summary>
        private static void ApplyCircleIndicatorScale(GameObject go, int diameterMm)
        {
            if (go == null || diameterMm <= 0)
            {
                return;
            }

            float scale = diameterMm / 1000f;
            go.transform.localScale = new Vector3(scale, scale, scale);
        }

        private static void UpdateBeam(this SkillJoystickIndicatorComponent self, Unit target)
        {
            if (target == null || target.IsDisposed)
            {
                ReturnEffect(self.Scene(), ref self.BeamGo, self.BeamPoolKey);
                self.BeamPoolKey = null;
                return;
            }

            if (self.BeamGo == null)
            {
                if (!self.BeamLoading)
                {
                    self.BeamLoading = true;
                    self.EnsureBeamAsync().Coroutine();
                }

                return;
            }

            float3 pos = target.Position;
            pos.y = GetGroundY(target);
            self.BeamGo.transform.position = new Vector3(pos.x, pos.y, pos.z);
        }

        private static async ETTask EnsureBeamAsync(this SkillJoystickIndicatorComponent self)
        {
            try
            {
                Scene scene = self.Scene();
                GameObject beamGo = await EffectHelper.GetEffect(scene, BeamAssetPath);
                if (self.IsDisposed || self.SelectedTargetId == 0 || self.BeamGo != null)
                {
                    EffectHelper.ReturnEffect(scene, BeamAssetPath, beamGo);
                    return;
                }

                if (beamGo == null)
                {
                    return;
                }

                self.BeamGo = beamGo;
                self.BeamPoolKey = BeamAssetPath;
                Unit target = scene.GetComponent<UnitComponent>()?.Get(self.SelectedTargetId);
                if (target != null && !target.IsDisposed)
                {
                    float3 pos = target.Position;
                    pos.y = GetGroundY(target);
                    beamGo.transform.position = new Vector3(pos.x, pos.y, pos.z);
                }
            }
            finally
            {
                if (!self.IsDisposed)
                {
                    self.BeamLoading = false;
                }
            }
        }

        private static void ApplyConeShape(GameObject coneGo, int radiusMm, int angleDeg)
        {
            float scale = (radiusMm / 1000f) / ConePrefabOuterRadiusM;
            coneGo.transform.localScale = new Vector3(scale, scale, scale);

            ProceduralMeshGenerator[] generators = coneGo.GetComponentsInChildren<ProceduralMeshGenerator>(true);
            for (int i = 0; i < generators.Length; i++)
            {
                ProceduralMeshGenerator generator = generators[i];
                if (generator == null)
                {
                    continue;
                }

                generator.angle = angleDeg;
                generator.outerRadius = ConePrefabOuterRadiusM;
            }
        }

        private static void ResetConeShape(GameObject coneGo)
        {
            if (coneGo == null)
            {
                return;
            }

            coneGo.transform.localScale = Vector3.one;
            ProceduralMeshGenerator[] generators = coneGo.GetComponentsInChildren<ProceduralMeshGenerator>(true);
            for (int i = 0; i < generators.Length; i++)
            {
                ProceduralMeshGenerator generator = generators[i];
                if (generator == null)
                {
                    continue;
                }

                generator.angle = ConePrefabDefaultAngleDeg;
                generator.outerRadius = ConePrefabOuterRadiusM;
            }
        }

        private static float3 ResolveForward(Scene scene, Vector2 joystickValue, Unit player)
        {
            Vector3 move = ResolveJoystickWorldDirection(scene, joystickValue);
            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                return new float3(move.x, 0f, move.z);
            }

            float3 forward = player.Forward;
            forward.y = 0;
            return math.lengthsq(forward) > 0.01f ? math.normalize(forward) : new float3(0, 0, 1);
        }

        private static Vector3 ResolveJoystickWorldDirection(Scene scene, Vector2 value)
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            Camera camera = GetPlayCamera(scene.Root());
            if (camera != null)
            {
                forward = camera.transform.forward;
                right = camera.transform.right;
                forward.y = 0f;
                right.y = 0f;
            }

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }
            else
            {
                forward.Normalize();
            }

            if (right.sqrMagnitude < 0.0001f)
            {
                right = Vector3.right;
            }
            else
            {
                right.Normalize();
            }

            return right * value.x + forward * value.y;
        }

        private static Camera GetPlayCamera(Scene root)
        {
            CameraPlayComponent cameraPlay = root?.GetComponent<CameraPlayComponent>();
            if (cameraPlay?.MainCameraObj != null)
            {
                Camera playCamera = cameraPlay.MainCameraObj.GetComponent<Camera>();
                if (playCamera != null)
                {
                    return playCamera;
                }
            }

            return Camera.main;
        }

        private static float GetGroundY(Unit unit)
        {
            GameObjectComponent goComp = unit.GetComponent<GameObjectComponent>();
            if (goComp?.GameObject != null)
            {
                return goComp.GameObject.transform.position.y;
            }

            return unit.Position.y;
        }

        private static void ReturnEffect(Scene scene, ref GameObject go, string poolKey)
        {
            if (go == null)
            {
                return;
            }

            if (scene != null && !string.IsNullOrEmpty(poolKey))
            {
                EffectHelper.ReturnEffect(scene, poolKey, go);
            }
            else
            {
                UnityEngine.Object.Destroy(go);
            }

            go = null;
        }
    }
}