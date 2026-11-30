using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EM2026.Multiplayer.Net;
using HarmonyLib;

namespace EM2026.Multiplayer;

[BepInPlugin("local.em2026.multiplayer", "EM2026 Multiplayer (Fan Patch RU)", "0.6.0")]
public class MpPlugin : BasePlugin
{
	public const string Id = "local.em2026.multiplayer";

	internal static string DuplicateWarning { get; private set; }

	private static void FindDuplicates()
	{
		try
		{
			string fullPath = Path.GetFullPath(typeof(MpPlugin).Assembly.Location);
			List<string> list = new List<string>();
			string[] files = Directory.GetFiles(Paths.PluginPath, "EM2026.Multiplayer*.dll", SearchOption.AllDirectories);
			foreach (string text in files)
			{
				if (!string.Equals(Path.GetFullPath(text), fullPath, StringComparison.OrdinalIgnoreCase))
				{
					list.Add(text);
				}
			}
			if (list.Count != 0)
			{
				string value = string.Join(", ", list.ConvertAll((string f) => f.Substring(Paths.PluginPath.Length).TrimStart('\\', '/')));
				DuplicateWarning = $"В папке BepInEx\\plugins найдено две копии мода: {Path.GetFileName(fullPath)} (активная) и {value}. " + "Закройте игру, удалите лишний файл (должен остаться только один EM2026.Multiplayer.dll из нового архива) и запустите игру заново.";
				MpLog.Message("[MP] " + DuplicateWarning);
			}
		}
		catch (Exception ex)
		{
			MpLog.Info("Duplicate check: " + ex.GetBaseException().Message);
		}
	}

	public override void Load()
	{
		MpLog.Source = base.Log;
		MpConfig.Bind(base.Config);
		FindDuplicates();
		Determinism.SeedLoads = MpConfig.ArgMode != null && MpConfig.ArgMode != "off";
		Determinism.FreezeClock = Determinism.SeedLoads;
		Harmony harmony = new Harmony("local.em2026.multiplayer");
		harmony.PatchAll(typeof(FirewallPatches));
		harmony.PatchAll(typeof(HumanMatchPatches));
		harmony.PatchAll(typeof(OwnerScopeSupportPatches));
		harmony.PatchAll(typeof(MpGamePatches));
		harmony.PatchAll(typeof(DeterminismPatches));
		harmony.PatchAll(typeof(MpSavePatches));
		harmony.PatchAll(typeof(HumanTournamentPatches));
		harmony.PatchAll(typeof(MatchButtonPatches));
		harmony.PatchAll(typeof(BudgetListenerPatches));
		harmony.PatchAll(typeof(HumanQuestPatches));
		harmony.PatchAll(typeof(PriceReadPatches));
		harmony.PatchAll(typeof(NewsForEveryone));
		harmony.PatchAll(typeof(HumanSponsorPatches));
		harmony.PatchAll(typeof(MaxFormPatches));
		harmony.PatchAll(typeof(HumanShopPatches));
		harmony.PatchAll(typeof(AcademyOwnerPatches));
		if (AiTrace.On)
		{
			harmony.PatchAll(typeof(AiTrace));
		}
		HumanQuests.Apply(harmony);
		AbsentClubPatches.Apply(harmony);
		StaffRefillGuard.Apply(harmony);
		DueMoves.Apply(harmony);
		BuyerPays.Apply(harmony);
		HumanTransferBudget.Apply(harmony);
		HumanManager.Apply(harmony);
		CoopPerfBoost.Apply(harmony);
		OwnerScope.Apply(harmony);
		HumanRules.Apply(harmony);
		ManagerDeals.Apply(harmony);
		EntryOrder.Apply(harmony);
		TournamentOrder.Apply(harmony);
		LoanTrace.Apply(harmony);
		BidTrace.Apply(harmony);
		FiveTrace.Apply(harmony);
		OfferOrder.Apply(harmony);
		BanLists.Apply(harmony);
		ClubSigningMail.Apply(harmony);
		CompetingOffers.Apply(harmony);
		ActionCapture.Apply(harmony);
		OfferSnapshot.Apply(harmony);
		HostEdits.Apply(harmony);
		ScreenGuard.Apply(harmony);
		SceneGuard.Apply(harmony);
		CoopScrim3D.Apply(harmony);
		SaveAndClose.Apply(harmony);
		WindowHost.Patch(harmony);
		Iamgri.Harmony = harmony;
		Iamgri.Watch();
		Iamgri.Hook();
		if (Determinism.SeedLoads)
		{
			MpLog.OpenSessionFile(Paths.BepInExRootPath);
		}
		SteamPresence.JoinRequested = MpGame.OnSteamJoin;
		AddComponent<MpGame>();
		ManualLogSource log = base.Log;
		bool isEnabled;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(28, 1, out isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Multiplayer layer loaded (");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted((MpConfig.ArgMode != null) ? ("test mode " + MpConfig.ArgMode) : "Multiplayer menu");
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(").");
		}
		log.LogInfo(bepInExInfoLogInterpolatedStringHandler);
	}
}
