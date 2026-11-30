using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace EM2026.Multiplayer;

internal static class OwnerScope
{
	private static readonly (Type Type, string Method, int[] Args)[] Targets = new(Type, string, int[])[39]
	{
		(typeof(AttributeEngine), "ApplyDailyDecay", new int[1]),
		(typeof(AiMarketRules), "IsEarlyGameUserPlayer", new int[1]),
		(typeof(AiMarketRules), "IsPlayerOnMonthlyOfferCooldown", new int[1]),
		(typeof(AiMarketRules), "MarkPlayerMonthlyOffer", new int[1]),
		(typeof(AiMarketRules), "IsRecentSellerBuyback", new int[1] { 1 }),
		(typeof(AiMarketRules), "MajorSquadFreezeBlocksDeparture", new int[1]),
		(typeof(AiMarketRules), "PostSuccessBlocksArrival", new int[1]),
		(typeof(AiMarketRules), "PostSuccessRosterFrozen", new int[1]),
		(typeof(AiMarketRules), "SaleWouldLeaveSellerBelowFloor", new int[1]),
		(typeof(AiMarketRules), "StampPostSuccessFreezeOnExit", new int[1] { 1 }),
		(typeof(ContractEngine), "TryRouteAIBidToUserAsNegotiable", new int[1] { 1 }),
		(typeof(ContractEngine), "RaisePlayerTransferDemand", new int[2] { 1, 2 }),
		(typeof(ContractEngine), "CollapseSellerSideTransfer", new int[2] { 1, 2 }),
		(typeof(ContractEngine), "AddToTransfer", new int[1]),
		(typeof(ContractEngine), "EndContract", new int[1]),
		(typeof(ContractEngine), "SendPlayerTransferConfirmationEmail", new int[1]),
		(typeof(ContractEngine), "SendStaffHireConfirmationEmail", new int[2] { 0, 1 }),
		(typeof(ContractEngine), "SendStaffReplacedEmail", new int[2] { 0, 1 }),
		(typeof(DataTeam), "AddUser", new int[1] { -1 }),
		(typeof(DataTeam), "RemoveUser", new int[1] { -1 }),
		(typeof(DataTeam), "WouldEnterMainSquad", new int[1] { -1 }),
		(typeof(DataTournament), "OnTeamAdvancedHandler", new int[1]),
		(typeof(DataTournament), "OnTeamEliminatedHandler", new int[1]),
		(typeof(DataTournament), "RecordResults", new int[1]),
		(typeof(LoanEngine), "SendSquadFullReturnLetter", new int[1]),
		(typeof(MapTrainingEngine), "GetEffectiveMapStrength", new int[1]),
		(typeof(MapTrainingEngine), "TryGetFlatMapStrength", new int[1]),
		(typeof(MatchesEngine), "ApplyMapTrainingProgress", new int[1]),
		(typeof(MatchesEngine), "GenerateSeriesMaps", new int[1]),
		(typeof(MatchesEngine), "EndMatch", new int[1]),
		(typeof(OfferResponseEngine), "CreateSigningTransferEmail", new int[1] { 1 }),
		(typeof(OfferResponseEngine), "CreateSigningContractEmail", new int[1] { 1 }),
		(typeof(FinancesEventEngine), "BuyTickets", new int[1] { 1 }),
		(typeof(FinancesEventEngine), "FiveStarHotel", new int[1] { 1 }),
		(typeof(FinancesEventEngine), "SendTravelLetter", new int[1] { 2 }),
		(typeof(TournamentEngine), "TravelDialogValue", new int[1]),
		(typeof(TournamentEngine), "IsTeamInviteEligible", new int[1] { 1 }),
		(typeof(TransferTriggerEngine), "CheckFireSale", new int[1] { 1 }),
		(typeof(TransferTriggerEngine), "CheckFormSurgePoaching", new int[1] { 1 })
	};

	private static readonly Dictionary<MethodBase, int[]> ArgsOf = new Dictionary<MethodBase, int[]>();

	internal const string IamgriHarmonyId = "com.gri.emskin.core";

	private static readonly HashSet<string> BeforeIamgri = new HashSet<string> { "OfferResponseEngine.CreateSigningContractEmail" };

