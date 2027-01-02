namespace ET.Client
{
    [FriendOf(typeof(UISkillOperationComponent))]
    [FriendOf(typeof(ClientSkillStatusComponent))]
    public static class UISkillOperationCooldownHelper
    {
        private const int UiSlotCount = 4;

        public static void SyncCooldownMasksFromUnit(UISkillOperationComponent self)
        {
            if (self == null || self.IsDisposed)
            {
                return;
            }

            Unit unit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
            if (unit == null || unit.IsDisposed)
            {
                return;
            }

            UISkillOperationSlotHelper.RefreshCooldownMasks(self, unit);
            RestartMaskTick(self, unit);
        }

        /// <summary>装配/卸装后按新 SkillId 重算遮罩，并重启 Tick（避免沿用上一技能的 CD 循环）。</summary>
        public static void RestartMaskTick(UISkillOperationComponent self, Unit unit)
        {
            StopMaskTick(self);
            EnsureMaskTickRunning(self, unit);
        }

        public static void EnsureMaskTickRunning(UISkillOperationComponent self, Unit unit)
        {
            if (!AnyBarSlotOnCooldown(self, unit))
            {
                StopMaskTick(self);
                return;
            }

            if (self.CooldownMaskTickCancel != null && !self.CooldownMaskTickCancel.IsDispose())
            {
                return;
            }

            ETCancellationToken cancel = new ETCancellationToken();
            self.CooldownMaskTickCancel = cancel;
            CooldownMaskTickAsync(self, cancel).Coroutine();
        }

        public static void StopMaskTick(UISkillOperationComponent self)
        {
            if (self == null)
            {
                return;
            }

            if (self.CooldownMaskTickCancel != null && !self.CooldownMaskTickCancel.IsDispose())
            {
                self.CooldownMaskTickCancel.Cancel();
            }

            self.CooldownMaskTickCancel = null;
        }

        private static bool AnyBarSlotOnCooldown(UISkillOperationComponent self, Unit unit)
        {
            ClientSkillStatusComponent skillStatus = unit?.GetComponent<ClientSkillStatusComponent>();
            if (skillStatus == null)
            {
                return false;
            }

            for (int i = 0; i < UiSlotCount; i++)
            {
                int skillConfigId = self.SlotSkillConfigIds[i];
                if (skillStatus.TryGetCoolDownMaskFill(skillConfigId, out _))
                {
                    return true;
                }
            }

            return false;
        }

        private static async ETTask CooldownMaskTickAsync(UISkillOperationComponent self, ETCancellationToken cancel)
        {
            TimerComponent timer = self.Root().GetComponent<TimerComponent>();
            if (timer == null)
            {
                return;
            }

            try
            {
                while (!self.IsDisposed && !cancel.IsDispose())
                {
                    Unit unit = UnitHelper.GetMyUnitFromCurrentScene(self.Scene());
                    if (unit == null || unit.IsDisposed)
                    {
                        break;
                    }

                    UISkillOperationSlotHelper.RefreshCooldownMasks(self, unit);
                    if (!AnyBarSlotOnCooldown(self, unit))
                    {
                        break;
                    }

                    await timer.WaitFrameAsync(cancel);
                }
            }
            catch (System.OperationCanceledException)
            {
            }
            finally
            {
                if (self != null && !self.IsDisposed && self.CooldownMaskTickCancel == cancel)
                {
                    self.CooldownMaskTickCancel = null;
                }
            }
        }
    }
}