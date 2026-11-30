using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

internal static class ManagerDeals
{
	internal static bool CompletingManagerDeal;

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
		Patch(AccessTools.Method(typeof(ContractEngine), "CreateTransferOffer"), "BeforeBid", prefix: true, 200);
		Patch(AccessTools.Method(typeof(MarketBook), "IsInsideManagersProperty"), "AfterInsideProperty", prefix: false);
		MethodInfo methodBase = AccessTools.Method(typeof(OfferLifecycle), "CompleteAiBuyerSellerSideTransfer");
		Patch(methodBase, "BeforeComplete", prefix: true);
		Patch(methodBase, "AfterComplete", prefix: false);
		Patch(AccessTools.Method(typeof(AiAcquisitionPasses), "BenchWeakestSameRoleAndList"), "NotInHumanSquads", prefix: true);
		Patch(AccessTools.Method(typeof(AiAcquisitionPasses), "KeepOneAwperInTheFive"), "NotInHumanSquads", prefix: true);
		Patch(AccessTools.Method(typeof(ContractEngine), "SendUserCounterTransferOfferAsSeller"), "BeforeCounter", prefix: true, 200);
		Patch(AccessTools.Method(typeof(ContractEngine), "AddToTransfer"), "AfterAccepted", prefix: false);
		Patch(AccessTools.Method(typeof(ContractEngine), "DeactivatedOffer"), "AfterTurnedDown", prefix: false);
		Patch(AccessTools.Method(typeof(ContractEngine), "RaisePlayerTransferDemand"), "BeforeRaiseDemand", prefix: true, 700);
		Patch(AccessTools.Method(typeof(ContractEngine), "CollapseSellerSideTransfer"), "BeforeCollapse", prefix: true, 700);
		Patch(AccessTools.Method(typeof(ContractEngine), "TryCancelStaleSellerTransfer"), "BeforeCancelStale", prefix: true, 700);
		Patch(AccessTools.Method(typeof(ContractEngine), "TickDueTransfers"), "AfterTickDueTransfers", prefix: false, 300);
		foreach (string mbName in new[] { "Book", "MayBook" })
		{
			MethodInfo mbMethod = AccessTools.Method(typeof(MarketBook), mbName);
			if (mbMethod != null)
			{
				try
				{
					harmony.Patch(
						mbMethod,
						prefix: new HarmonyMethod(typeof(ManagerDeals).GetMethod("BeforeOwnClubOnly", BindingFlags.Static | BindingFlags.NonPublic)) { priority = 800 },
						finalizer: new HarmonyMethod(typeof(ManagerDeals).GetMethod("AfterOwnClubOnly", BindingFlags.Static | BindingFlags.NonPublic)));
					count++;
				}
				catch (System.Exception ex)
				{
					MpLog.Error("Manager deals on MarketBook." + mbName, ex);
				}
			}
		}
		Patch(AccessTools.Method(typeof(PlayerPersonalDemandsEvaluator), "AiCanMeetDemand"), "AfterCanMeet", prefix: false);
		try
		{
			MethodInfo processSeller = AccessTools.Method(typeof(ContractEngine), "ProcessDueSellerSideTransfer");
			if (processSeller != null)
			{
				harmony.Patch(
					processSeller,
					prefix: new HarmonyMethod(typeof(ManagerDeals).GetMethod("BeforeProcessSeller", BindingFlags.Static | BindingFlags.NonPublic)) { priority = 700 },
					postfix: new HarmonyMethod(typeof(ManagerDeals).GetMethod("AfterProcessSeller", BindingFlags.Static | BindingFlags.NonPublic)) { priority = 200 },
					finalizer: new HarmonyMethod(typeof(ManagerDeals).GetMethod("FinishProcessSeller", BindingFlags.Static | BindingFlags.NonPublic)));
				count++;
			}
			else
			{
				MpLog.Warn("Manager deals: ContractEngine.ProcessDueSellerSideTransfer not found.");
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Manager deals on ContractEngine.ProcessDueSellerSideTransfer", ex);
		}
		MpLog.Info($"Manager deals on {count} methods.");
		void Patch(MethodBase methodBase2, string name, bool prefix, int priority = 400)
		{
			if (methodBase2 == null)
			{
				MpLog.Warn("Manager deals: a method wasn't found for " + name + ".");
				return;
			}
			try
			{
				HarmonyMethod harmonyMethod = new HarmonyMethod(typeof(ManagerDeals).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic))
				{
					priority = priority
				};
				if (prefix)
				{
					harmony.Patch(methodBase2, harmonyMethod);
				}
				else
				{
					harmony.Patch(methodBase2, null, harmonyMethod);
				}
				count++;
			}
			catch (System.Exception ex)
			{
				MpLog.Error("Manager deals on " + methodBase2.DeclaringType?.Name + "." + methodBase2.Name, ex);
			}
		}
	}

	private static (Human Buyer, Human Seller) Sides(ContractOffer offer)
	{
		if (offer == null)
		{
			return (Buyer: null, Seller: null);
		}
		try
		{
			return (Buyer: Session.OwnerOfTeam(offer.TeamInput), Seller: Session.OwnerOfTeam(offer.TeamOutput));
		}
		catch
		{
			return (Buyer: null, Seller: null);
		}
	}

	private static bool BetweenManagers(ContractOffer offer)
	{
		var (human, human2) = Sides(offer);
		if (human != null && human2 != null)
		{
			return human != human2;
		}
		return false;
	}

	private static string Nick(DataUser u)
	{
		try
		{
			return u?.TryCast<DataPlayer>()?.Nick ?? u?.Id ?? "?";
		}
		catch
		{
			return "?";
		}
	}

	private static bool BeforeBid(ContractEngine __instance, DataUser player, TypeContract typeContract, int loanDuration, int fee, Il2CppSystem.DateTime date)
	{
		if (!Session.Active || !FirewallPatches.SharedLogicNow || player == null || __instance == null)
		{
			return true;
		}
		Human current = Context.Current;
		Human human;
		try
		{
			human = Session.OwnerOfTeam(player.TeamId);
		}
		catch
		{
			return true;
		}
		if (current == null || human == null || human == current || current.Team == null)
		{
			return true;
		}
		DataPlayer dataPlayer = player.TryCast<DataPlayer>();
		if (dataPlayer == null)
		{
			return false;
		}
		CoopRivalry.WarnOnOffer(current, player);
		int salary = 0;
		try
		{
			salary = dataPlayer.Contract?.Salary ?? 0;
		}
		catch
		{
		}
		int durationMonths = ((typeContract == TypeContract.LOAN) ? System.Math.Max(1, loanDuration) : 24);
		int num = OffersFrom(current, dataPlayer);
		Iamgri.ManagerBidNow = true;
		try
		{
			using (Context.Enter(human))
			{
				__instance.CreateAIOfferToUserPlayer(current.Team, dataPlayer, fee, durationMonths, typeContract, loanDuration, date, BuyerUrgency.Medium, salary);
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Bid between managers", ex);
		}
		finally
		{
			Iamgri.ManagerBidNow = false;
		}
		bool flag = OffersFrom(current, dataPlayer) > num;
		MpLog.Event("manager-bid", $"{current.TeamId} -> {human.TeamId} for {dataPlayer.Id}: fee {fee} {typeContract} {loanDuration} -> {(flag ? "sent" : "refused by the game")}");
		if (current == Session.Local)
		{
			MpGame.Notice(flag ? $"Предложение по {Nick(dataPlayer)} отправлено менеджеру {human.TeamId}: он примет или отклонит его в почте." : ("Игра отклонила предложение по " + Nick(dataPlayer) + " (идут другие переговоры, недавний переход или аренда)."));
		}
		return false;
	}

	private static int OffersFrom(Human buyer, DataPlayer p)
	{
		int num = 0;
		try
		{
			Il2CppSystem.Collections.Generic.List<ContractOffer> transferOffers = DataOffers.TransferOffers;
			int num2 = 0;
			while (transferOffers != null && num2 < transferOffers.Count)
			{
				ContractOffer contractOffer = transferOffers[num2];
				if (contractOffer != null && contractOffer.UserId == p.Id && contractOffer.TeamInput == buyer.TeamId)
				{
					num++;
				}
				num2++;
			}
		}
		catch
		{
		}
		return num;
	}

	private static void AfterInsideProperty(ContractOffer __0, ref bool __result)
	{
		if (__result && Session.Active && __0 != null && BetweenManagers(__0))
		{
			__result = false;
		}
	}

	private static void BeforeOwnClubOnly(ContractOffer __0, out bool __state)
	{
		__state = Session.Active && __0 != null && BetweenManagers(__0);
		if (__state)
		{
			FirewallPatches.OwnClubOnly++;
		}
	}

	private static System.Exception AfterOwnClubOnly(System.Exception __exception, bool __state)
	{
		if (__state)
		{
			FirewallPatches.OwnClubOnly--;
		}
		return __exception;
	}

	private static void AfterCanMeet(PlayerDemand __0, int __1, ContractOffer __2, ref bool __result)
	{
		if (!__result && Session.Active && __2 != null && BetweenManagers(__2))
		{
			__result = true;
			bool bumped = (int)__0 == 1 && __1 > __2.Salary;
			if (bumped)
			{
				__2.Salary = __1;
			}
			var (buyer, seller) = Sides(__2);
			MpLog.Event("manager-offer-demand-met", $"{Nick(__2.User)} {buyer?.TeamId}->{seller?.TeamId}: {__0} {__1}, wage now {__2.Salary}");
		}
	}

	private static void BeforeComplete(ContractOffer __0, out int __state)
	{
		__state = int.MinValue;
		if (!Session.Active || !BetweenManagers(__0))
		{
			return;
		}
		try
		{
			__state = Sides(__0).Buyer.Team.TransferBudget;
		}
		catch
		{
		}
	}

	private static void AfterComplete(ContractOffer __0, int __state)
	{
		if (__state == int.MinValue || !Session.Active || __0 == null)
		{
			return;
		}
		(Human Buyer, Human Seller) tuple = Sides(__0);
		Human item = tuple.Buyer;
		Human item2 = tuple.Seller;
		DataTeam dataTeam = item?.Team;
		if (dataTeam == null)
		{
			return;
		}
		int num = 0;
		try
		{
			num = __state - dataTeam.TransferBudget;
			dataTeam.TransferBudget = __state;
			if (num <= 0)
			{
				num = __0.TransferPrice;
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Deal between managers: the buyer's budget", ex);
			return;
		}
		if (num > 0)
		{
			try
			{
				string text = Nick(__0.User);
				using (Context.Enter(item))
				{
					FinancesEventEngine.Instance?.FinanceOperation(-num, FinanceType.TRANSFER, "Трансфер: " + text + " из " + item2?.TeamId, Context.Club(item));
				}
			}
			catch (System.Exception ex2)
			{
				MpLog.Error("Deal between managers: charging the buyer", ex2);
			}
		}
		MpLog.Event("manager-deal", $"{item2?.TeamId} -> {item.TeamId}: {Nick(__0.User)} for {num}");
	}

	private static bool NotInHumanSquads(DataTeam __0)
	{
		if (!Session.Active || __0 == null)
		{
			return true;
		}
		try
		{
			if (Session.OwnerOfTeam(__0.Id) == null)
			{
				return true;
			}
		}
		catch
		{
			return true;
		}
		MpLog.Event("skipped-ai-squad-edit", __0.Id);
		return false;
	}

	private static bool BeforeCounter(ContractEngine __instance, ContractOffer __0, int __1, Il2CppSystem.DateTime __2, TypeContract __3, int __4)
	{
		if (!Session.Active || !BetweenManagers(__0))
		{
			return true;
		}
		// Let ActionCapture intercept LocalAction first so the counter-offer is broadcast to every PC.
		if (!FirewallPatches.SharedLogicNow)
		{
			return true;
		}
		var (buyer, seller) = Sides(__0);
		if (buyer == null || seller == null || __instance == null)
		{
			return false;
		}
		string nick = Nick(__0.User);
		string dateText = "";
		try
		{
			dateText = new System.DateTime(__2.Ticks).ToString("d MMM yyyy");
		}
		catch
		{
		}
		string dealLabel = (__3 == TypeContract.LOAN) ? $"аренду ({__4} мес.)" : "выкуп";
		try
		{
			__instance.DeactivatedOffer(__0);
		}
		catch
		{
		}
		try
		{
			using (Context.Enter(buyer))
			{
				DataEmail email = new DataEmail(EmailAuthorFactory.Create(seller.Team), isIncoming: true)
				{
					Date = GlobalValues.CurrentDate,
					IsRead = false
				};
				email.WithSubject($"Контрпредложение по {nick} от {VrsCore.TeamName(seller.TeamId)}")
					.WithBodyBeforeContent(
						$"Менеджер клуба {VrsCore.TeamName(seller.TeamId)} прислал контрпредложение по игроку {nick}:\n\n" +
						$"• Условия: {dealLabel}\n" +
						$"• Сумма: ${__1:N0}\n" +
						(string.IsNullOrEmpty(dateText) ? "" : $"• Дата перехода: {dateText}\n") +
						"\nЕсли условия устраивают — откройте профиль игрока и отправьте новое предложение с этой суммой.");
				DataEmails.Add(email);
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("ManagerDeals.BeforeCounter email", ex);
		}
		MpLog.Event("manager-counter", $"{seller.TeamId} -> {buyer.TeamId} for {nick}: fee {__1} {__3} loan {__4} date {dateText}");
		if (seller == Session.Local)
		{
			MpGame.Notice($"Контрпредложение по {nick} (${__1:N0}) отправлено в почту менеджеру {VrsCore.TeamName(buyer.TeamId)}.");
		}
		else if (buyer == Session.Local)
		{
			MpGame.Notice($"{VrsCore.TeamName(seller.TeamId)} прислал контрпредложение по {nick}: ${__1:N0}. Подробности в почте.");
		}
		return false;
	}

	private static bool BeforeCancelStale(ContractOffer __0, ref bool __result)
	{
		if (!Session.Active || !BetweenManagers(__0))
		{
			return true;
		}
		__result = false;
		MpLog.Event("manager-deal-keep-stale", $"{__0?.Id} {Nick(__0?.User)}");
		return false;
	}

	private static void AfterTickDueTransfers()
	{
		if (!Session.Active || !Context.OnMainThread)
		{
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.List<ContractOffer> transfers = DataOffers.ContractTransfers;
			if (transfers == null || transfers.Count == 0)
			{
				return;
			}
			long todayTicks = GlobalValues.CurrentDate.Ticks;
			System.Collections.Generic.List<ContractOffer> due = null;
			for (int i = 0; i < transfers.Count; i++)
			{
				ContractOffer offer = transfers[i];
				if (offer == null || !BetweenManagers(offer))
				{
					continue;
				}
				if (offer.TransferDate.Ticks > todayTicks)
				{
					continue;
				}
				var (buyer, seller) = Sides(offer);
				if (buyer == null || seller == null)
				{
					continue;
				}
				// Must still belong to seller (not yet moved to buyer and not sold elsewhere).
				if (HumanTransferBudget.JoinedBuyer(offer.UserId, buyer))
				{
					continue;
				}
				if (!HumanTransferBudget.JoinedBuyer(offer.UserId, seller))
				{
					continue;
				}
				due ??= new System.Collections.Generic.List<ContractOffer>();
				due.Add(offer);
			}
			if (due == null)
			{
				return;
			}
			foreach (ContractOffer offer in due)
			{
				var (buyer, seller) = Sides(offer);
				BudgetLedger ledger = Context.Club(buyer);
				if (ledger != null && ledger.TransferBudget < offer.TransferPrice)
				{
					MpLog.Event("manager-deal-due-unaffordable", $"{offer.Id} {Nick(offer.User)} {seller.TeamId}->{buyer.TeamId}: budget {ledger.TransferBudget} < {offer.TransferPrice}");
					continue;
				}
				int savedAiBudget = int.MinValue;
				CompletingManagerDeal = true;
				try
				{
					if (buyer.Team != null && ledger != null)
					{
						savedAiBudget = buyer.Team.TransferBudget;
						buyer.Team.TransferBudget = System.Math.Max(0, ledger.TransferBudget);
					}
					MpLog.Event("manager-deal-due-complete", $"{offer.Id} {Nick(offer.User)} {seller.TeamId}->{buyer.TeamId} fee {offer.TransferPrice}");
					using (Context.Enter(seller))
					{
						OfferLifecycle.CompleteAiBuyerSellerSideTransfer(offer);
					}
				}
				catch (System.Exception ex)
				{
					MpLog.Error("ManagerDeals.AfterTickDueTransfers complete", ex);
				}
				finally
				{
					if (savedAiBudget != int.MinValue && buyer.Team != null)
					{
						buyer.Team.TransferBudget = savedAiBudget;
					}
					CompletingManagerDeal = false;
				}
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("ManagerDeals.AfterTickDueTransfers", ex);
		}
	}

	private static void AfterAccepted(ContractOffer __0)
	{
		Trace(__0, "accepted");
		TellBuyer(__0, accepted: true);
	}

	private static void AfterTurnedDown(ContractOffer __0)
	{
		Trace(__0, "off");
		TellBuyer(__0, accepted: false);
	}

	private static void Trace(ContractOffer offer, string what)
	{
		if (!Session.Active || offer == null || !BetweenManagers(offer))
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			StackFrame[] frames = new StackTrace(2, fNeedFileInfo: false).GetFrames();
			if (frames != null)
			{
				StackFrame[] array = frames;
				for (int i = 0; i < array.Length; i++)
				{
					MethodBase method = array[i].GetMethod();
					if (method != null && list.Count < 8)
					{
						list.Add((method.DeclaringType?.Name ?? "?") + "." + method.Name);
					}
				}
			}
			var (human, human2) = Sides(offer);
			MpLog.Event("manager-offer-" + what, $"{Nick(offer.User)} {human?.TeamId}->{human2?.TeamId} {offer.Id} price {offer.TransferPrice} round {offer.RoundNumber} nego {offer.IsActiveNegolations}; day {Lockstep.Simulating}, command {CommandBus.Applying}, as {Context.Current?.TeamId}; {string.Join(" < ", list)}");
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Manager deal trace", ex);
		}
	}

	private static bool BeforeRaiseDemand(ContractOffer __0, ref bool __result)
	{
		if (!Session.Active || !BetweenManagers(__0))
		{
			return true;
		}
		__result = false;
		MpLog.Event("manager-deal-skip-demand", $"{__0?.Id} {Nick(__0?.User)}");
		return false;
	}

	private static bool BeforeCollapse(ContractOffer __0)
	{
		if (!Session.Active || !BetweenManagers(__0))
		{
			return true;
		}
		var (buyer, seller) = Sides(__0);
		if (buyer != null)
		{
			BudgetLedger ledger = Context.Club(buyer);
			if (ledger == null || ledger.TransferBudget >= __0.TransferPrice)
			{
				MpLog.Event("manager-deal-collapse-prevented", $"{__0.Id} {Nick(__0.User)} {seller?.TeamId}->{buyer.TeamId} fee {__0.TransferPrice}");
				return false;
			}
			if (buyer == Session.Local || seller == Session.Local)
			{
				MpGame.Notice($"Трансфер {Nick(__0.User)} ({seller?.TeamId} → {buyer.TeamId}) сорвался: недостаточно трансферного бюджета у {buyer.TeamId}.");
			}
		}
		return true;
	}

	private static void BeforeProcessSeller(ContractOffer __0, out int __state)
	{
		__state = int.MinValue;
		if (!Session.Active || !BetweenManagers(__0))
		{
			return;
		}
		CompletingManagerDeal = true;
		try
		{
			Human buyer = Sides(__0).Buyer;
			BudgetLedger ledger = (buyer != null) ? Context.Club(buyer) : null;
			if (buyer?.Team != null && ledger != null)
			{
				__state = buyer.Team.TransferBudget;
				buyer.Team.TransferBudget = System.Math.Max(0, ledger.TransferBudget);
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("ManagerDeals.BeforeProcessSeller", ex);
		}
	}

	private static void AfterProcessSeller(ContractOffer __0, int __state)
	{
		if (!Session.Active || __0 == null || !BetweenManagers(__0))
		{
			return;
		}
		try
		{
			var (buyer, seller) = Sides(__0);
			if (buyer == null || seller == null)
			{
				return;
			}
			if (HumanTransferBudget.JoinedBuyer(__0.UserId, buyer))
			{
				return;
			}
			if (__0.TransferDate.Ticks > GlobalValues.CurrentDate.Ticks)
			{
				return;
			}
			BudgetLedger ledger = Context.Club(buyer);
			if (ledger != null && ledger.TransferBudget < __0.TransferPrice)
			{
				MpLog.Event("manager-deal-unaffordable", $"{__0.Id} {Nick(__0.User)} {seller.TeamId}->{buyer.TeamId}: budget {ledger.TransferBudget} < fee {__0.TransferPrice}");
				return;
			}
			MpLog.Event("manager-deal-fallback-complete", $"{__0.Id} {Nick(__0.User)} {seller.TeamId}->{buyer.TeamId} fee {__0.TransferPrice}");
			OfferLifecycle.CompleteAiBuyerSellerSideTransfer(__0);
		}
		catch (System.Exception ex)
		{
			MpLog.Error("ManagerDeals.AfterProcessSeller", ex);
		}
	}

	private static System.Exception FinishProcessSeller(ContractOffer __0, int __state, System.Exception __exception)
	{
		try
		{
			if (__state != int.MinValue && __0 != null)
			{
				Human buyer = Sides(__0).Buyer;
				if (buyer?.Team != null)
				{
					buyer.Team.TransferBudget = __state;
				}
			}
		}
		catch
		{
		}
		finally
		{
			CompletingManagerDeal = false;
		}
		return __exception;
	}

	private static void TellBuyer(ContractOffer offer, bool accepted)
	{
		if (!Session.Active || !CommandBus.Applying || offer == null)
		{
			return;
		}
		var (human, human2) = Sides(offer);
		if (human != null && human2 != null && human != human2 && human == Session.Local && Context.Current == human2)
		{
			string value = "";
			try
			{
				value = " (" + new System.DateTime(offer.TransferDate.Ticks).ToString("d MMM yyyy") + ")";
			}
			catch
			{
			}
			MpGame.Notice(accepted ? $"{human2.TeamId} принял ваше предложение по {Nick(offer.User)}: переход состоится в дату трансфера{value}." : (human2.TeamId + " отклонил ваше предложение по " + Nick(offer.User) + "."));
		}
	}
}
