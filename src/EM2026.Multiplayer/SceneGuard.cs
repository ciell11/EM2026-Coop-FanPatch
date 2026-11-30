using System;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class SceneGuard
{
	private const string Why = "That isn't available in a shared career: it leaves the career and reloads it on this PC only. To stop playing, close the game.";

	public static void Apply(Harmony harmony)
	{
		HarmonyMethod prefix = new HarmonyMethod(typeof(SceneGuard).GetMethod("Block", BindingFlags.Static | BindingFlags.NonPublic));
		HarmonyMethod prefix2 = new HarmonyMethod(typeof(SceneGuard).GetMethod("BlockReturningFalse", BindingFlags.Static | BindingFlags.NonPublic));
		int count = 0;
		Patch(AccessTools.Method(typeof(HomeSkrimInvite), "ClickPlay"), prefix);
		Patch(AccessTools.Method(typeof(HomeSkrimInvite), "StartMatch"), prefix);
		Patch(AccessTools.Method(typeof(MatchWatch), "Start"), prefix);
		Patch(AccessTools.Method(typeof(StarRandomMatch), "StartRandomMatch"), prefix);
		Patch(AccessTools.Method(typeof(TacticsCreatorUi), "OnPlaytest"), prefix);
		Patch(AccessTools.Method(typeof(GoToMainMenuBehavior), "Execute"), prefix);
		Patch(AccessTools.Method(typeof(BackToMainMenuBtn), "OnClick"), prefix);
		Patch(AccessTools.Method(typeof(SimulationMod), "OpenReplay"), prefix2);
		Patch(AccessTools.Method(typeof(SceneController), "LoadScene"), new HarmonyMethod(typeof(SceneGuard).GetMethod("BeforeSceneChange", BindingFlags.Static | BindingFlags.NonPublic)));
		MpLog.Info($"Scene guard on {count} ways out of the career.");
		void Patch(MethodBase m, HarmonyMethod prefix3)
		{
			if (m == null)
			{
				return;
			}
			try
			{
				harmony.Patch(m, prefix3);
				count++;
			}
			catch (Exception ex)
			{
				MpLog.Error("Scene guard on " + m.DeclaringType?.Name + "." + m.Name, ex);
			}
		}
	}

	private static bool Block(MethodBase __originalMethod)
	{
		if (!Session.Active)
		{
			return true;
		}
		MpLog.Event("scene-blocked", __originalMethod.DeclaringType?.Name + "." + __originalMethod.Name);
		if (__originalMethod.DeclaringType == typeof(BackToMainMenuBtn))
		{
			SaveAndClose.Ask();
			return false;
		}
		MpGame.Notice("That isn't available in a shared career: it leaves the career and reloads it on this PC only. To stop playing, close the game.");
		return false;
	}

	private static bool BlockReturningFalse(MethodBase __originalMethod, ref bool __result)
	{
		if (!Session.Active)
		{
			return true;
		}
		__result = false;
		MpLog.Event("scene-blocked", __originalMethod.DeclaringType?.Name + "." + __originalMethod.Name);
		MpGame.Notice("That isn't available in a shared career: it leaves the career and reloads it on this PC only. To stop playing, close the game.");
		return false;
	}

	private static void BeforeSceneChange(GameState __0)
	{
		if (Session.Active)
		{
			if (CoopScrim3D.Active && (__0 == GameState.Simulating || __0 == GameState.Managing))
			{
				MpLog.Event("scene-scrim3d", $"allowed scene transition -> {__0}");
				return;
			}
			MpLog.Event("scene-change", "the career is being left");
			MpGame.EndSession("You left the shared career on this PC, so the session ended here. Close the game, start it again and load the shared career to rejoin.");
		}
	}
}
