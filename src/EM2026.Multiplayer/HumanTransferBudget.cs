using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

internal static class HumanTransferBudget
{
	private sealed class PendingDeal
	{
		public string OfferId;
		public string UserId;
		public string Nick;
		public Human Buyer;
		public string SellerId;
		public int Fee;
		public bool ToAcademy;
		public BudgetLedger Ledger;
		public int TransferBudgetBefore;
	}

	private static readonly System.Collections.Generic.Stack<System.Collections.Generic.List<PendingDeal>> Stack = new System.Collections.Generic.Stack<System.Collections.Generic.List<PendingDeal>>();
	private static readonly System.Collections.Generic.HashSet<string> _announced = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

	public static void Reset()
	{
		Stack.Clear();
		_announced.Clear();
	}

	public static void Apply(Harmony harmony)
	{
		int patched = 0;
		PatchOne(harmony, "TickDueTransfers", "BeforeTickDueTransfers", "AfterTickDueTransfers", ref patched);
		PatchOne(harmony, "AddToTransfer", "BeforeAddToTransfer", "AfterAddToTransfer", ref patched);
		try
		{
			MethodInfo createContract = AccessTools.Method(typeof(ContractEngine), "CreateNewContractPlayer");
			if (createContract != null)
			{
				harmony.Patch(createContract, postfix: new HarmonyMethod(typeof(HumanTransferBudget), "AfterCreateNewContractPlayer") { priority = 200 });
				patched++;
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget patch CreateNewContractPlayer", ex);
		}
		MpLog.Info($"HumanTransferBudget: patched {patched} ContractEngine methods.");
	}

	private static void PatchOne(Harmony harmony, string targetName, string preName, string postName, ref int patched)
	{
		try
		{
			MethodInfo method = AccessTools.Method(typeof(ContractEngine), targetName);
			if (method == null)
			{
				MpLog.Warn("HumanTransferBudget: ContractEngine." + targetName + " not found.");
				return;
			}
			harmony.Patch(
				method,
				new HarmonyMethod(typeof(HumanTransferBudget), preName) { priority = 600 },
				new HarmonyMethod(typeof(HumanTransferBudget), postName) { priority = 200 });
			patched++;
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget patch " + targetName, ex);
		}
	}

	private static void BeforeTickDueTransfers()
	{
		CaptureSnapshot(extraOffer: null);
	}

	private static void AfterTickDueTransfers()
	{
		ChargeCompletedFromSnapshot();
	}

	private static void BeforeAddToTransfer(ContractOffer __0)
	{
		CaptureSnapshot(extraOffer: __0);
	}

	private static void AfterAddToTransfer()
	{
		ChargeCompletedFromSnapshot();
	}

	private static void AfterCreateNewContractPlayer(ContractOffer __0)
	{
		if (!Session.Active || !Context.OnMainThread || __0 == null || string.IsNullOrEmpty(__0.UserId))
		{
			return;
		}
		try
		{
			Human buyer = Session.OwnerOfTeam(__0.TeamInput);
			if (buyer == null || !JoinedBuyer(__0.UserId, buyer))
			{
				return;
			}
			string nick = __0.UserId;
			try
			{
				DataUser u = __0.User;
				nick = u?.TryCast<DataPlayer>()?.Nick ?? u?.Nick ?? __0.UserId;
			}
			catch { }
			AnnounceTransfer(buyer, __0.UserId, nick, __0.TeamOutput ?? "", __0.TransferPrice);
		}
		catch
		{
		}
	}

	private static void CaptureSnapshot(ContractOffer extraOffer)
	{
		if (!Session.Active || !Context.OnMainThread)
		{
			Stack.Push(null);
			return;
		}
		System.Collections.Generic.List<PendingDeal> list = null;
		System.Collections.Generic.HashSet<string> seenUsers = null;
		try
		{
			long todayTicks = GlobalValues.CurrentDate.Ticks;
			if (extraOffer != null)
			{
				TryAddOffer(extraOffer, todayTicks, isExtra: true, ref list, ref seenUsers);
			}
			Il2CppSystem.Collections.Generic.List<ContractOffer> transfers = DataOffers.ContractTransfers;
			if (transfers != null)
			{
				for (int i = 0; i < transfers.Count; i++)
				{
					ContractOffer offer = transfers[i];
					if (offer != null)
					{
						TryAddOffer(offer, todayTicks, isExtra: false, ref list, ref seenUsers);
					}
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget.CaptureSnapshot", ex);
		}
		Stack.Push(list);
	}

	private static void TryAddOffer(
		ContractOffer offer,
		long todayTicks,
		bool isExtra,
		ref System.Collections.Generic.List<PendingDeal> list,
		ref System.Collections.Generic.HashSet<string> seenUsers)
	{
		if (offer == null || string.IsNullOrEmpty(offer.UserId))
		{
			return;
		}
		if (!isExtra && !offer.IsActiveNegolations && offer.TransferDate.Ticks > todayTicks)
		{
			return;
		}
		Human buyer = Session.OwnerOfTeam(offer.TeamInput);
		if (buyer == null)
		{
			return;
		}
		// Only snapshot offers where the player has NOT yet moved to the buyer before this call.
		if (JoinedBuyer(offer.UserId, buyer))
		{
			return;
		}
		BudgetLedger ledger = (offer.ToAcademy && Context.Academy(buyer) != null)
			? Context.Academy(buyer)
			: Context.Club(buyer);
		seenUsers ??= new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
		string key = buyer.TeamId + "|" + offer.UserId;
		if (!seenUsers.Add(key))
		{
			return;
		}
		string nick = offer.UserId ?? "?";
		try
		{
			DataUser user = offer.User;
			nick = user?.TryCast<DataPlayer>()?.Nick ?? user?.Nick ?? offer.UserId ?? "?";
		}
		catch
		{
		}
		list ??= new System.Collections.Generic.List<PendingDeal>();
		list.Add(new PendingDeal
		{
			OfferId = offer.Id,
			UserId = offer.UserId,
			Nick = nick,
			Buyer = buyer,
			SellerId = offer.TeamOutput ?? "",
			Fee = Math.Max(0, offer.TransferPrice),
			ToAcademy = offer.ToAcademy,
			Ledger = ledger,
			TransferBudgetBefore = ledger?.TransferBudget ?? 0
		});
	}

	private static void ChargeCompletedFromSnapshot()
	{
		if (Stack.Count == 0)
		{
			return;
		}
		System.Collections.Generic.List<PendingDeal> list = Stack.Pop();
		if (list == null || list.Count == 0 || !Session.Active)
		{
			return;
		}
		try
		{
			foreach (PendingDeal deal in list)
			{
				if (!JoinedBuyer(deal.UserId, deal.Buyer))
				{
					continue;
				}
				// 1. Charge missing transfer fee for non-anchor human buyers (deterministic lockstep budget fix).
				if (!deal.Buyer.IsAnchor && deal.Fee > 0 && deal.Ledger != null)
				{
					int spent = deal.TransferBudgetBefore - deal.Ledger.TransferBudget;
					int missing = deal.Fee - Math.Max(0, spent);
					if (missing > 0)
					{
						try
						{
							using (Context.Enter(deal.Buyer))
							{
								string sellerName = string.IsNullOrEmpty(deal.SellerId) ? "свободный агент" : VrsCore.TeamName(deal.SellerId);
								FinancesEventEngine.Instance?.FinanceOperation(-missing, FinanceType.TRANSFER, "Трансфер: " + deal.Nick + " (" + sellerName + ")", deal.Ledger);
							}
							MpLog.Event("human-transfer-charge", $"{deal.Buyer.TeamId} paid {missing} for {deal.Nick} (fee {deal.Fee}, before {deal.TransferBudgetBefore}, after {deal.Ledger.TransferBudget})");
						}
						catch (Exception ex)
						{
							MpLog.Error("HumanTransferBudget charge for " + deal.Buyer.TeamId + " / " + deal.Nick, ex);
						}
					}
				}
				// 2. Always announce friend's completed signing (host OR client, paid OR free agent!).
				AnnounceTransfer(deal.Buyer, deal.UserId, deal.Nick, deal.SellerId, deal.Fee);
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget.ChargeCompletedFromSnapshot", ex);
		}
	}

	private static void AnnounceTransfer(Human buyer, string userId, string nick, string sellerId, int fee)
	{
		if (buyer == null || Session.Local == null || buyer == Session.Local)
		{
			return;
		}
		string dedup = $"{GlobalValues.CurrentDate.Ticks}|{buyer.TeamId}|{userId}";
		if (!_announced.Add(dedup))
		{
			return;
		}
		string buyerName = VrsCore.TeamName(buyer.TeamId);
		string sellerLabel = string.IsNullOrEmpty(sellerId) ? "свободных агентов" : VrsCore.TeamName(sellerId);
		string feeLabel = fee > 0 ? $" за ${fee:N0}" : " (бесплатно)";
		MpGame.Notice($"Трансфер друга: {buyerName} подписал {nick} из {sellerLabel}{feeLabel}!");
		MpLog.Event("friend-transfer-feed", $"{buyer.TeamId} signed {nick} from {sellerId} fee={fee}");
	}

	internal static bool JoinedBuyer(string userId, Human buyer)
	{
		try
		{
			if (string.IsNullOrEmpty(userId) || buyer == null)
			{
				return false;
			}
			string expectedMain = buyer.TeamId;
			string expectedAcad = buyer.AcademyId;
			DataPlayer player = DataBase<DataPlayers, DataPlayer>.Get(userId);
			if (player != null)
			{
				return player.TeamId == expectedMain || (!string.IsNullOrEmpty(expectedAcad) && player.TeamId == expectedAcad);
			}
			DataStaff staff = DataBase<DataStaffs, DataStaff>.Get(userId);
			if (staff != null)
			{
				return staff.TeamId == expectedMain || (!string.IsNullOrEmpty(expectedAcad) && staff.TeamId == expectedAcad);
			}
		}
		catch
		{
		}
		return false;
	}
}
