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

	public static void Apply(Harmony harmony)
	{
		int patched = 0;
		PatchOne(harmony, "TickDueTransfers", "BeforeTickDueTransfers", "AfterTickDueTransfers", ref patched);
		PatchOne(harmony, "AddToTransfer", "BeforeAddToTransfer", "AfterAddToTransfer", ref patched);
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
		if (offer == null || offer.TransferPrice <= 0 || string.IsNullOrEmpty(offer.UserId))
		{
			return;
		}
		// Skip already-inactive historical offers unless this is the offer being added right now or due today.
		if (!isExtra && !offer.IsActiveNegolations && offer.TransferDate.Ticks > todayTicks)
		{
			return;
		}
		Human buyer = Session.OwnerOfTeam(offer.TeamInput);
		if (buyer == null || buyer.IsAnchor)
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
		if (ledger == null)
		{
			return;
		}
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
			Fee = offer.TransferPrice,
			ToAcademy = offer.ToAcademy,
			Ledger = ledger,
			TransferBudgetBefore = ledger.TransferBudget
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
				// Complete detection: player was NOT in buyer before the call, and IS in buyer now.
				if (!JoinedBuyer(deal.UserId, deal.Buyer))
				{
					continue;
				}
				int spent = deal.TransferBudgetBefore - deal.Ledger.TransferBudget;
				int missing = deal.Fee - Math.Max(0, spent);
				if (missing <= 0)
				{
					continue;
				}
				try
				{
					using (Context.Enter(deal.Buyer))
					{
						string sellerName = string.IsNullOrEmpty(deal.SellerId) ? "свободный агент" : VrsCore.TeamName(deal.SellerId);
						FinancesEventEngine.Instance?.FinanceOperation(-missing, FinanceType.TRANSFER, "Трансфер: " + deal.Nick + " (" + sellerName + ")", deal.Ledger);
					}
					MpLog.Event("human-transfer-charge", $"{deal.Buyer.TeamId} paid {missing} for {deal.Nick} (fee {deal.Fee}, before {deal.TransferBudgetBefore}, after {deal.Ledger.TransferBudget})");
					// Feature #3: Live friend transfer feed notice
					if (Session.Local != null && deal.Buyer != Session.Local)
					{
						string sellerLabel = string.IsNullOrEmpty(deal.SellerId) ? "св. агентов" : VrsCore.TeamName(deal.SellerId);
						MpGame.Notice($"Трансфер: {VrsCore.TeamName(deal.Buyer.TeamId)} подписал {deal.Nick} из {sellerLabel} за ${deal.Fee:N0}!");
					}
				}
				catch (Exception ex)
				{
					MpLog.Error("HumanTransferBudget charge for " + deal.Buyer.TeamId + " / " + deal.Nick, ex);
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget.ChargeCompletedFromSnapshot", ex);
		}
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