	public static void Apply(Harmony harmony)
	{
		MethodInfo? method = typeof(OwnerScope).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
		HarmonyMethod harmonyMethod = new HarmonyMethod(method);
		HarmonyMethod harmonyMethod2 = new HarmonyMethod(method);
		harmonyMethod2.before = new string[1] { "com.gri.emskin.core" };
		HarmonyMethod harmonyMethod3 = harmonyMethod2;
		HarmonyMethod finalizer = new HarmonyMethod(typeof(OwnerScope).GetMethod("Finalizer", BindingFlags.Static | BindingFlags.NonPublic));
		int num = 0;
		int num2 = 0;
		(Type, string, int[])[] targets = Targets;
		for (int i = 0; i < targets.Length; i++)
		{
			(Type, string, int[]) tuple = targets[i];
			Type item = tuple.Item1;
			string name = tuple.Item2;
			int[] item2 = tuple.Item3;
			List<MethodInfo> list = (from m in item.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public)
				where m.Name == name
				select m).ToList();
			if (list.Count > 1)
			{
				list = new List<MethodInfo> { list.OrderByDescending((MethodInfo m) => m.GetParameters().Length).First() };
			}
			if (list.Count == 0)
			{
				MpLog.Warn($"Owner scope: {item.Name}.{name} not found.");
				continue;
			}
			foreach (MethodInfo item3 in list)
			{
				try
				{
					ArgsOf[item3] = item2;
					bool flag = BeforeIamgri.Contains(item.Name + "." + name);
					harmony.Patch(item3, flag ? harmonyMethod3 : harmonyMethod, null, null, finalizer, null);
					num++;
					if (flag)
					{
						num2++;
					}
				}
				catch (Exception ex)
				{
					MpLog.Error("Owner scope patch " + item.Name + "." + name, ex);
				}
			}
		}
		MpLog.Info($"Owner scope on {num} methods ({num2} switched before iamgri's own prefixes).");
	}

	private static void Prefix(MethodBase __originalMethod, object __instance, object[] __args, out Human __state)
	{
		__state = null;
		if (!Session.Active || Context.Current == null || !Context.OnMainThread || !ArgsOf.TryGetValue(__originalMethod, out var value))
		{
			return;
		}
		Human human = null;
		int[] array = value;
		foreach (int num in array)
		{
			object value2 = ((num >= 0) ? ((num < __args.Length) ? __args[num] : null) : __instance);
			Human human2 = OwnerOf(value2);
			if (human2 != null)
			{
				if (human2 == Context.Current)
				{
					return;
				}
				if (human == null)
				{
					human = human2;
				}
			}
		}
		if (human != null)
		{
			__state = Context.Current;
			Context.SwitchTo(human);
			MpLog.Event("owner-scope", $"{__originalMethod.DeclaringType?.Name}.{__originalMethod.Name} as {human.TeamId}");
		}
	}

	private static Exception Finalizer(Exception __exception, Human __state)
	{
		if (__state != null)
		{
			Context.SwitchTo(__state);
		}
		return __exception;
	}

	internal static Human OwnerOf(object value)
	{
		if (value != null)
		{
			if (!(value is DataTeam team))
			{
				if (!(value is DataUser dataUser))
				{
					if (!(value is ContractOffer contractOffer))
					{
						if (!(value is DataMatch dataMatch))
						{
							if (!(value is TeamTournamentRecord teamTournamentRecord))
							{
								if (value is string teamId)
								{
									return Session.OwnerOfTeam(teamId);
								}
								return null;
							}
							return Session.OwnerOfTeam(teamTournamentRecord.TeamId);
						}
						Human human = Session.OwnerOfTeam(dataMatch.Team1Id);
						Human human2 = Session.OwnerOfTeam(dataMatch.Team2Id);
						if (human != null && human2 != null && human2 == Context.Current)
						{
							return human2;
						}
						return human ?? human2;
					}
					Human human3 = Session.OwnerOfTeam(contractOffer.TeamInput);
					Human human4 = Session.OwnerOfTeam(contractOffer.TeamOutput);
					if (human3 != null && human4 != null && human4 == Context.Current)
					{
						return human4;
					}
					return human3 ?? human4;
				}
				return Session.OwnerOfTeam(dataUser.TeamId);
			}
			return Session.OwnerOfTeam(team);
		}
		return null;
	}
}
