using System;
using UnityEngine;

namespace ET.Client
{
	[EntitySystemOf(typeof(AnimatorComponent))]
	[FriendOf(typeof(AnimatorComponent))]
	public static partial class AnimatorComponentSystem
	{
		/// <summary>Rush 内置播放倍率（仅实际 Set 到 Animator.speed）；外层 PlayInTime 仍可照常算 MontionSpeed。</summary>
		private const float RushBuiltinPlaybackSpeed = 3f;

		private static bool IsRushMotion(MotionType motionType)
		{
			return motionType == MotionType.Rush;
		}
		[EntitySystem]
		private static void Destroy(this AnimatorComponent self)
		{
			self.animationClips = null;
			self.Parameter = null;
			self.Animator = null;
			self.InnerCDLastPlayTimes.Clear();
		}
			
		public static bool TryGetRoleAnimator(GameObject unitGo, out Animator animator)
		{
			animator = null;
			if (unitGo == null)
			{
				return false;
			}

			ReferenceCollector referenceCollector = unitGo.GetComponent<ReferenceCollector>();
			if (referenceCollector != null)
			{
				GameObject rootGo = referenceCollector.Get<GameObject>("Root");
				if (rootGo != null)
				{
					animator = rootGo.GetComponent<Animator>();
					if (animator != null && animator.runtimeAnimatorController != null)
					{
						return true;
					}
				}
			}

			animator = unitGo.GetComponentInChildren<Animator>();
			return animator != null && animator.runtimeAnimatorController != null;
		}

		[EntitySystem]
		private static void Awake(this AnimatorComponent self)
		{
			self.InnerCDs[MotionType.Hit] = UnitViewAnimatorHelper.HitReplayIntervalMs;
			GameObject gameObject = self.GetParent<Unit>().GetComponent<GameObjectComponent>().GameObject;
			if (!TryGetRoleAnimator(gameObject, out Animator animator))
			{
				return;
			}

			if (animator.runtimeAnimatorController == null)
			{
				return;
			}

			if (animator.runtimeAnimatorController.animationClips == null)
			{
				return;
			}
			self.Animator = animator;
			foreach (AnimationClip animationClip in animator.runtimeAnimatorController.animationClips)
			{
				self.animationClips[animationClip.name] = animationClip;
			}
			foreach (AnimatorControllerParameter animatorControllerParameter in animator.parameters)
			{
				self.Parameter.Add(animatorControllerParameter.name);
			}
			
		}
		
		[EntitySystem]
		private static void Update(this AnimatorComponent self)
		{
			if (self.isStop)
			{
				return;
			}

			if (self.MotionType == MotionType.None)
			{
				return;
			}

			try
			{
				//self.Animator.SetFloat("MotionSpeed", self.MontionSpeed);
				//Log.Console("____"+self.MotionType);
				//self.Animator.SetTrigger(self.MotionType.ToString());
				string stateName = self.ResolvePlayableStateName(self.MotionType);
				if (IsRushMotion(self.MotionType))
				{
					self.Animator.Play(stateName, 0, 0f);
					self.Animator.speed = RushBuiltinPlaybackSpeed;
				}
				else
				{
					self.Animator.CrossFade(stateName, 0.1f);
					self.Animator.speed = self.MontionSpeed;
				}
				if (self.MotionType == MotionType.Run)
				{
					self.SetBoolValue("isMoveing", true);
				}
				else if (self.MotionType == MotionType.Idle)
				{
					self.SetBoolValue("isMoveing", false);
				}
				
				self.MontionSpeed = 1;
				self.MotionType = MotionType.None;
			}
			catch (Exception ex)
			{
				throw new Exception($"动作播放失败: {self.MotionType}", ex);
			}
		}

		public static bool IsReady(this AnimatorComponent self)
		{
			return self.Animator != null;
		}

		public static bool HasParameter(this AnimatorComponent self, string parameter)
		{
			return self.Parameter.Contains(parameter);
		}

		public static bool TryGetClipLength(this AnimatorComponent self, MotionType motionType, out float length)
		{
			length = 0f;
			if (self.animationClips == null || self.animationClips.Count == 0)
			{
				return false;
			}

			string stateName = self.ResolvePlayableStateName(motionType);
			if (self.animationClips.TryGetValue(stateName, out AnimationClip clip) && clip != null && clip.length > 0f)
			{
				length = clip.length;
				return true;
			}

			foreach (var kv in self.animationClips)
			{
				if (kv.Value == null || kv.Value.length <= 0f)
				{
					continue;
				}

				if (string.Equals(kv.Key, stateName, StringComparison.OrdinalIgnoreCase))
				{
					length = kv.Value.length;
					return true;
				}
			}

			return false;
		}

		public static void PlayInTime(this AnimatorComponent self, MotionType motionType, float time)
		{
			if (!self.CanPlayByInnerCD(motionType))
			{
				return;
			}

			if (time <= 0f || !self.TryGetClipLength(motionType, out float clipLength))
			{
				Log.Error($"找不到该动作或时长无效: {motionType}, time={time}");
				return;
			}

			float motionSpeed = clipLength / time;
			if (motionSpeed < 0.01f || motionSpeed > 1000f)
			{
				Log.Error($"motionSpeed数值异常, {motionSpeed}, 此动作跳过");
				return;
			}
			self.MotionType = motionType;
			self.MontionSpeed = motionSpeed;
			self.RecordInnerCD(motionType);
		}

