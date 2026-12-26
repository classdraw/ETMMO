using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(Cast))]
    [FriendOf(typeof(CastComponent))]
    [FriendOf(typeof(SkillStatusComponent))]
    public static class CastHelper
    {
        /// <param name="skillConfigIdHint">已知的 SkillConfig.Id（玩家入口/父 Cast 继承）；0 则按 castConfigId 反查。</param>
        public static Cast Create(this Unit caster, int castConfigId, long inputUnitId, float3 inputPos, int skillConfigIdHint = 0)
        {
            var castComponent = caster.GetComponent<CastComponent>();
            if (castComponent==null)
            {
                return null;
            }
            
            Cast cast = castComponent.Create(castConfigId);
            cast.Caster = caster;
            cast.InputUnitId = inputUnitId;
            cast.InputPos = inputPos;
            cast.SkillConfigId = ResolveSkillConfigId(caster, castConfigId, skillConfigIdHint);
            return cast;
        }

        /// <summary>hint（须属于该 skill 的 CastId）→ 施法者已学 skill → 配表（一 Cast 一 Skill）。</summary>
        public static int ResolveSkillConfigId(Unit caster, int castConfigId, int skillConfigIdHint = 0)
        {
            if (skillConfigIdHint > 0 && TryValidateSkillCastBinding(skillConfigIdHint, castConfigId))
            {
                return skillConfigIdHint;
            }

            if (skillConfigIdHint > 0)
            {
                Log.Error(
                    $"[Cast] SkillConfigId hint={skillConfigIdHint} 与 castConfigId={castConfigId} 不匹配或 skill 不存在，改走反查");
            }

            if (caster != null && !caster.IsDisposed)
            {
                SkillStatusComponent skillStatus = caster.GetComponent<SkillStatusComponent>();
                if (skillStatus != null && !skillStatus.IsDisposed
                    && skillStatus.TryGetLearnedSkillIdByCastId(castConfigId, out int learnedSkillId))
                {
                    return learnedSkillId;
                }
            }

            if (SkillConfigLookup.TryGetSkillIdByCastId(castConfigId, out int mappedSkillId))
            {
                return mappedSkillId;
            }

            return 0;
        }

        /// <summary>hint 须为合法 Skill，且 castConfigId 在其 CastId 列表中（或 castConfigId 未指定时仅校验 skill 存在）。</summary>
        public static bool TryValidateSkillCastBinding(int skillConfigId, int castConfigId)
        {
            if (skillConfigId <= 0 || !SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return false;
            }

            if (castConfigId <= 0)
            {
                return true;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            return SkillConfigLookup.SkillConfigContainsCastId(skillConfig, castConfigId);
        }

        /// <summary>
        /// 新技能释放前处理当前施法：UnBreakTime==-1 的技能不参与打断且不会被打断；
        /// UnBreakTime>=0 的技能需判断不可打断时间，可打断则发送 M2C_CastBreak。
        /// </summary>
        public static int TryBreakCastingBeforeCast(this Unit unit)
        {
            CastComponent castComponent = unit.GetComponent<CastComponent>();
            if (castComponent == null || castComponent.IsDisposed)
            {
                return ErrorCode.ERR_Success;
            }

            long now = TimeInfo.Instance.ServerFrameTime();
            using ListComponent<Cast> breakList = ListComponent<Cast>.Create();

            foreach (Entity entity in castComponent.Children.Values)
            {
                if (entity is not Cast casting || casting.IsDisposed)
                {
                    continue;
                }

                if (CastSkillKind.IsAttachedSkill(casting))
                {
                    continue;
                }

                int unBreakTime = casting.GetRuntimeUnBreakTime();

                if (casting.StartTime <= 0)
                {
                    Log.Console($"[Cast] 玩家 {unit.Id} 技能 {casting.Id}({casting.ConfigId}) 不可打断，技能尚未开始");
                    return ErrorCode.ERR_CastCasting;
                }

                long unBreakEndTime = casting.StartTime + unBreakTime;
                if (now < unBreakEndTime)
                {
                    Log.Console($"[Cast] 玩家 {unit.Id} 技能 {casting.Id}({casting.ConfigId}) 不可打断，剩余 {unBreakEndTime - now}ms");
                    return ErrorCode.ERR_CastCasting;
                }

                breakList.Add(casting);
            }

            foreach (Cast casting in breakList)
            {
                Log.Console($"[Cast] 玩家 {unit.Id} 打断技能 {casting.Id}({casting.ConfigId})，已施法 {now - casting.StartTime}ms，UnBreakTime={casting.GetRuntimeUnBreakTime()}ms");
                casting.CastBreak();
            }

            return ErrorCode.ERR_Success;
        }

        /// <summary>
        /// 常规输入创建技能（子弹、AI、Action 等裸 Cast）。
        /// </summary>
        /// <param name="skillConfigIdHint">父 Cast 继承或外部已知的 SkillConfig.Id。</param>
        public static int CreateAndCast(this Unit caster,int castConfigId,long inputUnitId,float3 inputPos,bool needStop,List<long> targets = null,bool checkLearned = false,int skillConfigIdHint = 0)
        {
            SkillStatusComponent skillStatus = caster.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                return ErrorCode.ERR_CastSkillError;
            }

            int skillConfigId = ResolveSkillConfigId(caster, castConfigId, skillConfigIdHint);
            if (skillConfigId <= 0)
            {
                Log.Error($"[Cast] CreateAndCast 失败：CastId={castConfigId} 未绑定 SkillConfig，须配表保证一 Cast 一 Skill");
                return ErrorCode.ERR_CastConfigError;
            }

            int err = skillStatus.CanCastSkill(skillConfigId, checkLearned);
            if (err != ErrorCode.ERR_Success)
            {
                return err;
            }

            if (!CastConfigCategory.Instance.Contain(castConfigId))
            {
                return ErrorCode.ERR_CastArgsError;
            }

            Cast cast = caster.Create(castConfigId,inputUnitId, inputPos, skillConfigId);
            if (cast==null)
            {
                return ErrorCode.ERR_CastSkillError;
            }

            if (cast.SkillConfigId <= 0)
            {
                Log.Error($"[Cast] CreateAndCast Cast 实例无 SkillConfigId castConfigId={castConfigId}");
                cast.Dispose();
                return ErrorCode.ERR_CastConfigError;
            }

            if (targets != null && targets.Count > 0)
            {
                cast.Targets.AddRange(targets);
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            int skillLevel = skillStatus.GetSkillLevel(skillConfigId);
            if (SkillFunctionHelper.IsFuncConfigured(skillConfig.CheckFunc))
            {
                err = SkillFunctionHelper.ValidateCheckFunc(caster, skillConfigId, skillConfig.CheckFunc);
                if (err != ErrorCode.ERR_Success)
                {
                    cast.Dispose();
                    return err;
                }
            }

            err = cast.RefreshTargets();
            if (err != ErrorCode.ERR_Success)
            {
                cast.Dispose();
                return err;
            }

            if (SkillFunctionHelper.IsFuncConfigured(skillConfig.ConsumeFunc))
            {
                err = SkillFunctionHelper.ValidateConsumeFunc(caster, skillConfigId, skillConfig.ConsumeFunc, skillLevel);
                if (err != ErrorCode.ERR_Success)
                {
                    cast.Dispose();
                    return err;
                }

                err = SkillFunctionHelper.ApplyConsumeFunc(caster, skillConfigId, skillConfig.ConsumeFunc, skillLevel);
                if (err != ErrorCode.ERR_Success)
                {
                    cast.Dispose();
                    return err;
                }
            }

            if (needStop)
            {
                caster.Stop(MoveStopError.CastOrClientStop);
            }

            err = cast.Cast(refreshTargets: false);
            if (err != ErrorCode.ERR_Success)
            {
                cast.Dispose();
                return err;
            }

            ApplySkillCoolDownAfterBehaviorCast(skillStatus, skillConfigId, cast);
            return ErrorCode.ERR_Success;
        }

        /// <summary>
        /// 玩家/GM 外围施法：入参为 <see cref="SkillConfig"/> Id；内部解析 Cast 后走 Cast 流程。
        /// </summary>
        public static int CreateAndCastBySkill(this Unit caster, int skillConfigId, long inputUnitId, float3 inputPos, bool needStop,
            List<long> targets = null, bool checkLearned = false)
        {
            if (!SkillConfigCategory.Instance.Contain(skillConfigId))
            {
                return ErrorCode.ERR_CastArgsError;
            }

            SkillStatusComponent skillStatus = caster.GetComponent<SkillStatusComponent>();
            if (skillStatus == null || skillStatus.IsDisposed)
            {
                return ErrorCode.ERR_CastSkillError;
            }

            int err = SkillConfigHelper.TryResolveCastOnSkillInput(caster, skillConfigId, inputUnitId, out int castConfigId);
            if (err != ErrorCode.ERR_Success)
            {
                return err;
            }

            if (!TryValidateSkillCastBinding(skillConfigId, castConfigId))
            {
                Log.Error($"[Skill] 解析 Cast 不属于 skillId={skillConfigId} castConfigId={castConfigId}");
                return ErrorCode.ERR_CastConfigError;
            }

            err = skillStatus.CanCastSkill(skillConfigId, checkLearned);
            if (err != ErrorCode.ERR_Success)
            {
                Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=CanCastSkill err={err}");
                return err;
            }

            SkillConfig skillConfig = SkillConfigCategory.Instance.Get(skillConfigId);
            int skillLevel = skillStatus.GetSkillLevel(skillConfigId);
            if (SkillFunctionHelper.IsFuncConfigured(skillConfig.CheckFunc))
            {
                err = SkillFunctionHelper.ValidateCheckFunc(caster, skillConfigId, skillConfig.CheckFunc);
                if (err != ErrorCode.ERR_Success)
                {
                    Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=CheckFunc err={err}");
                    return err;
                }
            }

            Cast cast = caster.Create(castConfigId, inputUnitId, inputPos, skillConfigId);
            if (cast == null)
            {
                Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=CreateCast");
                return ErrorCode.ERR_CastSkillError;
            }

            if (cast.SkillConfigId <= 0)
            {
                Log.Error($"[Skill] CreateAndCastBySkill Cast 无 SkillConfigId skillId={skillConfigId} castConfigId={castConfigId}");
                cast.Dispose();
                return ErrorCode.ERR_CastConfigError;
            }

            if (targets != null && targets.Count > 0)
            {
                cast.Targets.AddRange(targets);
            }

            err = cast.RefreshTargets();
            if (err != ErrorCode.ERR_Success)
            {
                cast.Dispose();
                Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=RefreshTargets err={err}");
                return err;
            }

            if (SkillFunctionHelper.IsFuncConfigured(skillConfig.ConsumeFunc))
            {
                err = SkillFunctionHelper.ValidateConsumeFunc(caster, skillConfigId, skillConfig.ConsumeFunc, skillLevel);
                if (err != ErrorCode.ERR_Success)
                {
                    cast.Dispose();
                    Log.Console(
                        $"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=ConsumeValidate level={skillLevel} err={err}");
                    return err;
                }

                err = SkillFunctionHelper.ApplyConsumeFunc(caster, skillConfigId, skillConfig.ConsumeFunc, skillLevel);
                if (err != ErrorCode.ERR_Success)
                {
                    cast.Dispose();
                    Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=ConsumeApply level={skillLevel} err={err}");
                    return err;
                }
            }

            if (needStop)
            {
                caster.Stop(MoveStopError.CastOrClientStop);
            }

            err = cast.Cast(refreshTargets: false);
            if (err != ErrorCode.ERR_Success)
            {
                cast.Dispose();
                Log.Console($"[Skill] CreateAndCastBySkill 失败 skillId={skillConfigId} castConfigId={castConfigId} step=Cast err={err}");
                return err;
            }

            ApplySkillCoolDownAfterBehaviorCast(skillStatus, skillConfigId, cast);
            return ErrorCode.ERR_Success;
        }

        /// <summary>行为技能释放成功后写入 <see cref="SkillConfig.CoolDown"/>；附属 Cast 不写 CD。</summary>
        private static void ApplySkillCoolDownAfterBehaviorCast(SkillStatusComponent skillStatus, int skillConfigId, Cast cast)
        {
            if (skillStatus == null || skillStatus.IsDisposed || cast == null || cast.IsDisposed
                || !CastSkillKind.IsBehaviorSkill(cast.Config))
            {
                return;
            }

            int coolDownMs = SkillConfigCategory.Instance.Get(skillConfigId).CoolDown;
            skillStatus.SetCoolDown(skillConfigId, coolDownMs);
        }
    }
}