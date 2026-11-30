using System;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class BetterCoopGuard
{
	private static Assembly _guardedAsm;

	private static bool InCoop => Session.Active || MpGame.ActiveMode != "off";

	public static void Attach(Harmony harmony, Assembly betterAsm)
	{
		if (harmony == null || betterAsm == null || _guardedAsm == betterAsm)
		{
			return;
		}
		_guardedAsm = betterAsm;
		int count = 0;
		HarmonyMethod skipAlways = new HarmonyMethod(typeof(BetterCoopGuard), "SkipAlways") { priority = 950 };
		HarmonyMethod skip = new HarmonyMethod(typeof(BetterCoopGuard), "SkipInCoop") { priority = 900 };
		HarmonyMethod skipNullMatch = new HarmonyMethod(typeof(BetterCoopGuard), "SkipInCoopNullMatch") { priority = 900 };
		HarmonyMethod skipTrue = new HarmonyMethod(typeof(BetterCoopGuard), "SkipInCoopTrue") { priority = 900 };
		HarmonyMethod allowManagerDeal = new HarmonyMethod(typeof(BetterCoopGuard), "AllowManagerDealCandidate") { priority = 900 };

		// 0. IamgriBetter 2.0.0 bundled multiplayer engine: quietly disable so our standalone Fan Patch runs cleanly without red error spam.
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.MultiplayerIntegration", "StartEngine", skipAlways, ref count);

		// 1. IamgriThirdPlace: hashes Slot|GlobalValues.TeamId, loads local thirdplace-<hash>.txt,
		// mutates PrizeFundList (+$10k/-$10k) and simulates deciders outside lockstep -> causes Day 1 desync.
		PatchMethods(harmony, betterAsm, "IamgriThirdPlace.EnginePatch", new[]
		{
			"DrainCompleted",
			"BeforeNextDay_Prefix",
			"CheckForEvents_Prefix",
			"UpdateBtnText_Prefix",
			"TryGetTodayMatch_Postfix",
			"EndMatch_Postfix",
			"EndMatchSeries_Postfix",
			"TournamentFinish_Prefix",
			"TournamentFinish_Postfix"
		}, skip, ref count);

		PatchMethod(harmony, betterAsm, "IamgriThirdPlace.ThirdPlaceManager", "EnsureDeciderMatch", skipNullMatch, ref count);
		PatchMethods(harmony, betterAsm, "IamgriThirdPlace.ThirdPlaceManager", new[]
		{
			"SyncTodayMatches",
			"CheckAndUpdateFinalList",
			"LoadDeciderMatches",
			"SaveDeciderMatches"
		}, skip, ref count);

		// 2. IamgriGrandSlam.AwardPipeline: calls SlotController.AutoSave() out of lockstep,
		// uses RandomNumberGenerator.GetInt32(10), and writes GlobalValues.TeamId-specific mail/earnings.
		PatchMethods(harmony, betterAsm, "IamgriGrandSlam.AwardPipeline", new[]
		{
			"SaveIfReady",
			"Flush"
		}, skip, ref count);

		// 3. Asymmetric GlobalValues.TeamId gameplay hooks in IamgriBetter 1.3.0 & 2.0.0:
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.ProfileEnhancements", "TransferPolicy", skip, ref count);
		// CRITICAL: MatchCheckpoint is a bool-returning prefix on EMSkinCore.Autosave.SavePre (which is a prefix on SlotController.AutoSave).
		// Must use skipTrue so SavePre runs and returns true when MpSave.SaveNow() calls SlotController.AutoSave()!
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.ProfileEnhancements", "MatchCheckpoint", skipTrue, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.SingaporeInvites", new[] { "Processed", "Filled" }, skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.TalentReports", "Tick", skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.AcademyStaff", "TrainingDay", skip, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.StartupRatings", new[] { "Tick", "BeforeTick", "AfterTick", "AfterInvites" }, skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.StartupRatings", "BeforeInvites", skipTrue, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.CareerOptions", "Tick", skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.CareerOptions", "Candidate", allowManagerDeal, ref count);

		// 4. IamgriBetter 2.0.0-Beta new gameplay hooks that read GlobalValues.TeamId / mutate emails, talks, rosters, transfers or saves outside lockstep:
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.TournamentBulletins", new[] { "Invitations", "FinalEmail" }, skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.SaveCheckpoint", "RunOnMainThread", skipTrue, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.TournamentLocks", new[] { "Negotiate", "Settle", "DeferDueTransfer", "EditSquad", "EditCard" }, skipTrue, ref count);
		// CRITICAL: TournamentRoster snapshots MainSquad at invite time and overwrites _MainSquad_k__BackingField before every match,
		// causing 4-player technical forfeits (1:0, 0 maps) whenever a player is sold/replaced after accepting a tournament invite!
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.TournamentRoster", new[] { "MailAdded", "Preparing", "PreparingCurrent", "Prepared", "PreferStandIn" }, skip, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.TournamentRoster", "AllowAutoFill", skipTrue, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.QualifierResults", "Qualified", skipTrue, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.SquadTalk", new[] { "Mail", "Dialog", "Subject", "Delta" }, skipTrue, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.AcademyHiring", new[] { "AddToDestination", "CheckOffer", "CheckArrival" }, skipTrue, ref count);
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.AcademyHiring", "Begin", skip, ref count);
		// Prevent local GlobalValues.DataTeam mutations in PlayerStatsDatabase and academy emails:
		PatchMethod(harmony, betterAsm, "IamgriBetter.History.AcademyRoles", "After", skip, ref count);
		PatchMethods(harmony, betterAsm, "IamgriBetter.History.AcademyMail", new[] { "TrainingAuthor", "RecoveryAuthor" }, skip, ref count);

		MpLog.Info($"[BetterCoopGuard] Attached {count} co-op desync guards to IamgriBetter {betterAsm.GetName().Version} (single-player unaffected).");
	}

	internal static void ClearBetterCaches()
	{
		if (_guardedAsm == null)
		{
			return;
		}
		try
		{
			Type tcc = _guardedAsm.GetType("IamgriBetter.History.TransferCalculationCache", throwOnError: false);
			tcc?.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
		}
		catch
		{
		}
		try
		{
			Type mp = _guardedAsm.GetType("IamgriBetter.History.MarketPerformance", throwOnError: false);
			if (mp != null)
			{
				(mp.GetField("scanStars", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as System.Collections.IDictionary)?.Clear();
				(mp.GetField("scanTournaments", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as System.Collections.IDictionary)?.Clear();
			}
		}
		catch
		{
		}
	}

	private static void PatchMethods(Harmony harmony, Assembly asm, string typeName, string[] methods, HarmonyMethod prefix, ref int count)
	{
		foreach (string m in methods)
		{
			PatchMethod(harmony, asm, typeName, m, prefix, ref count);
		}
	}

	private static void PatchMethod(Harmony harmony, Assembly asm, string typeName, string methodName, HarmonyMethod prefix, ref int count)
	{
		try
		{
			Type type = asm.GetType(typeName, throwOnError: false);
			if (type == null)
			{
				return;
			}
			MethodInfo method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				return;
			}
			harmony.Patch(method, prefix);
			count++;
		}
		catch (Exception ex)
		{
			MpLog.Warn($"[BetterCoopGuard] Could not guard {typeName}.{methodName}: {ex.Message}");
		}
	}

	private static bool SkipAlways()
	{
		return false;
	}

	private static bool SkipInCoop()
	{
		return !InCoop;
	}

	private static bool SkipInCoopNullMatch(ref DataMatch __result)
	{
		if (!InCoop)
		{
			return true;
		}
		__result = null;
		return false;
	}

	private static bool SkipInCoopTrue(ref bool __result)
	{
		if (!InCoop)
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static bool AllowManagerDealCandidate(ref bool __result)
	{
		if (Session.Active && ManagerDeals.CompletingManagerDeal)
		{
			__result = true;
			return false;
		}
		return true;
	}
}
