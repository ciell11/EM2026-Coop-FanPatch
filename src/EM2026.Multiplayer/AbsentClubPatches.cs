using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class AbsentClubPatches
{
	private static readonly (Type Type, string Method)[] Passes = new(Type, string)[30]
	{
		(typeof(AiAcquisitionPasses), "AITransfers"),
		(typeof(AiAcquisitionPasses), "AIOptimisationPass"),
		(typeof(AiAcquisitionPasses), "AIElitePoachingPass"),
		(typeof(AiAcquisitionPasses), "AITopFreeAgentPickupPass"),
		(typeof(AiAcquisitionPasses), "AIYouthProspectPickupPass"),
		(typeof(AiListingPasses), "AIProactiveTransferListingPass"),
		(typeof(AiListingPasses), "AISquadOverflowListingPass"),
		(typeof(AiListingPasses), "AIProactiveLoanListingPass"),
		(typeof(AiListingPasses), "AIFireSalePass"),
		(typeof(AiListingPasses), "AIContractExpiryListingPass"),
		(typeof(AiListingPasses), "AIRebuildClearoutPass"),
		(typeof(AiListingPasses), "AISeasonEndClearoutSpikePass"),
		(typeof(AiListingPasses), "AIPricelistInterestPass"),
		(typeof(AiListingPasses), "AIStaffPricelistInterestPass"),
		(typeof(AiListingPasses), "AIListedPlayerInterestPass"),
		(typeof(AiRosterLifecyclePasses), "AIContractRenewalPass"),
		(typeof(AiRosterLifecyclePasses), "AIProactiveReleasesPass"),
		(typeof(AiRosterLifecyclePasses), "AIRetirementReplacementPass"),
		(typeof(AiRosterLifecyclePasses), "AITransferRequestPass"),
		(typeof(AiRosterLifecyclePasses), "AIBenchRotationPass"),
		(typeof(AiRosterLifecyclePasses), "AIBenchGameTimePass"),
		(typeof(AiRosterLifecyclePasses), "AISurplusAwperTrimPass"),
		(typeof(AiRosterLifecyclePasses), "AIAcademyMeritPromotionPass"),
		(typeof(AiRosterLifecyclePasses), "AIAcademyOveragePass"),
		(typeof(AiRosterLifecyclePasses), "AIAcademyCallUpPass"),
		(typeof(AiEventReactionPasses), "AIFormSurgePoachingPass"),
		(typeof(AiEventReactionPasses), "AIContractVulnerabilityPoachPass"),
		(typeof(AiEventReactionPasses), "AIYoungTalentScoutingPass"),
		(typeof(AiEventReactionPasses), "AIRivalRosterGapFillPass"),
		(typeof(AiEventReactionPasses), "AITournamentFailureReactionPass")
	};

	private static readonly (Type Type, string Method, string Handler)[] Gates = new(Type, string, string)[25]
	{
		(typeof(LoanEngine), "SilentAILoanNegotiation", "DealBool12"),
		(typeof(LoanEngine), "TryExecuteAILoan", "DealBool12"),
		(typeof(LoanEngine), "TryAILoanFallback", "BuyerPlayerBool01"),
		(typeof(AiDealSettlement), "ApplyAIDeal", "DealVoid01"),
		(typeof(AiDealSettlement), "SettleAiSigning", "DealVoid01"),
		(typeof(AiEventReactionPasses), "SettleFreeAgentYoungTalentSigning", "BuyerVoid0"),
		(typeof(AiEventReactionPasses), "TryClaimYoungTalentTarget", "BuyerPlayerBool01"),
		(typeof(AiMarketRules), "MayAiSignFreeAgent", "PlayerBuyerBool01"),
		(typeof(AiMarketRules), "CanEverSign", "PlayerBuyerBool01"),
		(typeof(ContractEngine), "EndContract", "NoRelease"),
		(typeof(MarketBook), "List", "NoListing"),
		(typeof(AiListingPasses), "TryListSquadOverflow", "TeamBool0"),
		(typeof(AiRosterLifecyclePasses), "TryLastChanceRenewal", "TeamBool0"),
		(typeof(AiRosterLifecyclePasses), "TryPromoteStrongestBenchMan", "TeamBool0"),
		(typeof(AiRosterLifecyclePasses), "TryStartGameTimeRun", "TeamBool0"),
		(typeof(AiRosterLifecyclePasses), "TryEndGameTimeRun", "TeamBool0"),
		(typeof(AiRosterLifecyclePasses), "SwapKeepingBenchClocks", "TeamVoid0"),
		(typeof(AiRosterLifecyclePasses), "TryTrimSurplusAwper", "TeamVoid0"),
		(typeof(AiRosterLifecyclePasses), "CallUpFromAcademy", "TeamVoid0"),
		(typeof(AiRosterLifecyclePasses), "PickAcademyCallUp", "NoCallUp"),
		(typeof(AiRosterLifecyclePasses), "TryPromoteAcademyPlayer", "NoPromotion"),
		(typeof(AiAcquisitionPasses), "BenchWeakestSameRoleAndList", "TeamVoid0"),
		(typeof(AiAcquisitionPasses), "KeepOneAwperInTheFive", "TeamVoid0"),
		(typeof(TransferTriggerEngine), "CheckFireSale", "TeamVoid1"),
		(typeof(TransferTriggerEngine), "CheckFormSurgePoaching", "TeamVoid1")
	};

	private static readonly (Type Type, string Method)[] Tripwires = new(Type, string)[4]
	{
		(typeof(DataTeam), "AddUser"),
		(typeof(DataTeam), "RemoveUser"),
		(typeof(DataTeam), "AddPlayerToMainSquad"),
		(typeof(DataTeam), "RemovePlayerFromMainSquad")
	};

	private static readonly HashSet<string> _noted = new HashSet<string>(StringComparer.Ordinal);

	private static bool SharedAi
	{
		get
		{
			if (Session.Active && AbsentClubs.Any)
			{
				return FirewallPatches.SharedLogicNow;
			}
			return false;
		}
	}

	private static bool OnlineAiSim => Session.Active && Lockstep.Simulating && !CommandBus.Applying && !ManagerDeals.CompletingManagerDeal;

	private static bool ProtectedOnline(DataTeam team)
	{
		return OnlineAiSim && team != null && Firewall.IsProtected(team);
	}

	private static bool ProtectedOnlineUser(DataUser person)
	{
		return OnlineAiSim && person != null && !string.IsNullOrEmpty(person.TeamId) && Firewall.IsProtected(person.TeamId);
	}

	public static void Apply(Harmony harmony)
	{
		List<string> list = new List<string>();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		HarmonyMethod prefix = new HarmonyMethod(typeof(AbsentClubPatches), "AsideIn");
		HarmonyMethod finalizer = new HarmonyMethod(typeof(AbsentClubPatches), "AsideOut");
		(Type, string)[] passes = Passes;
		for (int i = 0; i < passes.Length; i++)
		{
			(Type, string) tuple = passes[i];
			Type item = tuple.Item1;
			string item2 = tuple.Item2;
			MethodInfo methodInfo = Find(item, item2);
			if (methodInfo == null)
			{
				list.Add(item.Name + "." + item2);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo, prefix, null, null, finalizer, null);
				num++;
			}
			catch (Exception ex)
			{
				MpLog.Error("Offline clubs: pass " + item.Name + "." + item2, ex);
			}
		}
		(Type, string, string)[] gates = Gates;
		for (int j = 0; j < gates.Length; j++)
		{
			(Type, string, string) tuple2 = gates[j];
			Type item3 = tuple2.Item1;
			string item4 = tuple2.Item2;
			string item5 = tuple2.Item3;
			MethodInfo methodInfo2 = Find(item3, item4);
			if (methodInfo2 == null)
			{
				list.Add(item3.Name + "." + item4);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo2, new HarmonyMethod(typeof(AbsentClubPatches), item5)
				{
					priority = 800
				});
				num2++;
			}
			catch (Exception ex2)
			{
				MpLog.Error("Offline clubs: gate " + item3.Name + "." + item4, ex2);
			}
		}
		HarmonyMethod postfix = new HarmonyMethod(typeof(AbsentClubPatches), "Tripwire");
		(Type, string)[] tripwires = Tripwires;
		for (int k = 0; k < tripwires.Length; k++)
		{
			(Type, string) tuple3 = tripwires[k];
			Type item6 = tuple3.Item1;
			string item7 = tuple3.Item2;
			MethodInfo methodInfo3 = Find(item6, item7);
			if (methodInfo3 == null)
			{
				list.Add(item6.Name + "." + item7);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo3, null, postfix);
				num3++;
			}
			catch (Exception ex3)
			{
				MpLog.Error("Offline clubs: tripwire " + item6.Name + "." + item7, ex3);
			}
		}
		MpLog.Info($"Offline friends' clubs: {num} AI passes keep them aside, {num2} AI steps refuse them, {num3} roster changes watched." + ((list.Count > 0) ? (" Not found: " + string.Join(", ", list) + ".") : ""));
	}

	private static MethodInfo Find(Type type, string name)
	{
		return (from m in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public)
			where m.Name == name
			orderby m.GetParameters().Length descending
			select m).FirstOrDefault();
	}

	private static void AsideIn()
	{
		AbsentClubsAside.Enter();
	}

	private static Exception AsideOut(Exception __exception)
	{
		AbsentClubsAside.Exit();
		return __exception;
	}

	private static DataTeam TeamAt(object[] args, int i)
	{
		if (args == null || i >= args.Length)
		{
			return null;
		}
		return args[i] as DataTeam;
	}

	private static DataUser UserAt(object[] args, int i)
	{
		if (args == null || i >= args.Length)
		{
			return null;
		}
		return args[i] as DataUser;
	}

	private static bool Offline(DataTeam team)
	{
		return AbsentClubs.Holds(team);
	}

	private static bool TakesOfflinePlayer(DataUser person, DataTeam otherSide)
	{
		if (AbsentClubs.HoldsUser(person))
		{
			return Session.OwnerOfTeam(otherSide) == null;
		}
		return false;
	}

	private static void Note(MethodBase method, string detail)
	{
		string text = method?.DeclaringType?.Name + "." + method?.Name;
		if (_noted.Count < 2000 && _noted.Add(MpLog.Day + "|" + text + "|" + detail))
		{
			MpLog.Event("absent-refused", text + " " + detail);
		}
	}

	private static bool DealBool12(MethodBase __originalMethod, object[] __args, ref bool __result)
	{
		DataTeam buyer = TeamAt(__args, 1);
		DataTeam seller = TeamAt(__args, 2);
		bool offlineHit = SharedAi && AbsentClubs.AiMove(buyer, seller);
		bool onlineHit = ProtectedOnline(buyer) || ProtectedOnline(seller);
		if (!offlineHit && !onlineHit)
		{
			return true;
		}
		Note(__originalMethod, buyer?.Id + " <- " + seller?.Id + (onlineHit ? " (online-human)" : ""));
		__result = false;
		return false;
	}

	private static bool DealVoid01(MethodBase __originalMethod, object[] __args)
	{
		DataTeam buyer = TeamAt(__args, 0);
		DataTeam seller = TeamAt(__args, 1);
		bool offlineHit = SharedAi && AbsentClubs.AiMove(buyer, seller);
		// Block AI from ever buying/settling an AI signing FOR an online friend's club!
		bool onlineHit = ProtectedOnline(buyer);
		if (!offlineHit && !onlineHit)
		{
			return true;
		}
		Note(__originalMethod, buyer?.Id + " <- " + seller?.Id + (onlineHit ? " (online-human buyer)" : " (at settlement)"));
		return false;
	}

	private static bool BuyerVoid0(MethodBase __originalMethod, object[] __args)
	{
		DataTeam buyer = TeamAt(__args, 0);
		if ((!SharedAi || !Offline(buyer)) && !ProtectedOnline(buyer))
		{
			return true;
		}
		Note(__originalMethod, buyer?.Id);
		return false;
	}

	private static bool BuyerPlayerBool01(MethodBase __originalMethod, object[] __args, ref bool __result)
	{
		DataTeam dataTeam = TeamAt(__args, 0);
		DataUser u = UserAt(__args, 1);
		bool offlineHit = SharedAi && (Offline(dataTeam) || TakesOfflinePlayer(u, dataTeam));
		bool onlineHit = ProtectedOnline(dataTeam) || (ProtectedOnlineUser(u) && Session.OwnerOfTeam(dataTeam) == null);
		if (!offlineHit && !onlineHit)
		{
			return true;
		}
		Note(__originalMethod, dataTeam?.Id + " " + u?.Id);
		__result = false;
		return false;
	}

	private static bool PlayerBuyerBool01(MethodBase __originalMethod, object[] __args, ref bool __result)
	{
		DataTeam dataTeam = TeamAt(__args, 1);
		DataUser u = UserAt(__args, 0);
		bool offlineHit = SharedAi && (Offline(dataTeam) || TakesOfflinePlayer(u, dataTeam));
		bool onlineHit = ProtectedOnline(dataTeam);
		if (!offlineHit && !onlineHit)
		{
			return true;
		}
		Note(__originalMethod, dataTeam?.Id + " " + u?.Id);
		__result = false;
		return false;
	}

	private static bool NoRelease(MethodBase __originalMethod, object[] __args)
	{
		if (__args == null || __args.Length < 3)
		{
			return true;
		}
		DataUser dataUser = UserAt(__args, 0);
		bool offlineHit = SharedAi && AbsentClubs.HoldsUser(dataUser);
		bool onlineHit = ProtectedOnlineUser(dataUser);
		if (!offlineHit && !onlineHit)
		{
			return true;
		}
		int num;
		try
		{
			num = Convert.ToInt32(__args[2]);
		}
		catch
		{
			return true;
		}
		if (num != 2)
		{
			return true;
		}
		Note(__originalMethod, dataUser.TeamId + " " + dataUser.Id + (onlineHit ? " (online-human release)" : ""));
		return false;
	}

	private static bool NoListing(MethodBase __originalMethod, object[] __args, ref bool __result)
	{
		DataUser dataUser = UserAt(__args, 0);
		if ((!SharedAi || !AbsentClubs.HoldsUser(dataUser)) && !ProtectedOnlineUser(dataUser))
		{
			return true;
		}
		Note(__originalMethod, dataUser.TeamId + " " + dataUser.Id);
		__result = false;
		return false;
	}

	private static bool TeamBool0(MethodBase __originalMethod, object[] __args, ref bool __result)
	{
		DataTeam t = TeamAt(__args, 0);
		if ((!SharedAi || !Offline(t)) && !ProtectedOnline(t))
		{
			return true;
		}
		Note(__originalMethod, t?.Id);
		__result = false;
		return false;
	}

	private static bool TeamVoid0(MethodBase __originalMethod, object[] __args)
	{
		DataTeam t = TeamAt(__args, 0);
		if ((!SharedAi || !Offline(t)) && !ProtectedOnline(t))
		{
			return true;
		}
		Note(__originalMethod, t?.Id);
		return false;
	}

	private static bool TeamVoid1(MethodBase __originalMethod, object[] __args)
	{
		DataTeam t = TeamAt(__args, 1);
		if ((!SharedAi || !Offline(t)) && !ProtectedOnline(t))
		{
			return true;
		}
		Note(__originalMethod, t?.Id);
		return false;
	}

	private static bool NoCallUp(MethodBase __originalMethod, object[] __args, ref DataPlayer __result)
	{
		DataTeam t0 = TeamAt(__args, 0);
		DataTeam t1 = TeamAt(__args, 1);
		if ((!SharedAi || (!Offline(t0) && !Offline(t1))) && !ProtectedOnline(t0) && !ProtectedOnline(t1))
		{
			return true;
		}
		Note(__originalMethod, t0?.Id);
		__result = null;
		return false;
	}

	private static bool NoPromotion(MethodBase __originalMethod, object[] __args, ref AiRosterLifecyclePasses.AcademyPromotionResult __result)
	{
		DataTeam t0 = TeamAt(__args, 0);
		DataTeam t1 = TeamAt(__args, 1);
		if ((!SharedAi || (!Offline(t0) && !Offline(t1))) && !ProtectedOnline(t0) && !ProtectedOnline(t1))
		{
			return true;
		}
		Note(__originalMethod, t0?.Id);
		__result = AiRosterLifecyclePasses.AcademyPromotionResult.Postponed;
		return false;
	}

	private static void Tripwire(MethodBase __originalMethod, DataTeam __instance, object[] __args)
	{
		try
		{
			if (Session.Active && AbsentClubs.Holds(__instance) && FirewallPatches.SharedLogicNow)
			{
				object obj = ((__args != null && __args.Length != 0) ? __args[0] : null);
				string value = (obj as DataUser)?.Id ?? (obj as string) ?? "?";
				MpLog.Event("absent-roster", $"{__originalMethod?.Name} {__instance.Id} {value}" + (CommandBus.Applying ? (" (a connected player's action: " + CommandBus.ApplyingMethod + ")") : ""));
			}
		}
		catch
		{
		}
	}
}
