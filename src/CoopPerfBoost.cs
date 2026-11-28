using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class CoopPerfBoost
{
	private static bool _in3DMatch;
	private static int _lastSceneHandle = int.MinValue;
	private static int _savedVSync = 1;
	private static int _savedFps = 60;
	private static bool _capturedVanilla;
	private static bool _highResTimer;
	private static float _nextFpsCheck;
	private static ulong _defaultGcSliceNs = 3000000uL;
	private static bool _capturedGcSlice;
	private static float _smoothBurstUntil;
	private static long _baselineHeapBytes;
	private static float _nextMemCheck;
	private static float _lastCleanupTime = -999f;
	private static float _lastScreenSwitch;
	private static bool _raycasterHooked;

	[DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
	private static extern uint TimeBeginPeriod(uint uPeriod);

	[DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
	private static extern uint TimeEndPeriod(uint uPeriod);

	public static void Apply(Harmony harmony)
	{
		if (MpConfig.PerfStripStackTraces.Value)
		{
			try
			{
				Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
				Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
			}
			catch
			{
			}
		}
		if (MpConfig.PerfQuietConsole.Value)
		{
			try
			{
				MethodInfo m = AccessTools.Method(typeof(ConsoleLogListener), "LogEvent", new Type[2] { typeof(object), typeof(LogEventArgs) });
				if (m != null)
				{
					harmony.Patch(m, new HarmonyMethod(typeof(CoopPerfBoost), "ConsoleLog_Prefix") { priority = 800 });
				}
			}
			catch
			{
			}
		}
		if (MpConfig.PerfMatchThreadSafety.Value)
		{
			try
			{
				MethodInfo m = AccessTools.Method(typeof(MatchesEngine), "ProcessAIMatches", new Type[1] { typeof(List<DataMatch>) });
				if (m != null)
				{
					harmony.Patch(m, new HarmonyMethod(typeof(CoopPerfBoost), "ProcessAIMatches_Prefix") { priority = 800 });
				}
			}
			catch (Exception ex)
			{
				MpLog.Error("CoopPerfBoost.MatchThreadSafety", ex);
			}
		}
		if (MpConfig.PerfFpsUnlock.Value)
		{
			try
			{
				CaptureVanillaFps();
				HarmonyMethod post = new HarmonyMethod(typeof(CoopPerfBoost), "DisplaySettings_Postfix");
				PatchIf(harmony, typeof(DisplaySettings), "Start", null, post);
				PatchIf(harmony, typeof(DisplaySettings), "SetFrameRate", null, post);
				PatchIf(harmony, typeof(DisplaySettings), "SetVSync", null, post);
				ApplyFps(false);
			}
			catch
			{
			}
		}
		if (MpConfig.PerfSmoothGc.Value)
		{
			try
			{
				PatchIf(harmony, typeof(MainWindows), "Show",
					new HarmonyMethod(typeof(CoopPerfBoost), "ShowWindow_Prefix"),
					new HarmonyMethod(typeof(CoopPerfBoost), "ShowWindow_Postfix"));
				ApplyGcSlice(false);
			}
			catch
			{
			}
		}
		_baselineHeapBytes = ReadHeapBytes();
		_nextMemCheck = Time.unscaledTime + 30f;
		MpLog.Info($"CoopPerfBoost active (FPS={MpConfig.PerfTargetFps.Value}, SmoothGC={MpConfig.PerfSmoothGc.Value}, MemGuard={MpConfig.PerfMemoryGuard.Value}, MatchSafety={MpConfig.PerfMatchThreadSafety.Value}).");
	}

	public static void AttachToCore(Harmony harmony)
	{
		if (_raycasterHooked || !MpConfig.PerfDisableHiddenRaycasters.Value)
		{
			return;
		}
		try
		{
			Type uiKit = Iamgri.CoreType("UiKit");
			MethodInfo unseen = uiKit?.GetMethod("Unseen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (unseen != null)
			{
				harmony.Patch(unseen, null, new HarmonyMethod(typeof(CoopPerfBoost), "UiKit_Unseen_Postfix"));
				_raycasterHooked = true;
			}
		}
		catch
		{
		}
	}

	public static void Tick()
	{
		try
		{
			Scene scene = SceneManager.GetActiveScene();
			if (scene.handle != _lastSceneHandle)
			{
				_lastSceneHandle = scene.handle;
				string name = scene.name ?? "";
				_in3DMatch = name.IndexOf("match", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("game", StringComparison.OrdinalIgnoreCase) >= 0 && name.IndexOf("menu", StringComparison.OrdinalIgnoreCase) < 0 && name.IndexOf("manag", StringComparison.OrdinalIgnoreCase) < 0;
				ApplyFps(_in3DMatch);
				ApplyGcSlice(_in3DMatch);
				if (!_in3DMatch)
				{
					_baselineHeapBytes = ReadHeapBytes();
					_lastScreenSwitch = Time.unscaledTime;
				}
			}
			float now = Time.unscaledTime;
			if (MpConfig.PerfFpsUnlock.Value && now >= _nextFpsCheck)
			{
				_nextFpsCheck = now + 2f;
				ApplyFps(_in3DMatch);
			}
			if (!_in3DMatch && _smoothBurstUntil > 0f && now >= _smoothBurstUntil)
			{
				_smoothBurstUntil = 0f;
				ApplyGcSlice(false);
			}
			if (MpConfig.PerfMemoryGuard.Value && !_in3DMatch && now >= _nextMemCheck)
			{
				_nextMemCheck = now + 15f;
				TryIdleMemoryTrim(now);
			}
		}
		catch
		{
		}
	}

	private static void TryIdleMemoryTrim(float now)
	{
		if (Lockstep.Simulating || CommandBus.Applying || now - _lastCleanupTime < 120f || now - _lastScreenSwitch < 3f)
		{
			return;
		}
		long heap = ReadHeapBytes();
		if (heap <= 0)
		{
			return;
		}
		if (_baselineHeapBytes <= 0 || heap < _baselineHeapBytes)
		{
			_baselineHeapBytes = heap;
			return;
		}
		long growthMb = (heap - _baselineHeapBytes) / 1048576L;
		if (growthMb < 512L)
		{
			return;
		}
		long totalMb = heap / 1048576L;
		bool heavy = totalMb >= 2200L;
		IL2CPP.il2cpp_gc_collect(heavy ? 1 : 0);
		GC.Collect(heavy ? GC.MaxGeneration : 1, GCCollectionMode.Optimized, blocking: false);
		if (heavy)
		{
			Resources.UnloadUnusedAssets();
		}
		long after = ReadHeapBytes();
		_baselineHeapBytes = after > 0 ? after : heap;
		_lastCleanupTime = now;
		MpLog.Info($"[CoopPerfBoost] Idle memory trim: {totalMb} MB -> {after / 1048576L} MB.");
	}

	private static long ReadHeapBytes()
	{
		try
		{
			long il2cpp = Profiler.GetMonoUsedSizeLong();
			long managed = GC.GetTotalMemory(forceFullCollection: false);
			return Math.Max(il2cpp, managed);
		}
		catch
		{
			return GC.GetTotalMemory(forceFullCollection: false);
		}
	}

	private static void CaptureVanillaFps()
	{
		if (_capturedVanilla)
		{
			return;
		}
		try
		{
			_savedVSync = QualitySettings.vSyncCount;
			_savedFps = Application.targetFrameRate;
			_capturedVanilla = true;
		}
		catch
		{
		}
	}

	private static void ApplyFps(bool in3DMatch)
	{
		if (!MpConfig.PerfFpsUnlock.Value)
		{
			return;
		}
		int target = MpConfig.PerfTargetFps.Value;
		if (target == 0)
		{
			return;
		}
		try
		{
			CaptureVanillaFps();
			if (in3DMatch)
			{
				SetHighResTimer(false);
				if (QualitySettings.vSyncCount != _savedVSync) QualitySettings.vSyncCount = _savedVSync;
				if (Application.targetFrameRate != _savedFps) Application.targetFrameRate = _savedFps;
				return;
			}
			SetHighResTimer(target > 60 || target < 0);
			if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
			if (Application.targetFrameRate != target) Application.targetFrameRate = target;
		}
		catch
		{
		}
	}

	private static void SetHighResTimer(bool on)
	{
		if (on == _highResTimer) return;
		try
		{
			if (on)
			{
				if (TimeBeginPeriod(1u) == 0) _highResTimer = true;
			}
			else
			{
				TimeEndPeriod(1u);
				_highResTimer = false;
			}
		}
		catch
		{
			_highResTimer = false;
		}
	}

	private static void ApplyGcSlice(bool in3DMatch)
	{
		if (!MpConfig.PerfSmoothGc.Value) return;
		try
		{
			if (!GarbageCollector.isIncremental) return;
			if (!_capturedGcSlice)
			{
				_defaultGcSliceNs = GarbageCollector.incrementalTimeSliceNanoseconds;
				_capturedGcSlice = true;
			}
			GarbageCollector.incrementalTimeSliceNanoseconds = in3DMatch ? _defaultGcSliceNs : 4000000uL;
		}
		catch
		{
		}
	}

	private static void PatchIf(Harmony harmony, Type t, string name, HarmonyMethod pre, HarmonyMethod post)
	{
		try
		{
			MethodInfo m = AccessTools.Method(t, name);
			if (m != null) harmony.Patch(m, pre, post);
		}
		catch
		{
		}
	}

	private static void DisplaySettings_Postfix()
	{
		ApplyFps(_in3DMatch);
	}

	private static void ShowWindow_Prefix()
	{
		if (!MpConfig.PerfSmoothGc.Value || _in3DMatch) return;
		try
		{
			if (GarbageCollector.isIncremental)
			{
				GarbageCollector.incrementalTimeSliceNanoseconds = 2000000uL;
				_smoothBurstUntil = Time.unscaledTime + 1f;
			}
		}
		catch
		{
		}
	}

	private static void ShowWindow_Postfix()
	{
		_lastScreenSwitch = Time.unscaledTime;
	}

	private static void UiKit_Unseen_Postfix(object __0)
	{
		if (__0 == null) return;
		try
		{
			GameObject go = __0 as GameObject;
			if (go == null && __0 is Component comp && comp != null)
			{
				go = comp.gameObject;
			}
			if (go == null || go.Pointer == IntPtr.Zero) return;
			Component grComp = go.GetComponent(Il2CppType.Of<GraphicRaycaster>());
			GraphicRaycaster gr = grComp != null ? grComp.TryCast<GraphicRaycaster>() : null;
			if (gr != null && gr.enabled) gr.enabled = false;
		}
		catch
		{
		}
	}

	private static bool ConsoleLog_Prefix(LogEventArgs __1)
	{
		if (__1 == null) return true;
		if (__1.Level != LogLevel.Info && __1.Level != LogLevel.Debug) return true;
		string src = __1.Source?.SourceName;
		if (string.Equals(src, "iamgri mod", StringComparison.Ordinal) ||
			string.Equals(src, "Iamgri Better", StringComparison.Ordinal) ||
			string.Equals(src, "IamgriGrandSlam", StringComparison.Ordinal) ||
			string.Equals(src, "IamgriThirdPlace", StringComparison.Ordinal) ||
			string.Equals(src, "IamgriUpdateFeatures", StringComparison.Ordinal))
		{
			return false;
		}
		return true;
	}

	private static void ProcessAIMatches_Prefix(ref List<DataMatch> __0)
	{
		List<DataMatch> list = __0;
		if (list == null) return;
		for (int attempt = 0; attempt < 3; attempt++)
		{
			try
			{
				int count = list.Count;
				if (count <= 0) break;
				List<DataMatch> copy = new List<DataMatch>(count);
				for (int i = 0; i < count && i < list.Count; i++)
				{
					DataMatch m = list[i];
					if (m != null) copy.Add(m);
				}
				__0 = copy;
				break;
			}
			catch
			{
				Thread.SpinWait(64);
			}
		}
	}
}
