using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class CoopPerfBoost
{
	private readonly struct ColorState
	{
		public readonly bool Track;
		public readonly uint Before;

		public ColorState(bool track, uint before)
		{
			Track = track;
			Before = before;
		}
	}

	private static Harmony _harmony;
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

	// Integrated Better130Optimizer state (eliminates UI & day-skip lag with IamgriBetter 1.3.0)
	private static Assembly _attachedCoreAsm;
	private static Assembly _attachedBetterAsm;
	private static float _nextBetterDiscoverTime;
	private static FieldInfo _menuUiField;
	private static System.IntPtr _lastMenuUiPtr = System.IntPtr.Zero;
	private static bool _lastMenuUiActive;
	private static float _nextMenuRefreshTime;
	private static System.Func<string, uint> _directTeamColour;
	private static readonly System.Collections.Generic.Dictionary<string, uint> _badgeColourCache = new System.Collections.Generic.Dictionary<string, uint>(256, System.StringComparer.Ordinal);
	private static readonly System.Collections.Generic.Dictionary<string, uint?> _teamOverrideCache = new System.Collections.Generic.Dictionary<string, uint?>(256, System.StringComparer.Ordinal);
	private static readonly System.Collections.Generic.Dictionary<string, uint?> _tableOverrideCache = new System.Collections.Generic.Dictionary<string, uint?>(256, System.StringComparer.Ordinal);
	private static float _colorCacheExpireTime;
	private static float _nextIconRecoveryTime;
	private static float _nextTalentTickTime;
	private static float _nextBuyoutTickTime;
	private static float _nextCareerOptsTickTime;
	private static float _nextProfileRecTickTime;
	private static int _frozenCacheDayKey = -1;
	private static string _frozenCacheSlot = "";
	private static bool _frozenCacheValid;
	private static bool _frozenCacheVal;

	[DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
	private static extern uint TimeBeginPeriod(uint uPeriod);

	[DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
	private static extern uint TimeEndPeriod(uint uPeriod);

	public static void Apply(Harmony harmony)
	{
		_harmony = harmony;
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
				MethodInfo m = AccessTools.Method(typeof(ConsoleLogListener), "LogEvent", new System.Type[2] { typeof(object), typeof(LogEventArgs) });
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
				MethodInfo m = AccessTools.Method(typeof(MatchesEngine), "ProcessAIMatches", new System.Type[1] { typeof(Il2CppSystem.Collections.Generic.List<DataMatch>) });
				if (m != null)
				{
					harmony.Patch(m, new HarmonyMethod(typeof(CoopPerfBoost), "ProcessAIMatches_Prefix") { priority = 800 });
				}
			}
			catch (System.Exception ex)
			{
				MpLog.Error("CoopPerfBoost.MatchThreadSafety", ex);
			}
		}
		ApplyDeterministicCoopAiPace(harmony);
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
		try
		{
			System.AppDomain.CurrentDomain.AssemblyLoad += delegate(object _, System.AssemblyLoadEventArgs args)
			{
				Assembly asm = args?.LoadedAssembly;
				if (asm != null && _attachedBetterAsm == null && string.Equals(asm.GetName().Name, "IamgriBetter", System.StringComparison.OrdinalIgnoreCase))
				{
					AttachToBetter(_harmony, asm);
				}
			};
		}
		catch
		{
		}
		PollAndAttachBetter(force: true);
		MpLog.Info($"CoopPerfBoost active (FPS={MpConfig.PerfTargetFps.Value}, SmoothGC={MpConfig.PerfSmoothGc.Value}, MemGuard={MpConfig.PerfMemoryGuard.Value}, MatchSafety={MpConfig.PerfMatchThreadSafety.Value}, BetterOpt={_attachedBetterAsm != null}).");
	}

	public static void AttachToCore(Harmony harmony)
	{
		if (harmony != null)
		{
			_harmony = harmony;
		}
		try
		{
			System.Type uiKit = Iamgri.CoreType("UiKit");
			Assembly coreAsm = uiKit?.Assembly;
			if (coreAsm == null || coreAsm == _attachedCoreAsm)
			{
				return;
			}
			_attachedCoreAsm = coreAsm;
			_raycasterHooked = false;
			OnCoreAttached(coreAsm);
			if (MpConfig.PerfDisableHiddenRaycasters.Value && uiKit != null)
			{
				MethodInfo unseen = uiKit.GetMethod("Unseen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (unseen != null)
				{
					(_harmony ?? harmony)?.Patch(unseen, null, new HarmonyMethod(typeof(CoopPerfBoost), "UiKit_Unseen_Postfix"));
					_raycasterHooked = true;
				}
			}
		}
		catch
		{
		}
	}

	public static void OnSceneLeaving()
	{
		try
		{
			_lastMenuUiPtr = System.IntPtr.Zero;
			_lastMenuUiActive = false;
			_frozenCacheValid = false;
			InvalidateColorCaches();
		}
		catch
		{
		}
	}

	private static void OnCoreAttached(Assembly coreAsm)
	{
		_menuUiField = null;
		_directTeamColour = null;
		InvalidateColorCaches();
		if (coreAsm == null)
		{
			return;
		}
		try
		{
			System.Type menuType = coreAsm.GetType("MainMenuPage", throwOnError: false);
			if (menuType != null)
			{
				_menuUiField = menuType.GetField("_ui", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			System.Type themeType = coreAsm.GetType("Theme", throwOnError: false);
			if (themeType != null)
			{
				MethodInfo tc = themeType.GetMethod("TeamColour", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[1] { typeof(string) }, null);
				if (tc != null && tc.ReturnType == typeof(uint))
				{
					_directTeamColour = (System.Func<string, uint>)System.Delegate.CreateDelegate(typeof(System.Func<string, uint>), tc);
				}
			}
		}
		catch
		{
		}
	}

	private static void PollAndAttachBetter(bool force = false)
	{
		if (_attachedBetterAsm != null || _harmony == null)
		{
			return;
		}
		float now = Time.unscaledTime;
		if (!force && now < _nextBetterDiscoverTime)
		{
			return;
		}
		_nextBetterDiscoverTime = now + 2f;
		try
		{
			Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
			for (int i = assemblies.Length - 1; i >= 0; i--)
			{
				Assembly asm = assemblies[i];
				if (string.Equals(asm.GetName().Name, "IamgriBetter", System.StringComparison.OrdinalIgnoreCase))
				{
					AttachToBetter(_harmony, asm);
					break;
				}
			}
		}
		catch
		{
		}
	}

	private static void AttachToBetter(Harmony harmony, Assembly betterAsm)
	{
		_attachedBetterAsm = betterAsm;
		// Always attach co-op desync guards first.
		BetterCoopGuard.Attach(harmony, betterAsm);

		int optCount = 0;
		try
		{
			System.Type menuPres = betterAsm.GetType("IamgriBetter.History.MenuPresentation", throwOnError: false);
			if (menuPres != null)
			{
				MethodInfo refresh = menuPres.GetMethod("Refresh", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (refresh != null)
				{
					harmony.Patch(refresh, new HarmonyMethod(typeof(CoopPerfBoost), "MenuRefresh_Prefix") { priority = 800 });
					optCount++;
				}
				MethodInfo teamColor = menuPres.GetMethod("TeamColor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (teamColor != null)
				{
					harmony.Patch(teamColor, new HarmonyMethod(typeof(CoopPerfBoost), "TeamColor_Prefix") { priority = 800 }, new HarmonyMethod(typeof(CoopPerfBoost), "TeamColor_Postfix"));
					optCount++;
				}
				MethodInfo tableColor = menuPres.GetMethod("TableColor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (tableColor != null)
				{
					harmony.Patch(tableColor, new HarmonyMethod(typeof(CoopPerfBoost), "TableColor_Prefix") { priority = 800 }, new HarmonyMethod(typeof(CoopPerfBoost), "TableColor_Postfix"));
					optCount++;
				}
			}
			System.Type badgeColours = betterAsm.GetType("IamgriBetter.History.BadgeColours", throwOnError: false);
			if (badgeColours != null)
			{
				MethodInfo beforeGet = badgeColours.GetMethod("BeforeGet", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (beforeGet != null && beforeGet.GetParameters().Length == 3)
				{
					harmony.Patch(beforeGet, new HarmonyMethod(typeof(CoopPerfBoost), "BadgeBeforeGet_Prefix") { priority = 800 });
					optCount++;
				}
				MethodInfo inv = badgeColours.GetMethod("Invalidate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (inv != null)
				{
					harmony.Patch(inv, null, new HarmonyMethod(typeof(CoopPerfBoost), "OnColorInvalidated"));
				}
			}
			System.Type clubId = betterAsm.GetType("IamgriBetter.History.ClubIdentity", throwOnError: false);
			if (clubId != null)
			{
				MethodInfo save = clubId.GetMethod("Save", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (save != null)
				{
					harmony.Patch(save, null, new HarmonyMethod(typeof(CoopPerfBoost), "OnColorInvalidated"));
				}
			}
			System.Type iconRec = betterAsm.GetType("IamgriBetter.History.IconRecovery", throwOnError: false);
			if (iconRec != null)
			{
				MethodInfo beforeTick = iconRec.GetMethod("BeforeTick", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (beforeTick != null)
				{
					harmony.Patch(beforeTick, new HarmonyMethod(typeof(CoopPerfBoost), "IconRecovery_Prefix") { priority = 800 });
					optCount++;
				}
			}
			System.Type careerOpts = betterAsm.GetType("IamgriBetter.History.CareerOptions", throwOnError: false);
			if (careerOpts != null)
			{
				MethodInfo getFrozen = careerOpts.GetMethod("get_IsFrozen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (getFrozen != null)
				{
					harmony.Patch(getFrozen, new HarmonyMethod(typeof(CoopPerfBoost), "CareerIsFrozen_Prefix") { priority = 800 }, new HarmonyMethod(typeof(CoopPerfBoost), "CareerIsFrozen_Postfix"));
					optCount++;
				}
				MethodInfo coTick = careerOpts.GetMethod("Tick", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (coTick != null)
				{
					harmony.Patch(coTick, new HarmonyMethod(typeof(CoopPerfBoost), "CareerOptsTick_Prefix") { priority = 800 });
					optCount++;
				}
				HarmonyMethod invFrozen = new HarmonyMethod(typeof(CoopPerfBoost), "InvalidateFrozenCache");
				MethodInfo created = careerOpts.GetMethod("Created", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (created != null) harmony.Patch(created, null, invFrozen);
				MethodInfo resetContract = careerOpts.GetMethod("ResetContract", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (resetContract != null) harmony.Patch(resetContract, null, invFrozen);
			}
			MethodInfo talentTick = betterAsm.GetType("IamgriBetter.History.TalentReports", throwOnError: false)?.GetMethod("Tick", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (talentTick != null)
			{
				harmony.Patch(talentTick, new HarmonyMethod(typeof(CoopPerfBoost), "TalentTick_Prefix") { priority = 800 });
				optCount++;
			}
			MethodInfo buyoutTick = betterAsm.GetType("IamgriBetter.History.CoreBuyoutRecovery", throwOnError: false)?.GetMethod("Tick", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (buyoutTick != null)
			{
				harmony.Patch(buyoutTick, new HarmonyMethod(typeof(CoopPerfBoost), "BuyoutTick_Prefix") { priority = 800 });
				optCount++;
			}
			MethodInfo profileRecTick = betterAsm.GetType("IamgriBetter.History.ProfileRecovery", throwOnError: false)?.GetMethod("Tick", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (profileRecTick != null)
			{
				harmony.Patch(profileRecTick, new HarmonyMethod(typeof(CoopPerfBoost), "ProfileRecTick_Prefix") { priority = 800 });
				optCount++;
			}
			MpLog.Info($"[CoopPerfBoost] Better130Optimizer attached to IamgriBetter {betterAsm.GetName().Version} ({optCount} hot-path optimizations active).");
		}
		catch (System.Exception ex)
		{
			MpLog.Warn("[CoopPerfBoost] Better130Optimizer attach warning: " + ex.Message);
		}
	}

	private static void InvalidateColorCaches()
	{
		lock (_badgeColourCache) { _badgeColourCache.Clear(); }
		lock (_teamOverrideCache) { _teamOverrideCache.Clear(); }
		lock (_tableOverrideCache) { _tableOverrideCache.Clear(); }
		_colorCacheExpireTime = 0f;
	}

	private static void CheckColorCacheExpiry()
	{
		float now = Time.unscaledTime;
		if (now >= _colorCacheExpireTime)
		{
			InvalidateColorCaches();
			_colorCacheExpireTime = now + 15f;
		}
	}

	private static bool MenuRefresh_Prefix()
	{
		try
		{
			float now = Time.unscaledTime;
			System.IntPtr ptr = System.IntPtr.Zero;
			bool active = false;
			if (_menuUiField != null && _menuUiField.GetValue(null) is GameObject go && go != null)
			{
				ptr = go.Pointer;
				active = go.activeInHierarchy;
			}
			// Run MenuPresentation.Refresh only once when the menu GameObject is freshly built or re-activated,
			// so it never fights MainMenuPage.Column() every second and never makes menu tabs flicker.
			if (ptr != _lastMenuUiPtr || (active && !_lastMenuUiActive))
			{
				_lastMenuUiPtr = ptr;
				_lastMenuUiActive = active;
				_nextMenuRefreshTime = now + 10f;
				return active;
			}
			if (!active)
			{
				_lastMenuUiActive = false;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static bool BadgeBeforeGet_Prefix(string __0, bool __1, ref uint __2)
	{
		if (__1 || string.IsNullOrEmpty(__0))
		{
			return false;
		}
		System.Func<string, uint> direct = _directTeamColour;
		if (direct == null)
		{
			return true;
		}
		try
		{
			CheckColorCacheExpiry();
			lock (_badgeColourCache)
			{
				if (_badgeColourCache.TryGetValue(__0, out uint cached))
				{
					__2 = cached;
					return false;
				}
			}
			uint val = (__2 = direct(__0));
			lock (_badgeColourCache)
			{
				if (_badgeColourCache.Count > 2048) _badgeColourCache.Clear();
				_badgeColourCache[__0] = val;
			}
			return false;
		}
		catch
		{
			return true;
		}
	}

	private static bool TeamColor_Prefix(string __0, ref uint __1, out ColorState __state)
	{
		__state = default(ColorState);
		if (string.IsNullOrEmpty(__0)) return true;
		CheckColorCacheExpiry();
		lock (_teamOverrideCache)
		{
			if (_teamOverrideCache.TryGetValue(__0, out uint? cached))
			{
				if (cached.HasValue) __1 = cached.Value;
				return false;
			}
		}
		__state = new ColorState(track: true, __1);
		return true;
	}

	private static void TeamColor_Postfix(string __0, uint __1, ColorState __state)
	{
		if (!__state.Track || string.IsNullOrEmpty(__0)) return;
		uint? val = (__1 != __state.Before) ? new uint?(__1) : null;
		lock (_teamOverrideCache)
		{
			if (_teamOverrideCache.Count > 2048) _teamOverrideCache.Clear();
			_teamOverrideCache[__0] = val;
		}
	}

	private static bool TableColor_Prefix(string __0, ref uint __1, out ColorState __state)
	{
		__state = default(ColorState);
		if (string.IsNullOrEmpty(__0)) return true;
		CheckColorCacheExpiry();
		lock (_tableOverrideCache)
		{
			if (_tableOverrideCache.TryGetValue(__0, out uint? cached))
			{
				if (cached.HasValue) __1 = cached.Value;
				return false;
			}
		}
		__state = new ColorState(track: true, __1);
		return true;
	}

	private static void TableColor_Postfix(string __0, uint __1, ColorState __state)
	{
		if (!__state.Track || string.IsNullOrEmpty(__0)) return;
		uint? val = (__1 != __state.Before) ? new uint?(__1) : null;
		lock (_tableOverrideCache)
		{
			if (_tableOverrideCache.Count > 2048) _tableOverrideCache.Clear();
			_tableOverrideCache[__0] = val;
		}
	}

	private static bool IconRecovery_Prefix(bool __1)
	{
		float now = Time.unscaledTime;
		if (__1)
		{
			_nextIconRecoveryTime = now + 0.75f;
			return true;
		}
		if (now < _nextIconRecoveryTime) return false;
		_nextIconRecoveryTime = now + 0.75f;
		return true;
	}

	private static void OnColorInvalidated()
	{
		InvalidateColorCaches();
	}

	private static void InvalidateFrozenCache()
	{
		_frozenCacheValid = false;
	}

	private static bool CareerIsFrozen_Prefix(ref bool __result, out bool __state)
	{
		__state = false;
		try
		{
			Il2CppSystem.DateTime cur = GlobalValues.CurrentDate;
			int key = cur.Year * 1000 + cur.DayOfYear;
			string slot = SlotController.CurrentSlot ?? "";
			if (string.IsNullOrEmpty(slot)) return true;
			if (_frozenCacheValid && key == _frozenCacheDayKey && string.Equals(slot, _frozenCacheSlot, System.StringComparison.Ordinal))
			{
				__result = _frozenCacheVal;
				return false;
			}
			__state = true;
			return true;
		}
		catch
		{
			return true;
		}
	}

	private static void CareerIsFrozen_Postfix(bool __result, bool __state)
	{
		if (!__state) return;
		try
		{
			Il2CppSystem.DateTime cur = GlobalValues.CurrentDate;
			string slot = SlotController.CurrentSlot ?? "";
			if (!string.IsNullOrEmpty(slot))
			{
				_frozenCacheDayKey = cur.Year * 1000 + cur.DayOfYear;
				_frozenCacheSlot = slot;
				_frozenCacheVal = __result;
				_frozenCacheValid = true;
			}
		}
		catch
		{
		}
	}

	private static bool TalentTick_Prefix()
	{
		float now = Time.unscaledTime;
		if (now < _nextTalentTickTime) return false;
		_nextTalentTickTime = now + 0.5f;
		return true;
	}

	private static bool BuyoutTick_Prefix()
	{
		float now = Time.unscaledTime;
		if (now < _nextBuyoutTickTime) return false;
		_nextBuyoutTickTime = now + 0.5f;
		return true;
	}

	private static bool CareerOptsTick_Prefix()
	{
		float now = Time.unscaledTime;
		if (now < _nextCareerOptsTickTime) return false;
		_nextCareerOptsTickTime = now + 0.5f;
		return true;
	}

	private static bool ProfileRecTick_Prefix()
	{
		float now = Time.unscaledTime;
		if (now < _nextProfileRecTickTime) return false;
		_nextProfileRecTickTime = now + 0.25f;
		return true;
	}

	public static void Tick()
	{
		try
		{
			PollAndAttachBetter(force: false);
			Scene scene = SceneManager.GetActiveScene();
			if (scene.handle != _lastSceneHandle)
			{
				_lastSceneHandle = scene.handle;
				string name = scene.name ?? "";
				_in3DMatch = name.IndexOf("match", System.StringComparison.OrdinalIgnoreCase) >= 0 || (name.IndexOf("game", System.StringComparison.OrdinalIgnoreCase) >= 0 && name.IndexOf("menu", System.StringComparison.OrdinalIgnoreCase) < 0 && name.IndexOf("manag", System.StringComparison.OrdinalIgnoreCase) < 0);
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
		if (growthMb < 768L)
		{
			return;
		}
		long totalMb = heap / 1048576L;
		// Keep GC light and non-blocking on the main thread (avoid Resources.UnloadUnusedAssets which causes 2-5s "Not Responding" freezes).
		IL2CPP.il2cpp_gc_collect(0);
		System.GC.Collect(1, System.GCCollectionMode.Optimized, blocking: false);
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
			long managed = System.GC.GetTotalMemory(forceFullCollection: false);
			return System.Math.Max(il2cpp, managed);
		}
		catch
		{
			return System.GC.GetTotalMemory(forceFullCollection: false);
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

	private static void PatchIf(Harmony harmony, System.Type t, string name, HarmonyMethod pre, HarmonyMethod post)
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
			if (go == null || go.Pointer == System.IntPtr.Zero) return;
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
		if (string.Equals(src, "iamgri mod", System.StringComparison.Ordinal) ||
			string.Equals(src, "Iamgri Better", System.StringComparison.Ordinal) ||
			string.Equals(src, "IamgriGrandSlam", System.StringComparison.Ordinal) ||
			string.Equals(src, "IamgriThirdPlace", System.StringComparison.Ordinal) ||
			string.Equals(src, "IamgriUpdateFeatures", System.StringComparison.Ordinal))
		{
			return false;
		}
		return true;
	}

	private static void ProcessAIMatches_Prefix(ref Il2CppSystem.Collections.Generic.List<DataMatch> __0)
	{
		Il2CppSystem.Collections.Generic.List<DataMatch> list = __0;
		if (list == null) return;
		for (int attempt = 0; attempt < 3; attempt++)
		{
			try
			{
				int count = list.Count;
				if (count <= 0) break;
				Il2CppSystem.Collections.Generic.List<DataMatch> copy = new Il2CppSystem.Collections.Generic.List<DataMatch>(count);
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

	// Deterministic co-op AI market pacing: cuts NextDayEngineSync() from ~9-10s to ~2s while remaining
	// 100% identical across host & client (uses ONLY GlobalValues.CurrentDate + deterministic TeamId ordering).
	private static void ApplyDeterministicCoopAiPace(Harmony harmony)
	{
		int hooked = 0;
		try
		{
			MethodInfo aiTransfers = AccessTools.Method(typeof(AiAcquisitionPasses), "AITransfers");
			if (aiTransfers != null)
			{
				harmony.Patch(aiTransfers, new HarmonyMethod(typeof(CoopPerfBoost), "AllowCoopAiTransfers") { priority = 700 });
				hooked++;
			}
			MethodInfo aiOpt = AccessTools.Method(typeof(AiAcquisitionPasses), "AIOptimisationPass");
			if (aiOpt != null)
			{
				harmony.Patch(aiOpt, new HarmonyMethod(typeof(CoopPerfBoost), "AllowCoopAiOptimisation") { priority = 700 });
				hooked++;
			}
			MethodInfo aiListed = AccessTools.Method(typeof(AiListingPasses), "AIListedPlayerInterestPass");
			if (aiListed != null)
			{
				harmony.Patch(aiListed, new HarmonyMethod(typeof(CoopPerfBoost), "AllowCoopListedInterest") { priority = 700 });
				hooked++;
			}
			HarmonyMethod rotPost = new HarmonyMethod(typeof(CoopPerfBoost), "RotateCoopOtherClubs") { priority = 200 };
			foreach (string bName in new[] { "BuildAITransfersBuckets", "BuildAIOptimisationBuckets" })
			{
				MethodInfo bm = AccessTools.Method(typeof(AiAcquisitionPasses), bName);
				if (bm != null)
				{
					harmony.Patch(bm, null, rotPost);
					hooked++;
				}
			}
			if (hooked > 0)
			{
				MpLog.Info($"[CoopPerfBoost] Deterministic co-op AI market cadence attached ({hooked} hooks).");
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Warn("[CoopPerfBoost] Co-op AI cadence hook skipped: " + ex.GetBaseException().Message);
		}
	}

	private static bool AllowCoopAiTransfers()
	{
		if (!Session.Active || !Lockstep.Simulating || GlobalValues.IsDefaultDB)
		{
			return true;
		}
		System.DayOfWeek dow = new System.DateTime(GlobalValues.CurrentDate.Ticks).DayOfWeek;
		return dow == System.DayOfWeek.Tuesday || dow == System.DayOfWeek.Friday;
	}

	private static bool AllowCoopAiOptimisation()
	{
		if (!Session.Active || !Lockstep.Simulating || GlobalValues.IsDefaultDB)
		{
			return true;
		}
		System.DayOfWeek dow = new System.DateTime(GlobalValues.CurrentDate.Ticks).DayOfWeek;
		return dow == System.DayOfWeek.Wednesday || dow == System.DayOfWeek.Sunday;
	}

	private static bool AllowCoopListedInterest()
	{
		if (!Session.Active || !Lockstep.Simulating || GlobalValues.IsDefaultDB)
		{
			return true;
		}
		System.DayOfWeek dow = new System.DateTime(GlobalValues.CurrentDate.Ticks).DayOfWeek;
		return dow == System.DayOfWeek.Monday || dow == System.DayOfWeek.Thursday || dow == System.DayOfWeek.Saturday;
	}

	private static void RotateCoopOtherClubs()
	{
		if (!Session.Active || !Lockstep.Simulating || GlobalValues.IsDefaultDB)
		{
			return;
		}
		const int dailyBudget = 24;
		try
		{
			Il2CppSystem.Collections.Generic.List<DataTeam> others = AiAcquisitionPasses._scratchOtherTeams;
			if (others == null || others.Count <= dailyBudget)
			{
				return;
			}
			System.Collections.Generic.HashSet<string> protectedIds = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
			foreach (Human h in Session.Humans)
			{
				if (!string.IsNullOrEmpty(h.TeamId)) protectedIds.Add(h.TeamId);
				if (!string.IsNullOrEmpty(h.AcademyId)) protectedIds.Add(h.AcademyId);
			}
			Il2CppSystem.Collections.Generic.List<DataTeam> priority = AiAcquisitionPasses._scratchPriorityTeams;
			if (priority != null)
			{
				for (int i = 0; i < priority.Count; i++)
				{
					string pid = priority[i]?.Id;
					if (!string.IsNullOrEmpty(pid)) protectedIds.Add(pid);
				}
			}
			System.Collections.Generic.List<(string Id, int Index)> candidates = new System.Collections.Generic.List<(string, int)>(others.Count);
			for (int i = 0; i < others.Count; i++)
			{
				DataTeam t = others[i];
				string id = t?.Id;
				if (!string.IsNullOrEmpty(id) && !protectedIds.Contains(id))
				{
					candidates.Add((id, i));
				}
			}
			if (candidates.Count <= dailyBudget)
			{
				return;
			}
			// Sort deterministically by TeamId (identical on host & client regardless of memory addresses!)
			candidates.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
			long day = GlobalValues.CurrentDate.Ticks / 864000000000L;
			int start = (int)((day * dailyBudget) % candidates.Count);
			System.Collections.Generic.HashSet<int> keepIdx = new System.Collections.Generic.HashSet<int>();
			for (int k = 0; k < dailyBudget; k++)
			{
				keepIdx.Add(candidates[(start + k) % candidates.Count].Index);
			}
			for (int i = others.Count - 1; i >= 0; i--)
			{
				DataTeam t = others[i];
				string id = t?.Id;
				if (!string.IsNullOrEmpty(id) && !protectedIds.Contains(id) && !keepIdx.Contains(i))
				{
					others.RemoveAt(i);
				}
			}
		}
		catch
		{
		}
	}
}