		public static void Play(this AnimatorComponent self, MotionType motionType, float motionSpeed)
		{
			if (!self.CanPlayByInnerCD(motionType))
			{
				return;
			}

			self.MotionType = motionType;
			self.MontionSpeed = motionSpeed;
			self.RecordInnerCD(motionType);
		}

		private static bool CanPlayByInnerCD(this AnimatorComponent self, MotionType motionType)
		{
			if (!self.InnerCDs.TryGetValue(motionType, out int cdMs) || cdMs <= 0)
			{
				return true;
			}

			long now = TimeInfo.Instance.ClientFrameTime();
			if (!self.InnerCDLastPlayTimes.TryGetValue(motionType, out long lastPlayTime))
			{
				return true;
			}

			long elapsed = now - lastPlayTime;
			if (elapsed >= cdMs)
			{
				return true;
			}

			Unit unit = self.GetParent<Unit>();
			//Log.Info($"AnimatorInnerCD blocked, unitId={unit.Id}, motionType={motionType}, cdMs={cdMs}, lastPlayTime={lastPlayTime}, now={now}, elapsed={elapsed}ms, remain={cdMs - elapsed}ms");
			return false;
		}

		private static void RecordInnerCD(this AnimatorComponent self, MotionType motionType)
		{
			if (!self.InnerCDs.TryGetValue(motionType, out int cdMs))
			{
				return;
			}

			long now = TimeInfo.Instance.ClientFrameTime();
			self.InnerCDLastPlayTimes[motionType] = now;
			Unit unit = self.GetParent<Unit>();
			//Log.Info($"AnimatorInnerCD play, unitId={unit.Id}, motionType={motionType}, cdMs={cdMs}, now={now}");
		}

		public static float AnimationTime(this AnimatorComponent self, MotionType motionType)
		{
			AnimationClip animationClip;
			if (!self.animationClips.TryGetValue(motionType.ToString(), out animationClip))
			{
				throw new Exception($"找不到该动作: {motionType}");
			}
			return animationClip.length;
		}

		public static void PauseAnimator(this AnimatorComponent self)
		{
			if (self.isStop)
			{
				return;
			}
			self.isStop = true;

			if (self.Animator == null)
			{
				return;
			}
			self.stopSpeed = self.Animator.speed;
			self.Animator.speed = 0;
		}

		public static void RunAnimator(this AnimatorComponent self)
		{
			if (!self.isStop)
			{
				return;
			}

			self.isStop = false;

			if (self.Animator == null)
			{
				return;
			}
			self.Animator.speed = self.stopSpeed;
		}

		public static void SetBoolValue(this AnimatorComponent self, string name, bool state)
		{
			if (!self.HasParameter(name))
			{
				return;
			}

			self.Animator.SetBool(name, state);
		}

		public static void SetFloatValue(this AnimatorComponent self, string name, float state)
		{
			if (!self.HasParameter(name))
			{
				return;
			}

			self.Animator.SetFloat(name, state);
		}

		public static void SetIntValue(this AnimatorComponent self, string name, int value)
		{
			if (!self.HasParameter(name))
			{
				return;
			}

			self.Animator.SetInteger(name, value);
		}

		public static void SetTrigger(this AnimatorComponent self, string name)
		{
			if (!self.HasParameter(name))
			{
				return;
			}

			self.Animator.SetTrigger(name);
		}

		public static void SetAnimatorSpeed(this AnimatorComponent self, float speed)
		{
			self.stopSpeed = self.Animator.speed;
			self.Animator.speed = speed;
		}

		public static void ResetAnimatorSpeed(this AnimatorComponent self)
		{
			self.Animator.speed = self.stopSpeed;
		}

		public static string ResolveAnimatorStateName(MotionType motionType)
		{
			switch (motionType)
			{
				case MotionType.Run:
					return "Run";
				case MotionType.Rush:
					return "Rush";
				case MotionType.Death01:
					return "Death01";
				default:
					return motionType.ToString();
			}
		}

		/// <summary>技能表可能配盾牌技（AttackShield02），怪物控制器仅有 Attack1/Attack2 时回退。</summary>
		public static string ResolvePlayableStateName(this AnimatorComponent self, MotionType motionType)
		{
			string primary = ResolveAnimatorStateName(motionType);
			if (self.HasAnimationClip(primary))
			{
				return primary;
			}

			if (IsAttackFamilyMotion(motionType))
			{
				foreach (string fallback in new[] { "Attack1", "Attack2", "Attack3", "Attack4" })
				{
					if (self.HasAnimationClip(fallback))
					{
						return fallback;
					}
				}
			}

			return primary;
		}

		private static bool HasAnimationClip(this AnimatorComponent self, string clipName)
		{
			return self.animationClips != null
				&& !string.IsNullOrEmpty(clipName)
				&& self.animationClips.ContainsKey(clipName);
		}

		private static bool IsAttackFamilyMotion(MotionType motionType)
		{
			return motionType is MotionType.Attack1 or MotionType.Attack2 or MotionType.Attack3 or MotionType.Attack4
				or MotionType.AttackShield01 or MotionType.AttackShield02;
		}
	}
}