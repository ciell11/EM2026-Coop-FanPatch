using System;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class BuyerPays
{
	private static readonly string[] Methods = new string[2]
	{
		"TryCancelUserIncomingTransferOnAcademyBudget",
		"TryCancelUserIncomingTransferOnFullSquad"
	};

	internal static void Apply(Harmony harmony)
	{
		int num = 0;
		string[] methods = Methods;
		foreach (string text in methods)
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(ContractEngine), text);
			if (methodInfo == null)
			{
				MpLog.Warn("Buyer pays: ContractEngine." + text + " not found; friends' signings may go unpaid.");
				continue;
			}
			try
			{
				harmony.Patch(
					methodInfo,
					prefix: new HarmonyMethod(typeof(BuyerPays), "Before") { priority = 0 },
					finalizer: new HarmonyMethod(typeof(BuyerPays), "After"));
				num++;
			}
			catch (Exception ex)
			{
				MpLog.Error("Buyer pays: " + text, ex);
			}
		}
		MpLog.Info($"Buyer pays on {num} of {Methods.Length} methods.");
	}

	private static void Before(MethodBase __originalMethod, ContractOffer __0, ref string __1, out Human __state)
	{
		__state = null;
		if (!Session.Active || __0 == null || !FirewallPatches.SharedLogicNow || !Context.OnMainThread || Context.Current == null)
		{
			return;
		}
		Human human;
		Human human2;
		try
		{
			human = Session.OwnerOfTeam(__0.TeamInput);
			human2 = Session.OwnerOfTeam(__0.TeamOutput);
		}
		catch
		{
			return;
		}
		if (human == null || human.TeamId == __1)
		{
			return;
		}
		if (human2 != null)
		{
			MpLog.Event("buyer-pays", $"{__originalMethod.Name}: {Who(__0)} {human2.TeamId}->{human.TeamId} is between managers; left as it was");
			return;
		}
		string text = __1;
		__1 = human.TeamId;
		if (human != Context.Current)
		{
			__state = Context.Current;
			Context.SwitchTo(human);
		}
		MpLog.Event("buyer-pays", $"{__originalMethod.Name}: {Who(__0)} {__0.TeamOutput}->{__0.TeamInput} price {__0.TransferPrice}, as {human.TeamId} (the tick's club {text})");
	}

	private static Exception After(Exception __exception, bool __result, Human __state)
	{
		if (__state != null)
		{
			if (__result)
			{
				MpLog.Event("buyer-pays", "cancelled by the game's check (budget or full squad), as for the host");
			}
			Context.SwitchTo(__state);
		}
		return __exception;
	}

	private static string Who(ContractOffer offer)
	{
		try
		{
			DataUser user = offer.User;
			return user?.TryCast<DataPlayer>()?.Nick ?? user?.Id ?? offer.UserId ?? "?";
		}
		catch
		{
			return offer.UserId ?? "?";
		}
	}
}
