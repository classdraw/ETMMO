using UnityEngine;

namespace ET
{
    /// <summary>
    /// 挂在可被射线/点击命中的物体根节点（Collider 可在子节点）：从 <see cref="GameObject"/> 反查 unitId 等身份。
    /// 运行时单位在 CreateUnitView 时写入；场景静态物可在 Inspector 预填。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/Pick Identity")]
    public class PickIdentity : MonoBehaviour
    {
        [Tooltip("逻辑单位 Id（ET Unit.Id）。运行时生成由 CreateUnitView 写入。")]
        public long unitId;

        [Tooltip("与 ET UnitType 数值一致；0 表示未设置或非 Unit。")]
        public byte unitType;

        [Tooltip("UnitConfig.Id")]
        public int configId;

        [Tooltip("MonsterConfig / BulletConfig 等配表 Id；玩家一般为 0。")]
        public int tableConfigId;

        public int race;
        public int gender;

        [Tooltip("队伍 Id；0 无队伍。")]
        public long teamId;

        [Tooltip("主人 UnitId；召唤物/宠物/子弹等。")]
        public long ownerId;

        [Tooltip("显示名或备注，便于调试与 UI。")]
        public string displayName;

        [Tooltip("为 true 表示已由运行时 Bind 覆盖。")]
        public bool runtimeBound;

        /// <summary>从命中 GO 或父级获取身份组件（适配 Collider 在子网格上）。</summary>
        public static bool TryGet(GameObject from, out PickIdentity identity)
        {
            identity = null;
            if (from == null)
            {
                return false;
            }

            PickIdentity[] picks = from.GetComponentsInParent<PickIdentity>(true);
            for (int i = 0; i < picks.Length; i++)
            {
                PickIdentity pick = picks[i];
                if (pick != null && pick.runtimeBound)
                {
                    identity = pick;
                    return true;
                }
            }

            for (int i = 0; i < picks.Length; i++)
            {
                PickIdentity pick = picks[i];
                if (pick != null && pick.HasUnitId)
                {
                    identity = pick;
                    return true;
                }
            }

            return false;
        }

        public static bool TryGet(Component from, out PickIdentity identity)
        {
            identity = null;
            if (from == null)
            {
                return false;
            }

            return TryGet(from.gameObject, out identity);
        }

        /// <summary>创建单位视图时调用，将 Entity 身份写到 GO 上供点击读取。</summary>
        public void BindRuntime(
            long id,
            byte type,
            int unitConfigId,
            int tableId,
            int unitRace,
            int unitGender,
            long unitTeamId,
            long unitOwnerId,
            string name)
        {
            unitId = id;
            unitType = type;
            configId = unitConfigId;
            tableConfigId = tableId;
            race = unitRace;
            gender = unitGender;
            teamId = unitTeamId;
            ownerId = unitOwnerId;
            displayName = string.IsNullOrEmpty(name) ? null : name;
            runtimeBound = true;
        }

        public bool HasUnitId => unitId != 0;

        /// <summary>逐字段拼接，便于点击调试打印。</summary>
        public string FormatDetails()
        {
            return "PickIdentity {\n"
                   + $"  unitId = {unitId}\n"
                   + $"  unitType = {unitType}\n"
                   + $"  configId = {configId}\n"
                   + $"  tableConfigId = {tableConfigId}\n"
                   + $"  race = {race}\n"
                   + $"  gender = {gender}\n"
                   + $"  teamId = {teamId}\n"
                   + $"  ownerId = {ownerId}\n"
                   + $"  displayName = {displayName ?? string.Empty}\n"
                   + $"  runtimeBound = {runtimeBound}\n"
                   + "}";
        }

        public override string ToString()
        {
            return $"unitId={unitId}, unitType={unitType}, configId={configId}, tableConfigId={tableConfigId}, "
                   + $"race={race}, gender={gender}, teamId={teamId}, ownerId={ownerId}, displayName={displayName ?? string.Empty}, runtimeBound={runtimeBound}";
        }
    }
}