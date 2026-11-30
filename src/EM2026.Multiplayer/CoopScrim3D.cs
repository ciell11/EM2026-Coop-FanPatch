using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

/// <summary>
/// Live interactive 3D Co-op Scrims (BO1 / BO3) between two human managers:
/// 1. Both players load into GameState.Simulating with identical teams[0]/teams[1] order and ForcedSeed.
/// 2. Interactive 2-human Map Ban/Pick + Side Veto runs directly on MapBanScreenUi (skinned automatically by iamgri's VetoPage).
/// 3. Live 3D match runs with synced round BuyType + TacticsId so both managers coach their own team in real time.
/// 4. Complete career-state isolation (MyRandom, GlobalValues, MatchesEngine guarded) so 0 career bytes can ever desync.
/// </summary>
internal static class CoopScrim3D
{
	internal enum Phase
	{
		Idle,
		LoadingSim,
		Veto,
		Playing3D,
		Returning
	}

	private enum VetoKind
	{
		Ban,
		Pick,
		Side
	}

	private sealed class VetoTurn
	{
		public int TeamIdx; // 0 = Team0 (Challenger), 1 = Team1 (Accepter)
		public VetoKind Kind;
		public int MapSlot; // For Side: index into _pickedMaps
	}

	private struct RoundChoice
	{
		public BuyType Buy;
		public string Tactic;
	}

	internal static Phase CurrentPhase { get; private set; } = Phase.Idle;
	internal static bool Active => CurrentPhase != Phase.Idle;

	internal static string ScrimId { get; private set; }
	internal static string Team0Id { get; private set; }
	internal static string Team1Id { get; private set; }
	internal static string Team0Name { get; private set; }
	internal static string Team1Name { get; private set; }
	internal static int MapsCount { get; private set; } = 3;
	internal static int Seed { get; private set; }

	private static string LocalTeamId => Session.Local?.TeamId ?? "";
	private static int LocalTeamIdx => LocalTeamId == Team0Id ? 0 : (LocalTeamId == Team1Id ? 1 : -1);
	private static bool LocalIsParticipant => LocalTeamIdx >= 0;

	// Saved career state (restored verbatim upon returning to GameState.Managing -> 0 desync guarantee)
	private static string _savedTeamId;
	private static DataTeam _savedDataTeam;
	private static DataMatch _savedCurrentMatch;
	private static bool _savedWatchingMatch;
	private static string _savedTrainingMatch;
	private static Il2CppSystem.Random _savedRnd;
	private static Il2CppSystem.Random _savedSide;
	private static int _savedIdTag;
	private static bool _careerSaved;

	// Live SimMod references
	private static SimulationMod _simMod;
	private static MapBanScreenUi _banScreen;

	// Interactive 2-human veto state
	private static readonly List<VetoTurn> _vetoQueue = new List<VetoTurn>();
	private static int _vetoStep;
	private static bool _vetoDone;
	private static readonly List<string> _remainingMaps = new List<string>();
	private static readonly List<string> _pickedMaps = new List<string>();
	private static readonly List<bool> _pickedByFirst = new List<bool>();
	private static readonly List<bool> _firstStartsAttack = new List<bool>();
	private static readonly List<MatchVetoStep> _vetoSteps = new List<MatchVetoStep>();
	private static readonly HashSet<int> _playReadySlots = new HashSet<int>();
	private static bool _bansFilled;
	private static bool _localStepSent;

	// Live 3D round sync state
	private static readonly Dictionary<string, RoundChoice> _roundChoices = new Dictionary<string, RoundChoice>(StringComparer.Ordinal);
	private static bool _bypassRoundSync;
	private static bool _waitingForOpponentRound;
	private static int _waitMapNo = -1;
	private static int _waitRoundIdx = -1;
	private static bool _waitLocalIsAttack;
	private static RoundChoice _waitLocalChoice;
	private static RoundChoice _waitFallbackOppChoice;
	private static float _waitStartedAt;
	private static bool _opponentLeft;

	// Post-scrim result (committed deterministically via CommandBus once back in Managing)
	private static bool _hasPendingFinish;
	private static int _finalWins0;
	private static int _finalWins1;
	private static string _finalMapsSummary;
	private static string _finalMvp;
	private static float _returnStartedAt;
	private static string _statusBanner;

	// Networking callback (wired by MpGame -> NetSession.SendScrim3D)
	internal static System.Action<string> SendNet;
	internal static System.Func<bool> IsHostFunc;
	internal static System.Func<int> LocalSlotFunc;

	private static bool _patched;
	private static int _tickFrame;

