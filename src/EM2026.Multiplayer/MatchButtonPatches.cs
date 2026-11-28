using System;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class MatchButtonPatches
{
	[HarmonyPrefix]
	[HarmonyPatch(typeof(PopupStartDebugMatch), "FastResult")]
	private static bool BeforeFastResult(PopupStartDebugMatch __instance)
	{
		return !Handle(__instance, live: false);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(PopupStartDebugMatch), "StartSimulation")]
	private static bool BeforeStartSimulation(PopupStartDebugMatch __instance)
	{
		return !Handle(__instance, live: true);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(PopupStartDebugMatch), "ClickWin")]
	private static bool BeforeClickWin()
	{
		return !Session.Active;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(PopupStartDebugMatch), "ClickLose")]
	private static bool BeforeClickLose()
	{
		return !Session.Active;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(PopupStartDebugMatch), "ClickTechicalLose")]
	private static bool BeforeClickTechnicalLose()
	{
		return !Session.Active;
	}

	private static bool Handle(PopupStartDebugMatch popup, bool live)
	{
		if (!Session.Active)
		{
			return false;
		}
		DataMatch dataMatch = HumanMatches.TodayMatch(Context.Current) ?? GlobalValues.CurrentMatch;
		if (dataMatch != null && !dataMatch.IsMatchOver && HumanMatches.Involves(dataMatch, Context.Current))
		{
			MatchCommands.Play(dataMatch);
			if (live)
			{
				MpGame.Notice("3D-сцена выгружает карьеру в Unity и рвёт синхронизацию — матч проведён быстрой синхронной симуляцией.");
				MpLog.Message("[MP] 3D match scene unloads the career in Unity; played deterministically via quick result.");
			}
		}
		try
		{
			popup.Close();
		}
		catch (Exception ex)
		{
			MpLog.Error("Closing the match pop-up", ex);
		}
		return true;
	}
}
