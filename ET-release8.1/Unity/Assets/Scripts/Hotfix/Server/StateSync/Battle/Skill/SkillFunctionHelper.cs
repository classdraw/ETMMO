namespace ET.Server
{
    /// <summary>
    /// 配置表 Function 调度。
    /// Check/Consume 走 ErrorCode，仅 0 为成功；<see cref="RunFunc(Unit,int,int[],int)"/> 直接返回 Function 的 int。
    /// </summary>
    public static class SkillFunctionHelper
    {
        /// <summary>
        /// 配置表是否填写了 Function：null/空数组或首项≤0 视为未配置（无 CheckFunc、无 ConsumeFunc 的技能）。
        /// </summary>
        public static bool IsFuncConfigured(float[] funcArgs)
        {
            return funcArgs != null && funcArgs.Length > 0 && (int)funcArgs[0] > 0;
        }

        /// <summary>执行 Function 并返回原始 int。keyIndex 为函数编号在 args 中的下标，不做 ErrorCode 判断。</summary>
        /// <param name="skillConfigLevel">Buff 等上下文已快照的施法等级；&lt;1 时由 Function 内从 SkillStatus 读取。</param>
        public static int RunFunc(Unit unit, int skillConfigId, int[] funcArgs, int keyIndex, int skillConfigLevel = 0)
        {
            return Invoke(unit, skillConfigId, funcArgs, keyIndex, 0, skillConfigLevel);
        }

        private static int RunFunc(Unit unit, int skillConfigId, float[] funcArgs, string logTag)
        {
            if (!IsFuncConfigured(funcArgs))
            {
                return ErrorCode.ERR_Success;
            }

            if (unit == null || unit.IsDisposed)
            {
                return ErrorCode.ERR_CastPreUnitIsNull;
            }

            int functionKey = (int)funcArgs[0];
            int err = Invoke(unit, skillConfigId, funcArgs, 0, ErrorCode.ERR_CastSkillError);
            if (err != ErrorCode.ERR_Success)
            {
                Log.Console($"[Skill{logTag}] 失败 unitId={unit.Id} skillId={skillConfigId} func={functionKey} err={err}");
            }

            return err;
        }

        private static int Invoke(Unit unit, int skillConfigId, float[] funcArgs, int keyIndex, int fallback)
        {
            if (funcArgs == null || keyIndex < 0 || funcArgs.Length <= keyIndex)
            {
                return fallback;
            }

            if (unit == null || unit.IsDisposed)
            {
                return fallback;
            }

            int functionKey = (int)funcArgs[keyIndex];
            return Evaluate(functionKey, unit, skillConfigId, funcArgs, fallback);
        }

        private static int Invoke(Unit unit, int skillConfigId, int[] funcArgs, int keyIndex, int fallback, int skillConfigLevel = 0)
        {
            if (funcArgs == null || keyIndex < 0 || funcArgs.Length <= keyIndex)
            {
                return fallback;
            }

            if (unit == null || unit.IsDisposed)
            {
                return fallback;
            }

            return Evaluate(funcArgs[keyIndex], unit, skillConfigId, funcArgs, fallback, skillConfigLevel);
        }

        /// <summary><see cref="SkillConfig.CheckFunc"/>，仅校验不消耗；未配置则直接成功。</summary>
        public static int ValidateCheckFunc(Unit unit, int skillConfigId, float[] checkFunc)
        {
            return RunFunc(unit, skillConfigId, checkFunc, "CheckFunc");
        }

        /// <summary>仅校验 <see cref="SkillConfig.ConsumeFunc"/> 是否足够，不扣资源。</summary>
        /// <param name="skillConfigLevel">已解析的 SkillConfig 等级；&lt;1 时 Function 内按 skillConfigId 读取。</param>
        public static int ValidateConsumeFunc(Unit unit, int skillConfigId, float[] consumeFunc, int skillConfigLevel = 0)
        {
            return InvokeConsumeFunc(unit, skillConfigId, consumeFunc, applyConsume: false, skillConfigLevel);
        }

        /// <summary>执行 <see cref="SkillConfig.ConsumeFunc"/>，成功则真实扣资源；未配置则直接成功。</summary>
        public static int ApplyConsumeFunc(Unit unit, int skillConfigId, float[] consumeFunc, int skillConfigLevel = 0)
        {
            return InvokeConsumeFunc(unit, skillConfigId, consumeFunc, applyConsume: true, skillConfigLevel);
        }

        private static int InvokeConsumeFunc(Unit unit, int skillConfigId, float[] consumeFunc, bool applyConsume, int skillConfigLevel)
        {
            if (!IsFuncConfigured(consumeFunc))
            {
                return ErrorCode.ERR_Success;
            }

            if (unit == null || unit.IsDisposed)
            {
                return ErrorCode.ERR_CastPreUnitIsNull;
            }

            int key = (int)consumeFunc[0];
            int err = EvaluateConsume(key, unit, skillConfigId, consumeFunc, applyConsume, skillConfigLevel);
            if (err != ErrorCode.ERR_Success && applyConsume)
            {
                Log.Console(
                    $"[SkillConsume] 失败 unitId={unit.Id} skillId={skillConfigId} level={skillConfigLevel} func={key} err={err}");
            }

            return err;
        }

        private static int EvaluateConsume(int key, Unit unit, int skillConfigId, float[] args, bool applyConsume, int skillConfigLevel)
        {
            switch (key)
            {
                case 100:
                    return SkillFunctionCode.Function100(unit, skillConfigId, args, applyConsume, skillConfigLevel);
                case 101:
                    return SkillFunctionCode.Function101(unit, skillConfigId, args, applyConsume, skillConfigLevel);
                default:
                    return RunFunc(unit, skillConfigId, args, "ConsumeFunc");
            }
        }

        /// <summary>skillConfigId 为 SkillConfig.Id；返回值即 ErrorCode。</summary>
        public static int Evaluate(int key, Unit unit, int skillConfigId, float[] args, int defaultError = ErrorCode.ERR_CastSkillError)
        {
            if (unit == null || unit.IsDisposed)
            {
                Log.Warning($"[SkillFunction] Evaluate Unit 无效: key={key}");
                return defaultError;
            }

            args ??= System.Array.Empty<float>();

            switch (key)
            {
                case 100:
                    return SkillFunctionCode.Function100(unit, skillConfigId, args);
                case 101:
                    return SkillFunctionCode.Function101(unit, skillConfigId, args);
                case 300:
                    return SkillFunctionCode.Function300(unit, skillConfigId, args);
                default:
                    Log.Error($"[SkillFunction] Evaluate 未实现: key={key}");
                    return defaultError;
            }
        }

        /// <summary>直接返回 Function 的 int，args 使用调用方原数组。</summary>
        public static int Evaluate(int key, Unit unit, int skillConfigId, int[] args, int defaultError = 0, int skillConfigLevel = 0)
        {
            if (unit == null || unit.IsDisposed)
            {
                Log.Warning($"[SkillFunction] Evaluate Unit 无效: key={key}");
                return defaultError;
            }

            args ??= System.Array.Empty<int>();

            switch (key)
            {
                case 500:
                    return SkillFunctionCode.Function500(unit, skillConfigId, args, skillConfigLevel);
                case 501:
                    return SkillFunctionCode.Function501(unit, skillConfigId, args, skillConfigLevel);
                default:
                    Log.Error($"[SkillFunction] Evaluate 未实现: key={key}");
                    return defaultError;
            }
        }
    }
}