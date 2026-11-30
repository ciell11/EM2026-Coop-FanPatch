using System;
using System.Collections.Generic;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class FirewallPatches
{
	internal static int OwnClubOnly;

	private static readonly Stack<(string, string)?> LoanReturns = new Stack<(string, string)?>();

	private static bool SharedLogic => SharedLogicNow;

	internal static bool SharedLogicNow
	{
		get
		{
			if (!Lockstep.Simulating && !CommandBus.Applying)
			{
				return ActionCapture.InAction;
			}
			return true;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(AiMarketRules), "SilentAINegotiation")]
	private static bool BeforeSilentNegotiation(DataPlayer player, DataTeam buyingTeam, DataTeam sellingTeam, ref bool __result)
	{
		if (ManagerDeals.CompletingManagerDeal)
		{
			return true;
		}
		if (!Session.Active || (!Firewall.IsProtected(buyingTeam) && !Firewall.IsProtected(sellingTeam) && !AbsentClubs.AiMove(buyingTeam, sellingTeam)))
		{
			return true;
		}
		__result = false;
		MpLog.Event("blocked-ai-deal", $"{player?.Id} buyer={buyingTeam?.Id} seller={sellingTeam?.Id}");
		return false;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(TransferMarketMath), "AIDeductBudget")]
	private static bool BeforeAIDeductBudget(DataTeam buyingTeam, DataPlayer player)
	{
		if (!Session.Active || (!Firewall.IsProtected(buyingTeam) && !AbsentClubs.Holds(buyingTeam)))
		{
			return true;
		}
		MpLog.Event("blocked-ai-spend", player?.Id);
		return false;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(DataTeam), "EnsureMainSquadFilled")]
	private static bool BeforeEnsureMainSquadFilled(DataTeam __instance)
	{
		if (!Session.Active || (!Firewall.IsProtected(__instance) && !AbsentClubs.Holds(__instance)))
		{
			return true;
		}
		MpLog.Event("blocked-squad-edit", "EnsureMainSquadFilled " + __instance.Id);
		return false;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(DataTeam), "TrimMainSquadToFive")]
	private static bool BeforeTrimMainSquadToFive(DataTeam __instance)
	{
		if (!Session.Active || (!Firewall.IsProtected(__instance) && !AbsentClubs.Holds(__instance)))
		{
			return true;
		}
		MpLog.Event("blocked-squad-edit", "TrimMainSquadToFive " + __instance.Id);
		return false;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(AiEconomyPasses), "AIMonthlyBudgetReplenishment")]
	private static void BeforeBudgetReplenishment()
	{
		Firewall.SnapshotBudgets();
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(AiEconomyPasses), "AIMonthlyBudgetReplenishment")]
	private static void AfterBudgetReplenishment()
	{
		Firewall.RestoreBudgets("AIMonthlyBudgetReplenishment");
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(AiEconomyPasses), "AIMonthlyOrgSponsorIncomePass")]
	private static void BeforeSponsorIncome()
	{
		Firewall.SnapshotBudgets();
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(AiEconomyPasses), "AIMonthlyOrgSponsorIncomePass")]
	private static void AfterSponsorIncome()
	{
		Firewall.RestoreBudgets("AIMonthlyOrgSponsorIncomePass");
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(DataFinances), "LedgerOfUserSquad")]
	private static void AfterLedgerOfUserSquad(DataTeam squad, ref BudgetLedger __result)
	{
		if (!Session.Active || squad == null)
		{
			return;
		}
		Human human = Session.OwnerOfTeam(squad);
		if (human != null && human != Context.Current)
		{
			BudgetLedger budgetLedger = ((human.AcademyId != null && squad.Id == human.AcademyId) ? Context.Academy(human) : Context.Club(human));
			if (budgetLedger != null && (__result == null || !(__result.Pointer == budgetLedger.Pointer)))
			{
				__result = budgetLedger;
				MpLog.Event("routed-ledger", squad.Id + " -> " + human.TeamId);
			}
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(DataTeam), "IsOwnedByUser", new Type[] { typeof(DataTeam) })]
	private static void AfterIsOwnedByTeam(DataTeam team, ref bool __result)
	{
		if (!__result && Session.Active && team != null && SharedLogic && OwnClubOnly == 0 && Session.HumanOfMainTeam(team.Id) != null)
		{
			__result = true;
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(DataTeam), "IsOwnedByUser", new Type[] { typeof(string) })]
	private static void AfterIsOwnedById(string teamId, ref bool __result)
	{
		if (!__result && Session.Active && SharedLogic && OwnClubOnly == 0 && Session.HumanOfMainTeam(teamId) != null)
		{
			__result = true;
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(DataTeam), "IsUserAcademy")]
	private static void AfterIsUserAcademy(DataTeam team, ref bool __result)
	{
		if (__result || !Session.Active || team == null || !SharedLogic)
		{
			return;
		}
		foreach (Human human in Session.Humans)
		{
			if (human.AcademyId != null && team.Id == human.AcademyId)
			{
				__result = true;
				break;
			}
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(LoanEngine), "ProcessLoanReturn")]
	private static void BeforeLoanReturn(DataUser __0)
	{
		LoanReturns.Push(Firewall.LoanReturning);
		if (!Session.Active || __0 == null)
		{
			return;
		}
		try
		{
			MemberContract contract = __0.Contract;
			string text = contract?.LoanParentTeamId;
			if (string.IsNullOrEmpty(text))
			{
				text = contract?.CurrentOffer?.TeamOutput;
			}
			Firewall.LoanReturning = (text ?? "", __0.TeamId ?? "");
		}
		catch
		{
		}
	}

	[HarmonyFinalizer]
	[HarmonyPatch(typeof(LoanEngine), "ProcessLoanReturn")]
	private static Exception AfterLoanReturn(Exception __exception)
	{
		Firewall.LoanReturning = ((LoanReturns.Count > 0) ? LoanReturns.Pop() : (((string, string)?)null));
		return __exception;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(DataEmails), "Add")]
	private static bool BeforeEmailAdded(DataEmail email)
	{
		return !Firewall.RouteEmail(email);
	}
}
