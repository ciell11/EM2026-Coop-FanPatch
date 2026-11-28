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

	private static readonly System.Collections.Generic.List<PendingDeal> Snapshot = new System.Collections.Generic.List<PendingDeal>();

	public static void Apply(Harmony harmony)
	{
		try
		{
			MethodInfo method = AccessTools.Method(typeof(ContractEngine), "TickDueTransfers");
			if (method == null)
			{
				MpLog.Warn("HumanTransferBudget: ContractEngine.TickDueTransfers not found.");
				return;
			}
			harmony.Patch(
				method,
				new HarmonyMethod(typeof(HumanTransferBudget), "BeforeTickDueTransfers") { priority = 600 },
				new HarmonyMethod(typeof(HumanTransferBudget), "AfterTickDueTransfers") { priority = 200 });
			MpLog.Info("HumanTransferBudget: patched ContractEngine.TickDueTransfers.");
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget patch", ex);
		}
	}

	private static void BeforeTickDueTransfers()
	{
		Snapshot.Clear();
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
			for (int i = 0; i < transfers.Count; i++)
			{
				ContractOffer offer = transfers[i];
				if (offer == null || offer.TransferPrice <= 0)
				{
					continue;
				}
				Human buyer = Session.OwnerOfTeam(offer.TeamInput);
				if (buyer == null || buyer.IsAnchor)
				{
					continue;
				}
				// Manager-to-manager deals are handled by ManagerDeals.AfterComplete.
				Human seller = Session.OwnerOfTeam(offer.TeamOutput);
				if (seller != null && seller != buyer)
				{
					continue;
				}
				BudgetLedger ledger = (offer.ToAcademy && Context.Academy(buyer) != null)
					? Context.Academy(buyer)
					: Context.Club(buyer);
				if (ledger == null)
				{
					continue;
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
				Snapshot.Add(new PendingDeal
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
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget.BeforeTickDueTransfers", ex);
		}
	}

	private static void AfterTickDueTransfers()
	{
		if (Snapshot.Count == 0 || !Session.Active)
		{
			Snapshot.Clear();
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.List<ContractOffer> transfers = DataOffers.ContractTransfers;
			foreach (PendingDeal deal in Snapshot)
			{
				if (StillPending(transfers, deal.OfferId))
				{
					continue;
				}
				if (!JoinedBuyer(deal))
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
				}
				catch (Exception ex)
				{
					MpLog.Error("HumanTransferBudget charge for " + deal.Buyer.TeamId + " / " + deal.Nick, ex);
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanTransferBudget.AfterTickDueTransfers", ex);
		}
		finally
		{
			Snapshot.Clear();
		}
	}

	private static bool StillPending(Il2CppSystem.Collections.Generic.List<ContractOffer> transfers, string offerId)
	{
		if (transfers == null || string.IsNullOrEmpty(offerId))
		{
			return false;
		}
		for (int i = 0; i < transfers.Count; i++)
		{
			ContractOffer offer = transfers[i];
			if (offer != null && offer.Id == offerId)
			{
				return true;
			}
		}
		return false;
	}

	private static bool JoinedBuyer(PendingDeal deal)
	{
		try
		{
			if (string.IsNullOrEmpty(deal.UserId))
			{
				return false;
			}
			string expectedMain = deal.Buyer.TeamId;
			string expectedAcad = deal.Buyer.AcademyId;
			DataPlayer player = DataBase<DataPlayers, DataPlayer>.Get(deal.UserId);
			if (player != null)
			{
				return player.TeamId == expectedMain || (!string.IsNullOrEmpty(expectedAcad) && player.TeamId == expectedAcad);
			}
			DataStaff staff = DataBase<DataStaffs, DataStaff>.Get(deal.UserId);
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
