using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class HumanRules
{
	private static bool LocalAction
	{
		get
		{
			if (Session.Active && Context.OnMainThread && !Lockstep.Simulating && !CommandBus.Applying)
			{
				return !ActionCapture.InAction;
			}
			return false;
		}
	}

	public static void Apply(Harmony harmony)
	{
		int count = 0;
		Patch(AccessTools.Method(typeof(ContractEngine), "FirePlayer"), "BeforeManageUser");
		Patch(AccessTools.Method(typeof(DataPlayer), "SetMainRole"), "BeforeManagePlayer");
		Patch(AccessTools.Method(typeof(DataPlayer), "SetSecondaryRole"), "BeforeManagePlayer");
		Patch(AccessTools.Method(typeof(DataTeam), "AddPlayerToMainSquad"), "BeforeManageTeam");
		Patch(AccessTools.Method(typeof(DataTeam), "RemovePlayerFromMainSquad"), "BeforeManageTeam");
		Patch(AccessTools.Method(typeof(DataTeam), "SetIGL"), "BeforeManageTeam");
		Patch(AccessTools.Method(typeof(DataTeam), "RemoveSponsor"), "BeforeManageTeam");
		Patch(AccessTools.Method(typeof(MarketBook), "List"), "BeforeListUser");
		Patch(AccessTools.Method(typeof(ContractEngine), "CreateTransferOffer"), "BeforeBidForStaff");
		Patch(AccessTools.Method(typeof(ContractEngine), "CreateContractOffer"), "BeforeBidForUser");
		Patch(AccessTools.Method(typeof(TournamentEngine), "TryRegisterPlayer"), "BeforeTryRegister");
		Patch(AccessTools.Method(typeof(TournamentEngine), "ConfirmRegistration"), "BeforeConfirmRegistration");
		string[] array = new string[2] { "CanRegisterMainTeam", "CanRegisterAcademyTeam" };
		foreach (string name in array)
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(TournamentRegistrationContent), name);
			if (methodInfo != null)
			{
				harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(HumanRules).GetMethod("AfterCanRegister", BindingFlags.Static | BindingFlags.NonPublic)));
			}
		}
		MethodInfo setSec = AccessTools.Method(typeof(DataPlayer), "SetSecondaryRole");
		if (setSec != null)
		{
			try
			{
				harmony.Patch(setSec, null, new HarmonyMethod(typeof(HumanRules).GetMethod("AfterSetSecondaryRole", BindingFlags.Static | BindingFlags.NonPublic)) { priority = 0 });
			}
			catch (Exception ex)
			{
				MpLog.Error("Human rule postfix on DataPlayer.SetSecondaryRole", ex);
			}
		}
		MpLog.Info($"Human rules on {count} actions.");
		void Patch(MethodBase m, string prefix)
		{
			if (m == null)
			{
				MpLog.Warn("Human rules: a method wasn't found.");
				return;
			}
			try
			{
				harmony.Patch(m, new HarmonyMethod(typeof(HumanRules).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic))
				{
					priority = 800
				});
				count++;
			}
			catch (Exception ex)
			{
				MpLog.Error("Human rule on " + m.DeclaringType?.Name + "." + m.Name, ex);
			}
		}
	}

	private static bool OwnedByAnotherHuman(string teamId)
	{
		if (string.IsNullOrEmpty(teamId))
		{
			return false;
		}
		Human human = Session.OwnerOfTeam(teamId);
		if (human != null)
		{
			return human != Context.Current;
		}
		return false;
	}

	private static bool Refuse(string what)
	{
		MpLog.Event("refused-rule", what);
		MpGame.Notice(what);
		return false;
	}

	private static bool BeforeManageUser(DataUser player)
	{
		if (LocalAction && OwnedByAnotherHuman(player?.TeamId))
		{
			return Refuse("Этот игрок принадлежит клубу другого менеджера.");
		}
		return true;
	}

	private static bool BeforeManagePlayer(DataPlayer __instance)
	{
		if (LocalAction && OwnedByAnotherHuman(__instance?.TeamId))
		{
			return Refuse("Этот игрок принадлежит клубу другого менеджера.");
		}
		return true;
	}

	// Fix pure Rifler (SecondaryRole = None / 0): guarantees _SecondaryRole_k__BackingField clears cleanly,
	// removes any stuck Entry flag in iamgri RolePrefs, and refreshes SquadTable immediately.
	private static void AfterSetSecondaryRole(DataPlayer __instance, PlayerSecondaryRole __0)
	{
		if (__instance == null)
		{
			return;
		}
		try
		{
			if (__0 == PlayerSecondaryRole.None)
			{
				if (__instance.SecondaryRole != PlayerSecondaryRole.None)
				{
					__instance._SecondaryRole_k__BackingField = PlayerSecondaryRole.None;
					try
					{
						__instance.OnSecondaryRoleChanged?.Invoke(PlayerSecondaryRole.None);
					}
					catch
					{
					}
				}
				Iamgri.ClearRoleEntry(__instance);
			}
			Iamgri.MarkSquadTableDirty();
		}
		catch
		{
		}
	}

	private static bool BeforeManageTeam(DataTeam __instance)
	{
		if (LocalAction && OwnedByAnotherHuman(__instance?.Id))
		{
			return Refuse("Это клуб другого менеджера.");
		}
		return true;
	}

	private static bool BeforeBidForUser(DataUser player)
	{
		if (LocalAction && OwnedByAnotherHuman(player?.TeamId))
		{
			return Refuse("Этот игрок принадлежит другому менеджеру: используйте кнопку «Купить».");
		}
		return true;
	}

	private static bool BeforeBidForStaff(DataUser player)
	{
		if (LocalAction && player?.TryCast<DataPlayer>() == null && OwnedByAnotherHuman(player?.TeamId))
		{
			return Refuse("Это сотрудник другого менеджера: выкуп персонала между игроками пока недоступен.");
		}
		return true;
	}

	private static bool BeforeListUser(DataUser man, ref bool __result)
	{
		if (!LocalAction || !OwnedByAnotherHuman(man?.TeamId))
		{
			return true;
		}
		__result = false;
		return Refuse("Этот игрок принадлежит клубу другого менеджера.");
	}

	internal static bool RegistrationClosed(DataTournament t)
	{
		if (t != null)
		{
			return t.State >= TournamentState.Qualification;
		}
		return false;
	}

	private static bool BeforeTryRegister(DataTournament tournament, ref TournamentRegistration __result)
	{
		if (!Session.Active || !RegistrationClosed(tournament))
		{
			return true;
		}
		__result = TournamentRegistration.Refused;
		return Refuse("Registration for " + tournament.Name + " has closed.");
	}

	private static bool BeforeConfirmRegistration(DataTournament tournament)
	{
		if (Session.Active && RegistrationClosed(tournament))
		{
			return Refuse("Registration for " + tournament.Name + " has closed.");
		}
		return true;
	}

	private static void AfterCanRegister(TournamentRegistrationContent __instance, ref bool __result)
	{
		if (!__result || !Session.Active)
		{
			return;
		}
		try
		{
			if (RegistrationClosed(__instance.TournamentData))
			{
				__result = false;
			}
		}
		catch
		{
		}
	}

	public static void SettleSponsors()
	{
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor || human.SponsorsSettled)
			{
				continue;
			}
			try
			{
				using (Lockstep.Simulation())
				{
					using (Context.Enter(human))
					{
						DataTeam team = human.Team;
						List<string> list = new List<string>();
						int num = 0;
						while (team.SponsorList != null && num < team.SponsorList.Count)
						{
							list.Add(team.SponsorList[num]);
							num++;
						}
						int num2 = 0;
						foreach (string item in list)
						{
							DataSponsor dataSponsor = DataBase<DataSponsors, DataSponsor>.Get(item);
							if (dataSponsor != null && dataSponsor.Status == SponsorStatus.ContractSigned)
							{
								num2++;
								continue;
							}
							dataSponsor?.RemoveTeamFromContract(team.Id);
							team.RemoveSponsor(item);
						}
						if (num2 == 0)
						{
							int num3 = 17;
							string id = team.Id;
							foreach (char c in id)
							{
								num3 = num3 * 31 + c;
							}
							MyRandom.SetSeed(num3, 21328);
							MainMenuInitializer.KeepOneStartingSponsor(team);
						}
						MpLog.Event("sponsors-settled", $"{human.TeamId}: removed {list.Count - num2} unsigned, kept {num2}, now {team.SponsorList?.Count}");
					}
				}
				human.SponsorsSettled = true;
			}
			catch (Exception ex)
			{
				MpLog.Error("Settling sponsors for " + human.TeamId, ex);
			}
		}
	}
}
