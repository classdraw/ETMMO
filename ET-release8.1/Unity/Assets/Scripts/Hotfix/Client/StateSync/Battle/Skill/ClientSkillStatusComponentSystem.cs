namespace ET.Client
{
    [EntitySystemOf(typeof(ClientSkillStatusComponent))]
    [FriendOf(typeof(ClientSkillStatusComponent))]
    [FriendOf(typeof(ClientCastComponent))]
    [FriendOf(typeof(ClientCast))]
    public static partial class ClientSkillStatusComponentSystem
    {
        public const int DefaultSkillLevel = 1;

        [EntitySystem]
        private static void Awake(this ClientSkillStatusComponent self)
        {
        }

        [EntitySystem]
        private static void Destroy(this ClientSkillStatusComponent self)
        {
            self.CurrentSkillCastInstanceId = default;
            self.CoolDownEndTimes.Clear();
            self.CoolDownStartTimes.Clear();
            self.SkillLevels.Clear();
            self.EquippedSlots.Clear();
        }

        public static int GetSkillLevel(this ClientSkillStatusComponent self, int skillConfigId)
        {
            if (self == null || self.IsDisposed || skillConfigId <= 0)
            {
                return 0;
            }

            return self.SkillLevels.TryGetValue(skillConfigId, out int level) && level >= DefaultSkillLevel ? level : 0;
        }

        public static void ApplySkillLevels(this ClientSkillStatusComponent self, System.Collections.Generic.Dictionary<int, int> skillLevels)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            self.SkillLevels.Clear();
            if (skillLevels == null || skillLevels.Count == 0)
            {
                return;
            }

            foreach (System.Collections.Generic.KeyValuePair<int, int> kv in skillLevels)
            {
                self.SetSkillLevel(kv.Key, kv.Value);
            }
        }

        public static void SetSkillLevel(this ClientSkillStatusComponent self, int skillConfigId, int level)
        {
            if (self == null || self.IsDisposed || skillConfigId <= 0)
            {
                return;
            }

            if (level < DefaultSkillLevel)
            {
                self.SkillLevels.Remove(skillConfigId);
                return;
            }

            self.SkillLevels[skillConfigId] = level;
        }

        /// <summary>
        /// 施法期间是否拦截服务端寻路：无当前行为技能不拦；当前行为技能 Type==2（位移）不拦；Type==1 拦。
        /// </summary>
        public static bool BlocksMoveWhileCasting(this Unit unit)
        {
            if (unit == null || unit.IsDisposed)
            {
                return false;
            }

            ClientCastComponent castComponent = unit.GetComponent<ClientCastComponent>();
            if (castComponent == null || castComponent.IsDisposed || !castComponent.IsCasting())
            {
                return false;
            }

            ClientSkillStatusComponent skillStatus = unit.GetComponent<ClientSkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed || skillStatus.CurrentSkillCastInstanceId == 0)
            {
                return false;
            }

            ClientCast currentCast = castComponent.Get(skillStatus.CurrentSkillCastInstanceId);
            if (currentCast == null || currentCast.IsDisposed)
            {
                return false;
            }

            return currentCast.Config.Type != (int)CastType.Displacement;
        }

        public static void ApplyCoolDownChange(this ClientSkillStatusComponent self, M2C_CoolDownChange message)
        {
            if (self == null || self.IsDisposed || message == null)
            {
                return;
            }

            int count = message.SkillConfigIds.Count;
            long now = TimeInfo.Instance.ServerFrameTime();
            for (int i = 0; i < count; i++)
            {
                int skillConfigId = message.SkillConfigIds[i];
                long coolDownEndTime = message.CoolDownTimes[i];
                long coolDownStartTime = message.CoolDownStartTimes[i];
                if (skillConfigId <= 0 || coolDownEndTime <= 0 || coolDownEndTime < now)
                {
                    self.CoolDownEndTimes.Remove(skillConfigId);
                    self.CoolDownStartTimes.Remove(skillConfigId);
                    continue;
                }

                self.CoolDownEndTimes[skillConfigId] = coolDownEndTime;
                self.CoolDownStartTimes[skillConfigId] = coolDownStartTime;
            }
        }

        /// <param name="skillConfigId">SkillConfig.Id。</param>
        public static bool IsCoolDown(this ClientSkillStatusComponent self, int skillConfigId)
        {
            if (self == null || self.IsDisposed || skillConfigId <= 0)
            {
                return false;
            }

            if (!SkillConfigLookup.ConfigHasCoolDown(skillConfigId))
            {
                return false;
            }

            if (!self.CoolDownEndTimes.TryGetValue(skillConfigId, out long coolDownEndTime))
            {
                return false;
            }

            return TimeInfo.Instance.ServerFrameTime() <= coolDownEndTime;
        }

        /// <summary>战斗栏 CD 遮罩填充比（0=无遮罩）；无配表 CD 的技能恒为 false。</summary>
        public static bool TryGetCoolDownMaskFill(this ClientSkillStatusComponent self, int skillConfigId, out float fill)
        {
            fill = 0f;
            if (self == null || self.IsDisposed || !SkillConfigLookup.ConfigHasCoolDown(skillConfigId))
            {
                return false;
            }

            if (!self.CoolDownEndTimes.TryGetValue(skillConfigId, out long endTime))
            {
                return false;
            }

            long now = TimeInfo.Instance.ServerFrameTime();
            if (endTime <= now)
            {
                return false;
            }

            self.CoolDownStartTimes.TryGetValue(skillConfigId, out long startTime);
            long total = endTime - startTime;
            fill = total > 0 ? (float)(endTime - now) / total : 1f;
            if (fill < 0f)
            {
                fill = 0f;
            }
            else if (fill > 1f)
            {
                fill = 1f;
            }

            return fill > 0.0001f;
        }

        public static int GetEquippedSkill(this ClientSkillStatusComponent self, int slotIndex)
        {
            if (self == null || self.IsDisposed || slotIndex < 0)
            {
                return 0;
            }

            return self.EquippedSlots.TryGetValue(slotIndex, out int skillConfigId) ? skillConfigId : 0;
        }

        public static void ApplyEquippedSlots(this ClientSkillStatusComponent self,
            System.Collections.Generic.Dictionary<int, int> equippedSlots)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            self.EquippedSlots.Clear();
            if (equippedSlots == null || equippedSlots.Count == 0)
            {
                return;
            }

            foreach (System.Collections.Generic.KeyValuePair<int, int> kv in equippedSlots)
            {
                if (kv.Key < 0 || kv.Key >= SkillEquipDefine.MaxSlotCount || kv.Value <= 0)
                {
                    continue;
                }

                self.EquippedSlots[kv.Key] = kv.Value;
            }
        }
    }
}
