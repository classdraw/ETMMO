using GameLogic;
using UnityEngine;

namespace ET.Client
{
    [Event(SceneType.Current)]
    public class AfterUnitCreate_CreateUnitView: AEvent<Scene, AfterUnitCreate>
    {
        protected override async ETTask Run(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            switch (unit.Type())
            {
                case UnitType.Player:
                {
                    await CreatePlayerUnitView(scene, args);
                    break;
                }
                case UnitType.Robot:
                {
                    Log.Info($"[Robot][View] 创建机器人视图 prefab={RobotUnitHelper.RobotViewPrefabName} unitId={unit.Id} name={unit.Name}");
                    await CreateRobotUnitView(scene, args);
                    break;
                }
                case UnitType.Monster:
                {
                    await CreateMonster(scene, args);
                    break;
                }
                case UnitType.Bullet:
                {
                    await CreateBullet(scene, args);
                    break;
                }
            }

            await ETTask.CompletedTask;
        }

        private async ETTask CreateBullet(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            if (!BulletConfigCategory.Instance.Contain(unit.TableConfigId))
            {
                Log.Error($"BulletConfig not found: tableConfigId={unit.TableConfigId}, unitConfigId={unit.ConfigId}");
                return;
            }

            BulletConfig bulletConfig = BulletConfigCategory.Instance.Get(unit.TableConfigId);
            if (string.IsNullOrEmpty(bulletConfig.Model))
            {
                Log.Error($"BulletConfig model empty: tableConfigId={unit.TableConfigId}");
                return;
            }

            string prefabAssetPath = $"Assets/Bundles/Bullet/{bulletConfig.Model}.prefab";
            ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>();
            GameObject prefab = await loader.LoadAssetAsync<GameObject>(prefabAssetPath);
            if (prefab == null)
            {
                Log.Error($"Bullet prefab not found: {prefabAssetPath}");
                return;
            }

            GlobalComponent globalComponent = scene.Root().GetComponent<GlobalComponent>();
            GameObject go = UnityEngine.Object.Instantiate(prefab, globalComponent.Unit, true);
            go.name = $"bullet_{unit.Id}_{bulletConfig.Model}";
            go.transform.position = unit.Position;
            go.transform.rotation = unit.Rotation;
            unit.AddComponent<GameObjectComponent>().GameObject = go;
            BindPickIdentity(unit, go);
            await ETTask.CompletedTask;
        }

        private async ETTask CreateMonster(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            if (!MonsterConfigCategory.Instance.Contain(unit.TableConfigId))
            {
                Log.Error($"MonsterConfig not found: tableConfigId={unit.TableConfigId}, unitConfigId={unit.ConfigId}");
                return;
            }

            MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(unit.TableConfigId);
            if (string.IsNullOrEmpty(monsterConfig.Model))
            {
                Log.Error($"MonsterConfig model empty: tableConfigId={unit.TableConfigId}");
                return;
            }

            if (!TryPrepareMonsterModel(monsterConfig, out string prefabAssetPath))
            {
                return;
            }

            ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>();
            GameObject prefab = await loader.LoadAssetAsync<GameObject>(prefabAssetPath);
            if (prefab == null)
            {
                Log.Error($"Monster prefab not found: {prefabAssetPath}");
                return;
            }

            string displayName = string.IsNullOrEmpty(unit.Name) ? monsterConfig.Model : unit.Name;
            GlobalComponent globalComponent = scene.Root().GetComponent<GlobalComponent>();
            GameObject go = UnityEngine.Object.Instantiate(prefab, globalComponent.Unit, true);
            go.name = $"monster_{unit.Id}_{displayName}";
            go.transform.position = unit.Position;
            go.transform.rotation = unit.Rotation;
            AttachMonsterViewComponents(unit, go);
            await ETTask.CompletedTask;
        }

        /// <summary>
        /// Model 为整模 prefab 名（ModelType=1），加载 Assets/Bundles/Unit/Monster/{Model}.prefab。
        /// </summary>
        private static bool TryPrepareMonsterModel(MonsterConfig monsterConfig, out string prefabAssetPath)
        {
            prefabAssetPath = null;
            if (monsterConfig.ModelType != (int)MonsterModelType.Prefab)
            {
                Log.Error($"Monster ModelType must be Prefab(1): type={monsterConfig.ModelType}, monsterConfigId={monsterConfig.Id}");
                return false;
            }

            prefabAssetPath = UnitBundlePathHelper.GetMonsterPrefabPath(monsterConfig.Model);
            return true;
        }

        private static void AttachMonsterViewComponents(Unit unit, GameObject go)
        {
            AttachRoleStyleViewComponents(unit, go);
        }

        private async ETTask CreateRobotUnitView(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            string displayName = string.IsNullOrEmpty(unit.Name) ? "Robot" : unit.Name;
            ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>();
            GameObject prefab = await loader.LoadAssetAsync<GameObject>(RobotUnitHelper.RobotViewPrefabAssetPath);
            if (prefab == null)
            {
                Log.Error($"[Robot][View] prefab not found: {RobotUnitHelper.RobotViewPrefabAssetPath}");
                return;
            }

            GlobalComponent globalComponent = scene.Root().GetComponent<GlobalComponent>();
            GameObject go = UnityEngine.Object.Instantiate(prefab, globalComponent.Unit, true);
            go.name = $"robot_{unit.Id}_{displayName}";
            go.transform.position = unit.Position;
            go.transform.rotation = unit.Rotation;
            AttachRoleStyleViewComponents(unit, go);
            await ETTask.CompletedTask;
        }

