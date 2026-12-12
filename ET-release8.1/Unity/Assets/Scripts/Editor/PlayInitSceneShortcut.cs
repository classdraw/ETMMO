using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ET
{
	/// <summary>
	/// F1 / 工具栏「启动游戏」：先打开 Init，等待 0.5 秒再进入 Play，贴近手动切场景后点播放。
	/// </summary>
	public static class PlayInitSceneShortcut
	{
		public const string InitScenePath = "Assets/Scenes/Init.unity";

		private const double PlayDelaySeconds = 0.5;

		private static bool _pendingPlayAfterStop;
		private static bool _waitingToPlay;
		private static double _playAtRealtime;

		[Shortcut("ET/Play Init Scene", KeyCode.F1, ShortcutModifiers.None)]
		private static void PlayInitSceneShortcutAction()
		{
			StartPlayInitScene();
		}

		[MenuItem("ET/Play Init Scene", false, 200)]
		private static void PlayInitSceneMenu()
		{
			StartPlayInitScene();
		}

		public static void StartPlayInitScene()
		{
			if (EditorApplication.isCompiling)
			{
				return;
			}

			if (!File.Exists(InitScenePath))
			{
				Debug.LogError($"未找到场景: {InitScenePath}");
				return;
			}

			if (EditorApplication.isPlaying)
			{
				CancelDelayedPlay();
				EditorApplication.isPlaying = false;
				_pendingPlayAfterStop = true;
				EditorApplication.update -= OnPendingPlayAfterStopUpdate;
				EditorApplication.update += OnPendingPlayAfterStopUpdate;
				return;
			}

			if (EditorApplication.isPlayingOrWillChangePlaymode || _waitingToPlay)
			{
				return;
			}

			BeginOpenInitThenPlay();
		}

		private static void OnPendingPlayAfterStopUpdate()
		{
			if (EditorApplication.isPlaying || EditorApplication.isPaused ||
			    EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				return;
			}

			EditorApplication.update -= OnPendingPlayAfterStopUpdate;
			if (!_pendingPlayAfterStop)
			{
				return;
			}

			_pendingPlayAfterStop = false;
			BeginOpenInitThenPlay();
		}

		private static void BeginOpenInitThenPlay()
		{
			if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
			{
				return;
			}

			CancelDelayedPlay();

			string activePath = SceneManager.GetActiveScene().path;
			if (!string.Equals(activePath, InitScenePath, StringComparison.OrdinalIgnoreCase))
			{
				EditorSceneManager.OpenScene(InitScenePath, OpenSceneMode.Single);
			}

			_waitingToPlay = true;
			_playAtRealtime = EditorApplication.timeSinceStartup + PlayDelaySeconds;
			EditorApplication.update -= OnDelayedPlayUpdate;
			EditorApplication.update += OnDelayedPlayUpdate;
		}

		private static void OnDelayedPlayUpdate()
		{
			if (!_waitingToPlay)
			{
				EditorApplication.update -= OnDelayedPlayUpdate;
				return;
			}

			if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				CancelDelayedPlay();
				return;
			}

			if (EditorApplication.timeSinceStartup < _playAtRealtime)
			{
				return;
			}

			CancelDelayedPlay();

			string activePath = SceneManager.GetActiveScene().path;
			if (!string.Equals(activePath, InitScenePath, StringComparison.OrdinalIgnoreCase))
			{
				Debug.LogWarning($"启动游戏：当前活动场景不是 Init，已取消运行。当前: {activePath}");
				return;
			}

			EditorApplication.isPlaying = true;
		}

		private static void CancelDelayedPlay()
		{
			_waitingToPlay = false;
			EditorApplication.update -= OnDelayedPlayUpdate;
		}
	}
}