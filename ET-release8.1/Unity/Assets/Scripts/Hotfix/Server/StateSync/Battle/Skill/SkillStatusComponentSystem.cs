namespace ET.Server
{
    [EntitySystemOf(typeof(SkillStatusComponent))]
    [FriendOf(typeof(SkillStatusComponent))]
    [FriendOfAttribute(typeof(ET.Server.Cast))]
    public static partial class SkillStatusComponentSystem
    {
        public const int DefaultSkillLevel = 1;

        [EntitySystem]
        private static void Awake(this ET.Server.SkillStatusComponent self)
        {

        }
        [EntitySystem]
        private static void Destroy(this ET.Server.SkillStatusComponent self)
        {
            self.ResetCurrentSkill();
            self.CoolDowns.Clear();
            self.CoolDownStartTimes.Clear();
        }

        /// <param name="skillConfigId">SkillConfig.Id；0 表示裸 Cast（子弹/AI），不校验学会与 Skill CD。</param>
        public static int CanCastSkill(this SkillStatusComponent self, int skillConfigId, bool checkLearned = false)
        {
            Unit unit = self.GetParent<Unit>();
            if (unit == null || unit.IsDisposed)
            {
                return ErrorCode.ERR_CastPreUnitIsNull;
            }

            if (!unit.IsAlive())
            {
                return ErrorCode.ERR_CastUnitDead;
            }

            NumericComponent numericComponent = unit.GetComponent<NumericComponent>();
            if (numericComponent == null)
            {
                return ErrorCode.ERR_CastPreNumericIsNull;
            }
            //禁止施法状态
            if (unit.IsForbidSkill())
            {
                return ErrorCode.ERR_CastPreForbidSkill;
            }

            if (skillConfigId <= 0)
            {
                return ErrorCode.ERR_Success;
            }

            if (checkLearned && (!self.SkillLevels.TryGetValue(skillConfigId, out int lv) || lv < DefaultSkillLevel))
            {
                return ErrorCode.ERR_CastPreSkillNotLearned;
            }

            //判断冷却状态
            if (self.CoolDowns.TryGetValue(skillConfigId, out long tarTime))
            {
                long nowTime = TimeInfo.Instance.ServerFrameTime();
                if (nowTime <= tarTime)
                {
                    return ErrorCode.ERR_CastPreCoolDown;
                }
            }

            return ErrorCode.ERR_Success;
        }

        /// <summary>写入技能 CD 与 CD 开始时间（毫秒取自 SkillConfig.CoolDown）。</summary>
        /// <param name="skillConfigId">SkillConfig.Id。</param>
        public static void SetCoolDown(this SkillStatusComponent self, int skillConfigId, int coolDownMs)
        {
            if (skillConfigId <= 0 || coolDownMs <= 0)
            {
                return;
            }

            long now = TimeInfo.Instance.ServerFrameTime();
            self.CoolDowns[skillConfigId] = now + coolDownMs;
            self.CoolDownStartTimes[skillConfigId] = now;
            CoolDownNoticeHelper.SendCoolDownChange(self.GetParent<Unit>(), skillConfigId, self.CoolDowns[skillConfigId], now);
        }

        /// <summary>GM：清除全部技能 CD，并通知客户端。</summary>
        public static int GmClearAllCoolDowns(this SkillStatusComponent self)
        {
            if (self == null || self.IsDisposed || self.CoolDowns.Count == 0)
            {
                return 0;
            }

            Unit unit = self.GetParent<Unit>();
            if (unit == null || unit.IsDisposed)
            {
                return 0;
            }

            long now = TimeInfo.Instance.ServerFrameTime();
            M2C_CoolDownChange message = M2C_CoolDownChange.Create();
            System.Collections.Generic.List<int> skillConfigIds = new System.Collections.Generic.List<int>(self.CoolDowns.Keys);
            foreach (int skillConfigId in skillConfigIds)
            {
                if (skillConfigId <= 0)
                {
                    continue;
                }

                self.CoolDowns.Remove(skillConfigId);
                self.CoolDownStartTimes.Remove(skillConfigId);
                message.SkillConfigIds.Add(skillConfigId);
                message.CoolDownTimes.Add(0);
                message.CoolDownStartTimes.Add(now);
            }

            int cleared = message.SkillConfigIds.Count;
            if (cleared > 0)
            {
                MapMessageHelper.SendClient(unit, message, NoticeClientType.Self);
            }
            else
            {
                message.Dispose();
            }

            unit.GetComponent<UnitDBSaveComponent>()?.AddChange(typeof(SkillStatusComponent));
            return cleared;
        }

        /// <summary>
        /// 行为技能（UnBreakTime>=0）开始释放时写入 CurrentSkill；附属技能不写入（CD 见 SetCoolDown，施法时间见 Cast.StartTime）。
        /// </summary>
        public static void BeginCurrentSkill(this SkillStatusComponent self, Cast cast)
        {
            if (!CastSkillKind.IsBehaviorSkill(cast))
            {
                return;
            }

            self.CurrentSkillCastInstanceId = cast.Id;
            self.CurrentSkillCastID = cast.ConfigId;
            self.CurrentSkillStartTime = cast.StartTime;
            self.CurrentSkillStatus = SkillStatusType.Running;
        }

        /// <summary>
        /// 行为技能结束或打断时清空 CurrentSkill；附属技能结束不影响 CurrentSkill。
        /// </summary>
        public static void ClearCurrentSkill(this SkillStatusComponent self, Cast cast)
        {
            if (!CastSkillKind.IsBehaviorSkill(cast))
            {
                return;
            }

            if (self.CurrentSkillCastInstanceId != cast.Id)
            {
                return;
            }

            self.ResetCurrentSkill();
        }

        public static void ResetCurrentSkill(this SkillStatusComponent self)
        {
            self.CurrentSkillCastInstanceId = default;
            self.CurrentSkillCastID = default;
            self.CurrentSkillStartTime = default;
            self.CurrentSkillStatus = SkillStatusType.New;
        }

        public static int GetSkillLevel(this SkillStatusComponent self, int skillConfigId)
        {
            if (skillConfigId <= 0)
            {
                return 0;
            }

            return self.SkillLevels.TryGetValue(skillConfigId, out int level) && level >= DefaultSkillLevel ? level : 0;
        }

        /// <summary>
        /// 在已学技能（<see cref="SkillStatusComponent.SkillLevels"/>）中反查：哪个 skillId 的 CastId 数组包含 <paramref name="castConfigId"/>。
        /// </summary>
        public static bool TryGetLearnedSkillIdByCastId(this SkillStatusComponent self, int castConfigId, out int skillConfigId)
        {
            skillConfigId = 0;
            if (self == null || self.IsDisposed || castConfigId <= 0)
            {
                return false;
            }

            int matchCount = 0;
            foreach (System.Collections.Generic.KeyValuePair<int, int> kv in self.SkillLevels)
            {
                if (kv.Value < DefaultSkillLevel)
                {
                    continue;
                }

                int learnedSkillId = kv.Key;
                if (!SkillConfigCategory.Instance.Contain(learnedSkillId))
                {
                    continue;
                }

                SkillConfig skillConfig = SkillConfigCategory.Instance.Get(learnedSkillId);
                if (!SkillConfigLookup.SkillConfigContainsCastId(skillConfig, castConfigId))
                {
                    continue;
                }

                if (matchCount > 0)
                {
                    Log.Error(
                        $"[Skill] 单位 {self.GetParent<Unit>()?.Id} 已学技能中 CastId={castConfigId} 对应多个 skillId（{skillConfigId} 与 {learnedSkillId}）");
                }

                skillConfigId = learnedSkillId;
                matchCount++;
            }

            return matchCount == 1;
        }

        /// <summary>玩家技能 Cast：用 <see cref="ET.Server.Cast.SkillConfigId"/> + <see cref="GetSkillLevel"/>。</summary>
        public static int GetSkillLevelForCast(this SkillStatusComponent self, Cast cast)
        {
            if (self == null || self.IsDisposed || cast == null || cast.IsDisposed || cast.SkillConfigId <= 0)
            {
                return 0;
            }

            return self.GetSkillLevel(cast.SkillConfigId);
        }

        public static void SetSkillLevel(this SkillStatusComponent self, int skillConfigId, int level)
        {
            if (skillConfigId <= 0)
            {
                return;
            }

            if (level < DefaultSkillLevel)
            {
                level = DefaultSkillLevel;
            }

            if (self.SkillLevels.TryGetValue(skillConfigId, out int oldLevel) && oldLevel == level)
            {
                return;
            }

            self.SkillLevels[skillConfigId] = level;
            Unit unit = self.GetParent<Unit>();
            unit?.GetComponent<UnitDBSaveComponent>()?.AddChange(typeof(SkillStatusComponent));
        }

        public static int GetEquippedSkill(this SkillStatusComponent self, int slotIndex)
        {
            if (self == null || self.IsDisposed || slotIndex < 0)
            {
                return 0;
            }

            return self.EquippedSlots.TryGetValue(slotIndex, out int skillConfigId) ? skillConfigId : 0;
        }

        public static void ApplyEquippedSlots(this SkillStatusComponent self, System.Collections.Generic.Dictionary<int, int> equippedSlots)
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