        private async ETTask CreatePlayerUnitView(Scene scene, AfterUnitCreate args)
        {
            Unit unit = args.Unit;
            Log.Info($"AfterUnitCreate_CreateUnitView type={unit.Type()} unitId={unit.Id}, name={unit.Name}, configId={unit.ConfigId}, race={unit.Race}, gender={unit.Gender}, baseExternalDisplay={unit.BaseExternalDisplay ?? string.Empty}");
            string name = string.IsNullOrEmpty(unit.Name) ? "Empty" : unit.Name;

            if (!TryResolvePlayerRolePrefab(unit, out string prefabAssetPath, out int job, out int gender))
            {
                Log.Error($"CreatePlayerUnitView: invalid role profile unitId={unit.Id}, profile={unit.BaseExternalDisplay ?? string.Empty}");
                return;
            }

            ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>();
            GameObject prefab = await loader.LoadAssetAsync<GameObject>(prefabAssetPath);
            if (prefab == null)
            {
                Log.Error($"CreatePlayerUnitView: prefab not found path={prefabAssetPath}, job={job}, gender={gender}");
                return;
            }

            GlobalComponent globalComponent = scene.Root().GetComponent<GlobalComponent>();
            GameObject go = UnityEngine.Object.Instantiate(prefab, globalComponent.Unit, true);
            NetworkCacheComponent netCache = scene.Root().GetComponent<NetworkCacheComponent>();
            bool isMainPlayerUnit = netCache != null && netCache.LoginGamePlayerId != 0 && unit.Id == netCache.LoginGamePlayerId;
            go.name = isMainPlayerUnit ? $"unit_{unit.Id}_{name}*" : $"unit_{unit.Id}_{name}";
            go.transform.position = unit.Position;
            go.transform.rotation = unit.Rotation;
            AttachPlayerViewComponents(unit, go);

            if (isMainPlayerUnit)
            {
                EventSystem.Instance.Publish(scene.Root(), new MainPlayerUnitViewCreate { Unit = unit });
            }

            await ETTask.CompletedTask;
        }

        private static bool TryResolvePlayerRolePrefab(Unit unit, out string prefabAssetPath, out int job, out int gender)
        {
            prefabAssetPath = null;
            job = 0;
            gender = unit.Gender;

            if (RoleCreateProfileHelper.TryParseProfileString(unit.BaseExternalDisplay, out ExternalDisplayAppearance profile))
            {
                job = profile.Job;
                if (profile.Gender > 0)
                {
                    gender = profile.Gender;
                }

                if (profile.Race > 0)
                {
                    unit.Race = profile.Race;
                }
            }
            else if (gender <= 0)
            {
                gender = ExternalDisplayHelper.DefaultGender;
            }

            if (job <= 0)
            {
                job = JobConfigHelper.GetDefaultJobId();
            }
            else
            {
                job = JobConfigHelper.NormalizeJobId(job);
            }

            return RoleModelPrefabHelper.TryGetPrefabAssetPath(job, gender, out prefabAssetPath);
        }

        private static void AttachPlayerViewComponents(Unit unit, GameObject go)
        {
            AttachRoleStyleViewComponents(unit, go);
        }

        /// <summary>
        /// 玩家与怪物共用：2D 帧动画或 3D Animator，与 MoveStart/Cast 等视图事件一致。
        /// </summary>
        private static void AttachRoleStyleViewComponents(Unit unit, GameObject go)
        {
            unit.AddComponent<GameObjectComponent>().GameObject = go;
            if (go.GetComponentInChildren<FrameSheetAnimPlayer>() != null)
            {
                unit.AddComponent<Avatar2DComponent>();
                unit.AddComponent<Animator2DComponent>();
            }
            else if (UnitViewAnimatorHelper.TryGetRoleAnimator(go, out _))
            {
                unit.AddComponent<AnimatorComponent>();
            }

            unit.AddComponent<MountComponent>();
            unit.AddComponent<UnitTopUIComponent>();
            BindPickIdentity(unit, go);
        }

        private static void BindPickIdentity(Unit unit, GameObject go)
        {
            PickLogicColliderHelper.ApplyUnitPickColliders(go);
            PickIdentity pick = go.GetComponent<PickIdentity>();
            if (pick == null)
            {
                pick = go.AddComponent<PickIdentity>();
            }

            pick.BindRuntime(
                unit.Id,
                (byte)unit.Type(),
                unit.ConfigId,
                unit.TableConfigId,
                unit.Race,
                unit.Gender,
                unit.TeamId,
                unit.OwnerId,
                ResolvePickDisplayName(unit));
        }

        private static string ResolvePickDisplayName(Unit unit)
        {
            if (!string.IsNullOrEmpty(unit.Name))
            {
                return unit.Name;
            }

            switch (unit.Type())
            {
                case UnitType.Monster:
                {
                    if (unit.TableConfigId > 0 && MonsterConfigCategory.Instance.Contain(unit.TableConfigId))
                    {
                        MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(unit.TableConfigId);
                        if (!string.IsNullOrEmpty(monsterConfig.Model))
                        {
                            return monsterConfig.Model;
                        }
                    }

                    return "Monster";
                }
                case UnitType.Robot:
                    return "Robot";
                case UnitType.Player:
                    return "Player";
                case UnitType.Bullet:
                {
                    if (unit.TableConfigId > 0 && BulletConfigCategory.Instance.Contain(unit.TableConfigId))
                    {
                        BulletConfig bulletConfig = BulletConfigCategory.Instance.Get(unit.TableConfigId);
                        if (!string.IsNullOrEmpty(bulletConfig.Model))
                        {
                            return bulletConfig.Model;
                        }
                    }

                    return "Bullet";
                }
                default:
                    return unit.Type().ToString();
            }
        }
    }
}