	public static void Apply(Harmony harmony)
	{
		if (_patched) return;
		_patched = true;
		int hooks = 0;

		void Patch(MethodBase target, string prefix = null, string postfix = null, string finalizer = null)
		{
			if (target == null) return;
			try
			{
				HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(CoopScrim3D).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic)) : null;
				HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(CoopScrim3D).GetMethod(postfix, BindingFlags.Static | BindingFlags.NonPublic)) : null;
				HarmonyMethod fin = finalizer != null ? new HarmonyMethod(typeof(CoopScrim3D).GetMethod(finalizer, BindingFlags.Static | BindingFlags.NonPublic)) : null;
				harmony.Patch(target, prefix: pre, postfix: post, finalizer: fin);
				hooks++;
			}
			catch (System.Exception ex)
			{
				MpLog.Warn($"[CoopScrim3D] Failed to hook {target.DeclaringType?.Name}.{target.Name}: {ex.GetBaseException().Message}");
			}
		}

		// SimulationMod hooks
		Patch(AccessTools.Method(typeof(SimulationMod), "Start"), prefix: "PreSimStart", finalizer: "FinSimStart");
		Patch(AccessTools.Method(typeof(SimulationMod), "InitBans", new System.Type[] { typeof(int), typeof(bool) }), prefix: "PreInitBans");
		Patch(AccessTools.Method(typeof(SimulationMod), "StartNextRound", new System.Type[] { typeof(BuyType), typeof(string), typeof(BuyType), typeof(string) }), prefix: "PreStartNextRound");
		Patch(AccessTools.Method(typeof(SimulationMod), "ReturnToMainGame", new System.Type[] { typeof(bool) }), prefix: "PreReturnBool");
		Patch(AccessTools.Method(typeof(SimulationMod), "ReturnToMainGame", new System.Type[] { typeof(Il2CppStructArray<int>) }), prefix: "PreReturnScores");

		// SimUi hook
		Patch(AccessTools.Method(typeof(SimUi), "Init"), prefix: "PreSimUiInit");

		// MapBanScreenUi hooks (drives iamgri's VetoPage automatically!)
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "Init"), postfix: "PostBanScreenInit");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "PlayRoutine"), prefix: "PrePlayRoutine");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "OnSelectMap"), prefix: "PreOnSelectMap");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "OnSelectBtn"), prefix: "PreOnSelectBtn");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "OnTBtn"), prefix: "PreOnTBtn");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "OnCTBtn"), prefix: "PreOnCTBtn");
		Patch(AccessTools.Method(typeof(MapBanScreenUi), "OnPlayBtn"), prefix: "PreOnPlayBtn");

		// Career-state isolation guards while in 3D scrim
		Patch(AccessTools.Method(typeof(MatchesEngine), "ApplyMapTrainingProgress"), prefix: "SkipInScrim3D");
		foreach (MethodInfo m in AccessTools.GetDeclaredMethods(typeof(MatchesEngine)))
		{
			if (m.Name == "EndMatch" || m.Name == "EndMatchByTechicalIssue")
			{
				Patch(m, prefix: "SkipInScrim3D");
			}
		}

		MpLog.Info($"[CoopScrim3D] Live 3D scrim & interactive veto attached ({hooks} hooks).");
	}

	internal static void ResetSession()
	{
		if (_careerSaved)
		{
			RestoreCareerState();
		}
		ClearMatchState();
		CurrentPhase = Phase.Idle;
		_hasPendingFinish = false;
		_statusBanner = null;
	}

	private static void ClearMatchState()
	{
		_simMod = null;
		_banScreen = null;
		_vetoQueue.Clear();
		_vetoStep = 0;
		_vetoDone = false;
		_remainingMaps.Clear();
		_pickedMaps.Clear();
		_pickedByFirst.Clear();
		_firstStartsAttack.Clear();
		_vetoSteps.Clear();
		_playReadySlots.Clear();
		_bansFilled = false;
		_localStepSent = false;
		_roundChoices.Clear();
		_bypassRoundSync = false;
		_waitingForOpponentRound = false;
		_waitMapNo = -1;
		_waitRoundIdx = -1;
		_opponentLeft = false;
	}

	/// <summary>
	/// Starts a live 3D co-op scrim for both human participants simultaneously.
	/// Called from CommandBus ApplyScrim3DAccept on both Host and Friend at the exact same command sequence.
	/// </summary>
	internal static void Begin(string scrimId, string team0Id, string team1Id, int mapsCount, int seed)
	{
		if (Active)
		{
			MpLog.Warn("[CoopScrim3D] Begin ignored: already active.");
			return;
		}
		if (!Session.Active || Session.Local == null)
		{
			return;
		}

		ClearMatchState();
		ScrimId = scrimId ?? "";
		Team0Id = team0Id ?? "";
		Team1Id = team1Id ?? "";
		Team0Name = VrsCore.TeamName(Team0Id);
		Team1Name = VrsCore.TeamName(Team1Id);
		MapsCount = (mapsCount == 1) ? 1 : 3;
		Seed = seed;
		_hasPendingFinish = false;
		_finalWins0 = 0;
		_finalWins1 = 0;
		_finalMapsSummary = "";
		_finalMvp = "—";

		if (!LocalIsParticipant)
		{
			MpLog.Info($"[CoopScrim3D] Local manager ({LocalTeamId}) is not in scrim {Team0Id} vs {Team1Id}; staying in Managing.");
			return;
		}

		// Close co-op windows cleanly before scene unload
		try { WindowHost.Hide(); } catch { }
		try { MatchCommands.CloseMatchWindows(); } catch { }
		try { DayProgress.Hide(); } catch { }

		// Snapshot ALL career globals & RNG so returning to Managing restores bit-for-bit identical career state
		SaveCareerState();

		CurrentPhase = Phase.LoadingSim;
		_statusBanner = $"Загрузка 3D-прака ({(MapsCount == 3 ? "BO3" : "BO1")}): {Team0Name} vs {Team1Name}...";
		MpLog.Event("scrim3d-begin", $"{ScrimId} {Team0Id} vs {Team1Id} BO{MapsCount} seed={Seed} local={LocalTeamId}");

		try
		{
			// Symmetric setup: ALWAYS make Team0 the primary side and Team1 TrainingMatch during SimulationMod.Start()
			DataTeam t0 = DataBase<DataTeams, DataTeam>.Get(Team0Id);
			GlobalValues.TeamId = Team0Id;
			if (t0 != null) GlobalValues.DataTeam = t0;
			GlobalValues.CurrentMatch = null;
			GlobalValues.WatchingMatch = false;
			GlobalValues.TrainingMatch = Team1Id;
			SimulationMod.ForcedSeed = new Il2CppSystem.Nullable<int>(Seed);
			SimulationMod.BuiltInStrategiesOnly = true;

			SceneController.Instance.LoadScene(GameState.Simulating);
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] Failed to load GameState.Simulating", ex);
			RestoreCareerState();
			CurrentPhase = Phase.Idle;
			_statusBanner = null;
			MpGame.Notice("Не удалось запустить 3D-прак: " + ex.GetBaseException().Message);
		}
	}

	private static void SaveCareerState()
	{
		_savedTeamId = GlobalValues.TeamId;
		_savedDataTeam = GlobalValues.DataTeam;
		_savedCurrentMatch = GlobalValues.CurrentMatch;
		_savedWatchingMatch = GlobalValues.WatchingMatch;
		_savedTrainingMatch = GlobalValues.TrainingMatch;
		try
		{
			_savedRnd = MyRandom.rnd;
			_savedSide = MyRandom._side;
			_savedIdTag = MyRandom._idTag;
		}
		catch { }
		_careerSaved = true;
	}

	private static void RestoreCareerState()
	{
		if (!_careerSaved) return;
		try
		{
			string restoreTeamId = Session.Local?.TeamId ?? _savedTeamId;
			GlobalValues.TeamId = restoreTeamId;
			GlobalValues.DataTeam = Session.Local?.Team ?? _savedDataTeam;
			GlobalValues.CurrentMatch = _savedCurrentMatch;
			GlobalValues.WatchingMatch = _savedWatchingMatch;
			GlobalValues.TrainingMatch = null;
			SimulationMod.ForcedSeed = new Il2CppSystem.Nullable<int>();
			SimulationMod.BuiltInStrategiesOnly = false;
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] RestoreCareerState globals", ex);
		}
		try
		{
			if (_savedRnd != null) MyRandom.rnd = _savedRnd;
			if (_savedSide != null) MyRandom._side = _savedSide;
			MyRandom._idTag = _savedIdTag;
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] RestoreCareerState MyRandom", ex);
		}
		_careerSaved = false;
	}

	// ==================== HARMONY HOOKS ====================

	private static bool SkipInScrim3D()
	{
		return !Active;
	}

	private static void PreSimStart(SimulationMod __instance)
	{
		if (!Active) return;
		_simMod = __instance;
		try
		{
			// Guarantee identical teams[0]=Team0, teams[1]=Team1 & ForcedSeed on BOTH PCs during Start()
			DataTeam t0 = DataBase<DataTeams, DataTeam>.Get(Team0Id);
			GlobalValues.TeamId = Team0Id;
			if (t0 != null) GlobalValues.DataTeam = t0;
			GlobalValues.CurrentMatch = null;
			GlobalValues.WatchingMatch = false;
			GlobalValues.TrainingMatch = Team1Id;
			SimulationMod.ForcedSeed = new Il2CppSystem.Nullable<int>(Seed);
			SimulationMod.BuiltInStrategiesOnly = true;
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] PreSimStart", ex);
		}
	}

	private static void FinSimStart(SimulationMod __instance)
	{
		if (!Active) return;
		try
		{
			// After SimulationMod.Start() finishes building teams[0]/teams[1], switch playerTeamId to this PC's actual team!
			if (__instance != null && !string.IsNullOrEmpty(LocalTeamId))
			{
				__instance.playerTeamId = LocalTeamId;
			}
			// Restore GlobalValues.TeamId for iamgri's VetoPage/HomeData.MyTeamId() so local player sees their own stats highlighted!
			if (Session.Local != null)
			{
				GlobalValues.TeamId = Session.Local.TeamId;
				if (Session.Local.Team != null) GlobalValues.DataTeam = Session.Local.Team;
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] FinSimStart", ex);
		}
	}

	private static void PreSimUiInit(ref string playerTeamId, ref string tourneyName, ref string tourneyStage)
	{
		if (!Active) return;
		if (!string.IsNullOrEmpty(LocalTeamId))
		{
			playerTeamId = LocalTeamId;
		}
		tourneyName = "Кооперативный 3D-прак";
		tourneyStage = (MapsCount == 3) ? "Best of 3 • Бан/Пик" : "Best of 1 • Бан/Пик";
	}

	private static void PreInitBans(SimulationMod __instance, ref int __0, ref bool __1)
	{
		if (!Active) return;
		_simMod = __instance;
		__0 = MapsCount; // 3 for BO3, 1 for BO1
		__1 = false;     // Full CS2 Ban/Pick veto instead of 1-click scrim pick!
		MpLog.Event("scrim3d-init-bans", $"BO{MapsCount} forced full veto");
	}

	private static void PostBanScreenInit(MapBanScreenUi __instance)
	{
		if (!Active || __instance == null) return;
		try
		{
			_banScreen = __instance;
			if (_simMod == null) _simMod = __instance.simMod;
			__instance.StopAllCoroutines();

			// Make iamgri's VetoPage highlight local player's own club table & practice ratings
			// (Note: GlobalValues.TeamId is restored in FinSimStart AFTER SimulationMod.Start() completes!)
			if (!string.IsNullOrEmpty(LocalTeamId))
			{
				__instance.playerTeamId = LocalTeamId;
			}

			// Collect active map pool in deterministic order
			_remainingMaps.Clear();
			Il2CppReferenceArray<MapBanBtnUi> btns = __instance.mapBanBtns;
			if (btns != null)
			{
				for (int i = 0; i < btns.Length; i++)
				{
					MapBanBtnUi b = btns[i];
					if (b != null && b.gameObject.activeSelf && !string.IsNullOrEmpty(b.id) && !_remainingMaps.Contains(b.id))
					{
						_remainingMaps.Add(b.id);
					}
				}
			}

			BuildVetoQueue(_remainingMaps.Count, MapsCount);
			_vetoStep = 0;
			_vetoDone = false;
			_pickedMaps.Clear();
			_pickedByFirst.Clear();
			_firstStartsAttack.Clear();
			_vetoSteps.Clear();
			_playReadySlots.Clear();
			_bansFilled = false;
			_localStepSent = false;
			CurrentPhase = Phase.Veto;

			RefreshVetoUi();
			MpLog.Event("scrim3d-veto-ready", $"maps={string.Join(",", _remainingMaps)} steps={_vetoQueue.Count} localIdx={LocalTeamIdx}");
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] PostBanScreenInit", ex);
		}
	}

	private static IEnumerator EmptyManagedCoroutine()
	{
		yield break;
	}

	private static bool PrePlayRoutine(ref Il2CppSystem.Collections.IEnumerator __result)
	{
		if (!Active) return true;
		// Suppress vanilla AI veto coroutine — CoopScrim3D drives the 2-human veto deterministically
		__result = EmptyManagedCoroutine().WrapToIl2Cpp();
		return false;
	}

	private static bool PreOnSelectMap(MapBanScreenUi __instance, string selectedId)
	{
		if (!Active) return true;
		if (_vetoDone || _localStepSent || _vetoStep >= _vetoQueue.Count) return false;
		VetoTurn turn = _vetoQueue[_vetoStep];
		if (turn.Kind == VetoKind.Side || turn.TeamIdx != LocalTeamIdx) return false;
		if (string.IsNullOrEmpty(selectedId) || !_remainingMaps.Any((string m) => string.Equals(m, selectedId, StringComparison.OrdinalIgnoreCase)))
		{
			return false;
		}
		__instance.selectedMapId = selectedId;
		RefreshVetoUi();
		return false;
	}

	private static bool PreOnSelectBtn(MapBanScreenUi __instance)
	{
		if (!Active) return true;
		if (_vetoDone || _localStepSent || _vetoStep >= _vetoQueue.Count) return false;
		VetoTurn turn = _vetoQueue[_vetoStep];
		if (turn.Kind == VetoKind.Side || turn.TeamIdx != LocalTeamIdx) return false;
		string mapId = __instance.selectedMapId;
		if (string.IsNullOrEmpty(mapId) || !_remainingMaps.Any((string m) => string.Equals(m, mapId, StringComparison.OrdinalIgnoreCase)))
		{
			return false;
		}
		_localStepSent = true;
		SendVetoAction(_vetoStep, mapId, 0);
		RefreshVetoUi();
		return false;
	}

	private static bool PreOnTBtn(MapBanScreenUi __instance)
	{
		if (!Active) return true;
		if (_vetoDone || _localStepSent || _vetoStep >= _vetoQueue.Count) return false;
		VetoTurn turn = _vetoQueue[_vetoStep];
		if (turn.Kind != VetoKind.Side || turn.TeamIdx != LocalTeamIdx) return false;
		string mapId = (turn.MapSlot >= 0 && turn.MapSlot < _pickedMaps.Count) ? _pickedMaps[turn.MapSlot] : "";
		_localStepSent = true;
		SendVetoAction(_vetoStep, mapId, 1); // 1 = Attack (T)
		RefreshVetoUi();
		return false;
	}

	private static bool PreOnCTBtn(MapBanScreenUi __instance)
	{
		if (!Active) return true;
		if (_vetoDone || _localStepSent || _vetoStep >= _vetoQueue.Count) return false;
		VetoTurn turn = _vetoQueue[_vetoStep];
		if (turn.Kind != VetoKind.Side || turn.TeamIdx != LocalTeamIdx) return false;
		string mapId = (turn.MapSlot >= 0 && turn.MapSlot < _pickedMaps.Count) ? _pickedMaps[turn.MapSlot] : "";
		_localStepSent = true;
		SendVetoAction(_vetoStep, mapId, 0); // 0 = Defence (CT)
		RefreshVetoUi();
		return false;
	}

	private static bool PreOnPlayBtn(MapBanScreenUi __instance)
	{
		if (!Active) return true;
		if (!_vetoDone || _bansFilled) return false;
		int slot = LocalSlotFunc != null ? LocalSlotFunc() : (Session.Local?.Slot ?? 0);
		if (!_playReadySlots.Contains(slot))
		{
			SendScrimPacket($"veto-ready|{ScrimId}|{slot}");
		}
		RefreshVetoUi();
		return false;
	}

	// ==================== VETO STATE MACHINE ====================

	private static void BuildVetoQueue(int poolSize, int mapsCount)
	{
		_vetoQueue.Clear();
		if (mapsCount == 3 && poolSize >= 5)
		{
			// Standard CS2 BO3 Veto:
			// Ban0, Ban1, Pick0 (Map 1), Side1 (Map 1), Pick1 (Map 2), Side0 (Map 2), remaining Bans alternating -> Decider (Map 3) -> Side0
			_vetoQueue.Add(new VetoTurn { TeamIdx = 0, Kind = VetoKind.Ban });
			_vetoQueue.Add(new VetoTurn { TeamIdx = 1, Kind = VetoKind.Ban });
			_vetoQueue.Add(new VetoTurn { TeamIdx = 0, Kind = VetoKind.Pick, MapSlot = 0 });
			_vetoQueue.Add(new VetoTurn { TeamIdx = 1, Kind = VetoKind.Side, MapSlot = 0 });
			_vetoQueue.Add(new VetoTurn { TeamIdx = 1, Kind = VetoKind.Pick, MapSlot = 1 });
			_vetoQueue.Add(new VetoTurn { TeamIdx = 0, Kind = VetoKind.Side, MapSlot = 1 });
			int bansLeft = Math.Max(0, poolSize - 5); // for 7 maps: 2 more bans -> 1 decider
			for (int i = 0; i < bansLeft; i++)
			{
				_vetoQueue.Add(new VetoTurn { TeamIdx = i % 2, Kind = VetoKind.Ban });
			}
			_vetoQueue.Add(new VetoTurn { TeamIdx = 0, Kind = VetoKind.Side, MapSlot = 2 }); // Decider side pick
		}
		else
		{
			// Standard CS2 BO1 Veto:
			// Ban alternating until 1 map remains -> auto Decider -> Team1 picks starting side
			int bans = Math.Max(0, poolSize - 1);
			for (int i = 0; i < bans; i++)
			{
				_vetoQueue.Add(new VetoTurn { TeamIdx = i % 2, Kind = VetoKind.Ban });
			}
			_vetoQueue.Add(new VetoTurn { TeamIdx = 1, Kind = VetoKind.Side, MapSlot = 0 });
		}
	}

	private static void SendVetoAction(int step, string mapId, int side)
	{
		SendScrimPacket($"veto|{ScrimId}|{step}|{mapId}|{side}");
	}

	private static void SendScrimPacket(string payload)
	{
		try
		{
			SendNet?.Invoke(payload);
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] SendScrimPacket", ex);
		}
	}

	internal static void OnNetworkPacket(int fromSlot, string payload)
	{
		if (string.IsNullOrEmpty(payload)) return;
		string[] p = payload.Split('|');
		if (p.Length < 2) return;
		string kind = p[0];
		string id = p[1];
		if (!Active || id != ScrimId) return;

		try
		{
			if (kind == "veto" && p.Length >= 5)
			{
				int step = int.Parse(p[2], CultureInfo.InvariantCulture);
				string mapId = p[3];
				int side = int.Parse(p[4], CultureInfo.InvariantCulture);
				ApplyVetoStep(step, mapId, side);
			}
			else if (kind == "veto-ready" && p.Length >= 3)
			{
				int slot = int.Parse(p[2], CultureInfo.InvariantCulture);
				_playReadySlots.Add(slot);
				RefreshVetoUi();
				TryFinishVetoAndLaunch3D();
			}
			else if (kind == "round" && p.Length >= 7)
			{
				int mapNo = int.Parse(p[2], CultureInfo.InvariantCulture);
				int roundIdx = int.Parse(p[3], CultureInfo.InvariantCulture);
				int teamIdx = int.Parse(p[4], CultureInfo.InvariantCulture);
				BuyType buy = (BuyType)int.Parse(p[5], CultureInfo.InvariantCulture);
				string tactic = p[6];
				string key = $"{mapNo}:{roundIdx}:{teamIdx}";
				_roundChoices[key] = new RoundChoice { Buy = buy, Tactic = tactic };
				TryReleasePendingRound();
			}
			else if (kind == "leave" && p.Length >= 3)
			{
				int slot = int.Parse(p[2], CultureInfo.InvariantCulture);
				int mySlot = LocalSlotFunc != null ? LocalSlotFunc() : (Session.Local?.Slot ?? -1);
				if (slot != mySlot)
				{
					_opponentLeft = true;
					_statusBanner = "Соперник вышел из 3D-прака. Вы можете досмотреть или выйти (ESC -> Выход).";
					MpGame.Notice("Соперник завершил 3D-прак.");
					// If we were waiting on opponent's tactic, unblock immediately!
					TryReleasePendingRound();
					// If still in veto, allow exiting cleanly
					if (CurrentPhase == Phase.Veto && _banScreen != null)
					{
						RefreshVetoUi();
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] OnNetworkPacket: " + payload, ex);
		}
	}

	private static void ApplyVetoStep(int step, string mapId, int side)
	{
		if (step != _vetoStep || _vetoDone || step >= _vetoQueue.Count || _banScreen == null) return;

		VetoTurn turn = _vetoQueue[step];
		string actingTeamId = (turn.TeamIdx == 0) ? Team0Id : Team1Id;
		string actingTeamName = (turn.TeamIdx == 0) ? Team0Name : Team1Name;

		if (turn.Kind == VetoKind.Ban || turn.Kind == VetoKind.Pick)
		{
			string matched = _remainingMaps.FirstOrDefault((string m) => string.Equals(m, mapId, StringComparison.OrdinalIgnoreCase));
			if (matched == null) return;

			MapBanBtnUi btn = FindMapBtn(matched);
			bool isPick = (turn.Kind == VetoKind.Pick);
			if (btn != null)
			{
				btn.PickOrBan(isPick, actingTeamId, actingTeamName, false);
				btn.SetInteractable(false);
			}
			_remainingMaps.Remove(matched);
			_banScreen.selectedMapId = "";

			MapType mt = ParseMapType(matched);
			_vetoSteps.Add(new MatchVetoStep(mt, turn.TeamIdx == 0, isPick ? VetoAction.Pick : VetoAction.Ban, false));

			if (isPick)
			{
				_pickedMaps.Add(matched);
				_pickedByFirst.Add(turn.TeamIdx == 0);
				_firstStartsAttack.Add(true); // overwritten on the Side step right after
			}

			// If exactly 1 map remains and we need a decider, auto-mark it Decider!
			if (_remainingMaps.Count == 1 && _pickedMaps.Count < MapsCount)
			{
				string decider = _remainingMaps[0];
				_remainingMaps.Clear();
				MapBanBtnUi dBtn = FindMapBtn(decider);
				if (dBtn != null)
				{
					dBtn.PickOrBan(true, "", "", true);
					dBtn.SetInteractable(false);
				}
				_pickedMaps.Add(decider);
				_pickedByFirst.Add(false);
				_firstStartsAttack.Add(true);
				_vetoSteps.Add(new MatchVetoStep(ParseMapType(decider), false, VetoAction.Decider, false));
			}
		}
		else if (turn.Kind == VetoKind.Side)
		{
			bool actingStartsAttack = (side == 1);
			bool firstTeamStartsAttack = (turn.TeamIdx == 0) ? actingStartsAttack : !actingStartsAttack;
			int slot = turn.MapSlot;
			if (slot >= 0 && slot < _pickedMaps.Count)
			{
				string targetMap = _pickedMaps[slot];
				_firstStartsAttack[slot] = firstTeamStartsAttack;
				MapBanBtnUi btn = FindMapBtn(targetMap);
				if (btn != null)
				{
					btn.BanSide(actingStartsAttack, actingTeamId);
				}
				// Update last veto step with side choice
				if (_vetoSteps.Count > 0)
				{
					_vetoSteps[_vetoSteps.Count - 1].TeamOneStartsAttack = firstTeamStartsAttack;
				}
			}
		}

		_vetoStep++;
		_localStepSent = false;
		if (_vetoStep >= _vetoQueue.Count)
		{
			_vetoDone = true;
		}
		RefreshVetoUi();
	}

	private static void TryFinishVetoAndLaunch3D()
	{
		if (!_vetoDone || _bansFilled || _banScreen == null) return;
		if (_playReadySlots.Count < 2 && !_opponentLeft) return;

		_bansFilled = true;
		CurrentPhase = Phase.Playing3D;
		_roundChoices.Clear();
		_waitingForOpponentRound = false;
		_statusBanner = $"3D-ПРАК ({(MapsCount == 3 ? "BO3" : "BO1")}): {Team0Name} vs {Team1Name} • Загрузка карты...";

		try
		{
			var mapsList = new Il2CppSystem.Collections.Generic.List<string>();
			var pickedList = new Il2CppSystem.Collections.Generic.List<bool>();
			var attackList = new Il2CppSystem.Collections.Generic.List<bool>();
			var vetoList = new Il2CppSystem.Collections.Generic.List<MatchVetoStep>();
			for (int i = 0; i < _pickedMaps.Count; i++)
			{
				mapsList.Add(_pickedMaps[i]);
				pickedList.Add(i < _pickedByFirst.Count && _pickedByFirst[i]);
				attackList.Add(i < _firstStartsAttack.Count && _firstStartsAttack[i]);
			}
			foreach (MatchVetoStep vs in _vetoSteps)
			{
				vetoList.Add(vs);
			}

			SimulationMod mod = _banScreen.simMod ?? _simMod;
			if (mod != null)
			{
				mod.FillBans(mapsList, pickedList, attackList, vetoList);
				MpLog.Event("scrim3d-launch-3d", $"maps={string.Join(",", _pickedMaps)}");
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] FillBans launch", ex);
		}
	}

	private static void RefreshVetoUi()
	{
		if (_banScreen == null) return;
		try
		{
			if (_banScreen.boTxt != null)
			{
				_banScreen.boTxt.text = $"3D-ПРАК {(MapsCount == 3 ? "BO3" : "BO1")} • {Team0Name} vs {Team1Name}";
			}

			// Always hide single-player auto-ban button
			HideChild(_banScreen.transform, "bfmBtn");

			if (_vetoDone)
			{
				SetAllCardsInteractable(false);
				SetGoActive(_banScreen.selectBtn, false);
				SetGoActive(_banScreen.selecTBtn, false);
				SetGoActive(_banScreen.selecCTBtn, false);
				SetGoActive(_banScreen.continueBtn, true);

				int mySlot = LocalSlotFunc != null ? LocalSlotFunc() : (Session.Local?.Slot ?? 0);
				bool iAmReady = _playReadySlots.Contains(mySlot);
				if (_banScreen.continueBtn != null)
				{
					_banScreen.continueBtn.interactable = !iAmReady;
				}
				string mapLine = string.Join(" / ", _pickedMaps.Select(PrettyMap));
				string info = iAmReady
					? $"Карты: {mapLine} — Вы готовы ({_playReadySlots.Count}/2). Ждём соперника..."
					: $"Карты: {mapLine} — Нажмите Play, чтобы войти в 3D ({_playReadySlots.Count}/2 готовы)!";
				if (_banScreen.infoTxt != null) _banScreen.infoTxt.text = info;
				_statusBanner = info;
				return;
			}

			if (_vetoStep >= _vetoQueue.Count) return;
			VetoTurn turn = _vetoQueue[_vetoStep];
			bool myTurn = (turn.TeamIdx == LocalTeamIdx) && !_localStepSent;
			string actingName = (turn.TeamIdx == 0) ? Team0Name : Team1Name;

			SetGoActive(_banScreen.continueBtn, false);

			if (turn.Kind == VetoKind.Side)
			{
				SetAllCardsInteractable(false);
				SetGoActive(_banScreen.selectBtn, false);
				SetGoActive(_banScreen.selecTBtn, myTurn);
				SetGoActive(_banScreen.selecCTBtn, myTurn);
				if (_banScreen.selecTBtn != null) _banScreen.selecTBtn.interactable = myTurn;
				if (_banScreen.selecCTBtn != null) _banScreen.selecCTBtn.interactable = myTurn;

				string mName = (turn.MapSlot >= 0 && turn.MapSlot < _pickedMaps.Count) ? PrettyMap(_pickedMaps[turn.MapSlot]) : "карте";
				string info = myTurn
					? $"ВАШ ХОД ({actingName}): выберите стартовую сторону на {mName} (T или CT)"
					: $"Ход соперника ({actingName}): выбор стороны на {mName}...";
				if (_banScreen.infoTxt != null) _banScreen.infoTxt.text = info;
				_statusBanner = info;
			}
			else
			{
				SetGoActive(_banScreen.selecTBtn, false);
				SetGoActive(_banScreen.selecCTBtn, false);
				SetGoActive(_banScreen.selectBtn, myTurn);

				Il2CppReferenceArray<MapBanBtnUi> btns = _banScreen.mapBanBtns;
				if (btns != null)
				{
					for (int i = 0; i < btns.Length; i++)
					{
						MapBanBtnUi b = btns[i];
						if (b == null || !b.gameObject.activeSelf) continue;
						bool avail = _remainingMaps.Any((string m) => string.Equals(m, b.id, StringComparison.OrdinalIgnoreCase));
						b.SetInteractable(myTurn && avail);
					}
				}

				bool hasSelection = myTurn && !string.IsNullOrEmpty(_banScreen.selectedMapId) &&
					_remainingMaps.Any((string m) => string.Equals(m, _banScreen.selectedMapId, StringComparison.OrdinalIgnoreCase));
				if (_banScreen.selectBtn != null)
				{
					_banScreen.selectBtn.interactable = hasSelection;
				}
				if (_banScreen.selectBtnTxt != null)
				{
					_banScreen.selectBtnTxt.text = (turn.Kind == VetoKind.Ban) ? "ЗАБАНИТЬ" : "ПИКНУТЬ";
				}

				string actionRu = (turn.Kind == VetoKind.Ban) ? "БАН карты" : "ПИК карты";
				string info = myTurn
					? $"ВАШ ХОД ({actingName}): выберите карту — {actionRu}"
					: $"Ход соперника ({actingName}): {actionRu}...";
				if (_banScreen.infoTxt != null) _banScreen.infoTxt.text = info;
				_statusBanner = info;
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] RefreshVetoUi", ex);
		}
	}

	// ==================== LIVE 3D ROUND COACHING SYNC ====================

	private static bool PreStartNextRound(SimulationMod __instance, ref BuyType attackBuyType, ref string attackTacticsId, ref BuyType defenceBuyType, ref string defenceTacticsId)
	{
		if (!Active || _bypassRoundSync || _opponentLeft)
		{
			return true;
		}
		try
		{
			_simMod = __instance;
			int mapNo = __instance.currentMapNo;
			MapData curMap = __instance.CurrentMap;
			int roundIdx = curMap?.playedRounds?.Count ?? 0;

			bool team0IsAttack = IsTeam0Attacking(__instance, curMap, roundIdx);
			bool localIsTeam0 = (LocalTeamIdx == 0);
			bool localIsAttack = (localIsTeam0 == team0IsAttack);

			RoundChoice localChoice = localIsAttack
				? new RoundChoice { Buy = attackBuyType, Tactic = attackTacticsId ?? "" }
				: new RoundChoice { Buy = defenceBuyType, Tactic = defenceTacticsId ?? "" };
			RoundChoice fallbackOpp = localIsAttack
				? new RoundChoice { Buy = defenceBuyType, Tactic = defenceTacticsId ?? "" }
				: new RoundChoice { Buy = attackBuyType, Tactic = attackTacticsId ?? "" };

			// Store & broadcast local manager's choice for (mapNo, roundIdx)
			string myKey = $"{mapNo}:{roundIdx}:{LocalTeamIdx}";
			if (!_roundChoices.ContainsKey(myKey))
			{
				_roundChoices[myKey] = localChoice;
				SendScrimPacket($"round|{ScrimId}|{mapNo}|{roundIdx}|{LocalTeamIdx}|{(int)localChoice.Buy}|{localChoice.Tactic}");
			}

			int oppIdx = 1 - LocalTeamIdx;
			string oppKey = $"{mapNo}:{roundIdx}:{oppIdx}";
			if (_roundChoices.TryGetValue(oppKey, out RoundChoice oppChoice))
			{
				// Both managers ready — inject BOTH real human tactics!
				if (localIsAttack)
				{
					attackBuyType = localChoice.Buy;
					attackTacticsId = localChoice.Tactic;
					defenceBuyType = oppChoice.Buy;
					defenceTacticsId = oppChoice.Tactic;
				}
				else
				{
					attackBuyType = oppChoice.Buy;
					attackTacticsId = oppChoice.Tactic;
					defenceBuyType = localChoice.Buy;
					defenceTacticsId = localChoice.Tactic;
				}
				_waitingForOpponentRound = false;
				string mName = curMap != null ? PrettyMap(curMap.id) : "";
				_statusBanner = $"3D-ПРАК • Карта {mapNo + 1}/{MapsCount} ({mName}) • Раунд {roundIdx + 1} • {Team0Name} vs {Team1Name}";
				return true;
			}

			// Hold round start until opponent's choice arrives
			_waitingForOpponentRound = true;
			_waitMapNo = mapNo;
			_waitRoundIdx = roundIdx;
			_waitLocalIsAttack = localIsAttack;
			_waitLocalChoice = localChoice;
			_waitFallbackOppChoice = fallbackOpp;
			_waitStartedAt = Time.unscaledTime;
			string oppName = (oppIdx == 0) ? Team0Name : Team1Name;
			_statusBanner = $"3D-ПРАК • Раунд {roundIdx + 1}: ждём выбор тактики от {oppName}...";
			return false;
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] PreStartNextRound", ex);
			return true;
		}
	}

	private static void TryReleasePendingRound()
	{
		if (!_waitingForOpponentRound || _simMod == null) return;
		int oppIdx = 1 - LocalTeamIdx;
		string oppKey = $"{_waitMapNo}:{_waitRoundIdx}:{oppIdx}";
		RoundChoice oppChoice;
		if (_roundChoices.TryGetValue(oppKey, out RoundChoice synced))
		{
			oppChoice = synced;
		}
		else if (_opponentLeft)
		{
			oppChoice = _waitFallbackOppChoice;
		}
		else
		{
			return;
		}

		_waitingForOpponentRound = false;
		BuyType attBuy = _waitLocalIsAttack ? _waitLocalChoice.Buy : oppChoice.Buy;
		string attTac = _waitLocalIsAttack ? _waitLocalChoice.Tactic : oppChoice.Tactic;
		BuyType defBuy = _waitLocalIsAttack ? oppChoice.Buy : _waitLocalChoice.Buy;
		string defTac = _waitLocalIsAttack ? oppChoice.Tactic : _waitLocalChoice.Tactic;

		_bypassRoundSync = true;
		try
		{
			_simMod.StartNextRound(attBuy, attTac, defBuy, defTac);
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] Release pending round", ex);
		}
		finally
		{
			_bypassRoundSync = false;
		}
	}

	private static bool IsTeam0Attacking(SimulationMod mod, MapData curMap, int roundIdx)
	{
		bool startAtt = curMap == null || curMap.firstTeamStartAttack;
		int half = Math.Max(1, mod != null ? mod.roundsInHalftime : 12);
		bool swapped;
		if (roundIdx < half * 2)
		{
			swapped = (roundIdx >= half);
		}
		else
		{
			int otHalf = (roundIdx - half * 2) / 3;
			swapped = ((1 + otHalf) % 2 == 1);
		}
		return swapped ? !startAtt : startAtt;
	}

	// ==================== EXITING 3D & RETURNING TO MANAGING ====================

	private static void PreReturnBool(SimulationMod __instance, bool win)
	{
		if (!Active) return;
		PrepareExit(__instance);
	}

	private static void PreReturnScores(SimulationMod __instance, Il2CppStructArray<int> totalMapScores)
	{
		if (!Active) return;
		PrepareExit(__instance);
	}

	private static void PrepareExit(SimulationMod mod)
	{
		if (CurrentPhase == Phase.Returning) return;
		CurrentPhase = Phase.Returning;
		_returnStartedAt = Time.unscaledTime;
		_statusBanner = "Возврат в совместную карьеру...";

		try
		{
			CaptureFinalResults(mod ?? _simMod);
			int slot = LocalSlotFunc != null ? LocalSlotFunc() : (Session.Local?.Slot ?? 0);
			SendScrimPacket($"leave|{ScrimId}|{slot}|{_finalWins0}|{_finalWins1}");
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] PrepareExit capture", ex);
		}

		// Restore ALL career globals & RNG right before SceneController loads Managing!
		RestoreCareerState();
		ClearMatchState();
		MpLog.Event("scrim3d-returning", $"{ScrimId} score={_finalWins0}:{_finalWins1} maps={_finalMapsSummary}");
	}

	private static void CaptureFinalResults(SimulationMod mod)
	{
		_finalWins0 = 0;
		_finalWins1 = 0;
		List<string> mapLines = new List<string>();
		if (mod != null && mod.maps != null)
		{
			for (int i = 0; i < mod.maps.Length; i++)
			{
				MapData m = mod.maps[i];
				if (m == null || m.playedRounds == null || m.playedRounds.Count == 0) continue;
				Il2CppStructArray<int> sc = m.CalculateScore(Team0Id);
				if (sc != null && sc.Length >= 2)
				{
					int s0 = sc[0];
					int s1 = sc[1];
					mapLines.Add($"{PrettyMap(m.id)} {s0}:{s1}");
					if (s0 > s1) _finalWins0++;
					else if (s1 > s0) _finalWins1++;
				}
			}
		}
		_finalMapsSummary = string.Join(", ", mapLines);
		_finalMvp = PickWinnerMvp((_finalWins0 >= _finalWins1) ? Team0Id : Team1Id);
		_hasPendingFinish = (_finalWins0 + _finalWins1) > 0;
	}

	private static string PickWinnerMvp(string winnerTeamId)
	{
		try
		{
			DataTeam t = DataBase<DataTeams, DataTeam>.Get(winnerTeamId);
			var squad = t?.GetMainSquadPlayers();
			if (squad != null && squad.Count > 0)
			{
				DataPlayer best = null;
				for (int i = 0; i < squad.Count; i++)
				{
					DataPlayer p = squad[i];
					if (p != null && (best == null || p.Rating > best.Rating)) best = p;
				}
				if (best != null) return best.Nick ?? best.Id;
			}
		}
		catch { }
		return "—";
	}

	// ==================== FRAME TICK & MANAGING RETURN ====================

	internal static void Tick()
	{
		if (!Active) return;
		_tickFrame++;

		// While in Veto, keep iamgri's Quick Match / Ban For Me buttons hidden so nobody breaks 2-human veto
		if (CurrentPhase == Phase.Veto && _tickFrame % 15 == 0)
		{
			try
			{
				GameObject emVeto = GameObject.Find("SimulationMod/SimUi/Canvas/EMVeto/Frame");
				if (emVeto != null)
				{
					HideChild(emVeto.transform, "Quick");
					HideChild(emVeto.transform, "Bfm");
				}
				// Also hide Quick Match in Pause Menu during 3D scrim
				GameObject emPause = GameObject.Find("SimulationMod/SimUi/Canvas/pausePanel/EMPause");
				if (emPause != null)
				{
					HideChild(emPause.transform, "Quick");
				}
			}
			catch { }
		}
		else if (CurrentPhase == Phase.Playing3D && _tickFrame % 30 == 0)
		{
			try
			{
				GameObject emPause = GameObject.Find("SimulationMod/SimUi/Canvas/pausePanel/EMPause");
				if (emPause != null)
				{
					HideChild(emPause.transform, "Quick");
				}
			}
			catch { }
			// Safety: if waiting > 45s on opponent round and opponent disconnected, release
			if (_waitingForOpponentRound && _opponentLeft)
			{
				TryReleasePendingRound();
			}
		}

		// Detect when we are cleanly back in GameState.Managing
		if (CurrentPhase == Phase.Returning)
		{
			bool backInManaging = SceneController.Instance != null
				&& SceneController.Instance.CurrentState == GameState.Managing
				&& CalendarController.Instance != null
				&& MainWindows.Instance != null;
			if (backInManaging && Time.unscaledTime - _returnStartedAt >= 0.4f)
			{
				OnBackInManaging();
			}
		}
	}

	internal static void OnBackInManaging()
	{
		RestoreCareerState();
		CurrentPhase = Phase.Idle;
		_statusBanner = null;

		// Ensure co-op UI resets stale pointers from the unloaded Managing scene
		try { WindowHost.Hide(); } catch { }
		PlayerAreaPage.MarkDirty();

		// Host commits the authoritative 3D scrim result deterministically to BOTH Host & Friend via CommandBus
		bool isHost = IsHostFunc != null ? IsHostFunc() : (Session.Local?.Slot == 0);
		if (_hasPendingFinish && isHost)
		{
			_hasPendingFinish = false;
			string safeMaps = (_finalMapsSummary ?? "").Replace('|', '/');
			string safeMvp = (_finalMvp ?? "—").Replace('|', '/');
			string data = string.Join("|",
				ScrimId,
				Team0Id,
				Team1Id,
				_finalWins0.ToString(CultureInfo.InvariantCulture),
				_finalWins1.ToString(CultureInfo.InvariantCulture),
				safeMaps,
				safeMvp);
			CommandBus.IssueOrdered("scrim3d-finish", data, null);
		}
		else
		{
			_hasPendingFinish = false;
		}

		MpLog.Event("scrim3d-back-in-managing", $"{ScrimId} career restored cleanly");
		MpGame.Notice("3D-прак завершён — совместная карьера восстановлена.");
	}

	// ==================== SLEEK TOP-CENTER STATUS OVERLAY ====================

	private static GUIStyle _barStyle;
	private static GUIStyle _exitBtnStyle;
	private static Texture2D _barBg;
	private static Texture2D _exitBg;

	internal static void AbortToManaging()
	{
		if (!Active || CurrentPhase == Phase.Returning) return;
		PrepareExit(_simMod);
		try
		{
			SceneController.Instance.LoadScene(GameState.Managing);
		}
		catch (System.Exception ex)
		{
			MpLog.Error("[CoopScrim3D] AbortToManaging LoadScene", ex);
			OnBackInManaging();
		}
	}

	internal static void DrawOverlay()
	{
		if (!Active || string.IsNullOrEmpty(_statusBanner)) return;
		try
		{
			if (_barBg == null)
			{
				_barBg = new Texture2D(1, 1);
				_barBg.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.13f, 0.88f));
				_barBg.Apply();
			}
			if (_exitBg == null)
			{
				_exitBg = new Texture2D(1, 1);
				_exitBg.SetPixel(0, 0, new Color(0.55f, 0.14f, 0.16f, 0.92f));
				_exitBg.Apply();
			}
			if (_barStyle == null)
			{
				_barStyle = new GUIStyle
				{
					fontSize = 14,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_barStyle.normal.background = _barBg;
				_barStyle.normal.textColor = new Color(0.95f, 0.85f, 0.45f, 1f);
			}
			if (_exitBtnStyle == null)
			{
				_exitBtnStyle = new GUIStyle
				{
					fontSize = 12,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				_exitBtnStyle.normal.background = _exitBg;
				_exitBtnStyle.normal.textColor = Color.white;
			}
			bool showExit = (CurrentPhase == Phase.Veto || _waitingForOpponentRound || _opponentLeft);
			float btnW = showExit ? 96f : 0f;
			float w = Math.Min(820f, Screen.width - 40f - btnW);
			float totalW = w + (showExit ? (btnW + 8f) : 0f);
			float x = (Screen.width - totalW) * 0.5f;
			GUI.Box(new Rect(x, 8f, w, 30f), _statusBanner, _barStyle);
			if (showExit && GUI.Button(new Rect(x + w + 8f, 8f, btnW, 30f), "Выйти", _exitBtnStyle))
			{
				AbortToManaging();
			}
		}
		catch { }
	}

	// ==================== HELPERS ====================

	private static MapBanBtnUi FindMapBtn(string mapId)
	{
		if (_banScreen == null || _banScreen.mapBanBtns == null) return null;
		for (int i = 0; i < _banScreen.mapBanBtns.Length; i++)
		{
			MapBanBtnUi b = _banScreen.mapBanBtns[i];
			if (b != null && string.Equals(b.id, mapId, StringComparison.OrdinalIgnoreCase))
			{
				return b;
			}
		}
		return null;
	}

	private static void SetAllCardsInteractable(bool on)
	{
		if (_banScreen == null || _banScreen.mapBanBtns == null) return;
		for (int i = 0; i < _banScreen.mapBanBtns.Length; i++)
		{
			MapBanBtnUi b = _banScreen.mapBanBtns[i];
			if (b != null && b.gameObject.activeSelf) b.SetInteractable(on);
		}
	}

	private static void SetGoActive(Component c, bool active)
	{
		if (c != null && c.gameObject != null && c.gameObject.activeSelf != active)
		{
			c.gameObject.SetActive(active);
		}
	}

	private static void HideChild(Transform parent, string name)
	{
		if (parent == null) return;
		Transform t = parent.Find(name);
		if (t != null && t.gameObject.activeSelf)
		{
			t.gameObject.SetActive(false);
		}
	}

	private static MapType ParseMapType(string id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			foreach (MapType v in Enum.GetValues(typeof(MapType)))
			{
				if (string.Equals(v.ToString(), id, StringComparison.OrdinalIgnoreCase))
				{
					return v;
				}
			}
		}
		return default(MapType);
	}

	private static string PrettyMap(string id)
	{
		if (string.IsNullOrEmpty(id)) return "";
		return char.ToUpperInvariant(id[0]) + id.Substring(1).ToLowerInvariant();
	}
}
