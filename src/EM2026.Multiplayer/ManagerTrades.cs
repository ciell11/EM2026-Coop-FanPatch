using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace EM2026.Multiplayer;

internal static class ManagerTrades
{
	internal sealed class TradeOffer
	{
		public string Id;
		public string FromTeamId;
		public string ToTeamId;
		public string GivePlayerId;
		public string WantPlayerId;
		public int CashFromProposer; // > 0: FromTeam pays ToTeam; < 0: ToTeam pays FromTeam
		public int Day;
	}

	internal static readonly List<TradeOffer> Pending = new List<TradeOffer>();

	private static readonly HashSet<string> _inFlight = new HashSet<string>(StringComparer.Ordinal);

	private static int _seq;

	public static void Reset()
	{
		Pending.Clear();
		_inFlight.Clear();
		_seq = 0;
	}

	public static bool IsInFlight(string tradeId)
	{
		return !string.IsNullOrEmpty(tradeId) && _inFlight.Contains(tradeId);
	}

	public static int IncomingCountForLocal()
	{
		string myTeam = Session.Local?.TeamId;
		if (string.IsNullOrEmpty(myTeam))
		{
			return 0;
		}
		return Pending.Count((TradeOffer t) => t.ToTeamId == myTeam);
	}

	public static bool Propose(string toTeamId, string givePlayerId, string wantPlayerId, int cashFromProposer)
	{
		if (!Session.Active || Session.Local == null)
		{
			return false;
		}
		string id = $"tr_{Session.Local.Slot}_{MpLog.Day}_{++_seq}";
		string data = string.Join("|", id, Session.Local.TeamId, toTeamId, givePlayerId, wantPlayerId, cashFromProposer.ToString(CultureInfo.InvariantCulture));
		return CommandBus.IssueOrdered("trade-propose", data, "Снимите готовность (F7), чтобы отправить предложение обмена.");
	}

	public static bool Accept(string tradeId)
	{
		if (string.IsNullOrEmpty(tradeId) || _inFlight.Contains(tradeId))
		{
			return false;
		}
		if (!CommandBus.IssueOrdered("trade-accept", tradeId, "Снимите готовность (F7), чтобы принять обмен."))
		{
			return false;
		}
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add(tradeId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	public static bool Decline(string tradeId)
	{
		if (string.IsNullOrEmpty(tradeId) || _inFlight.Contains(tradeId))
		{
			return false;
		}
		if (!CommandBus.IssueOrdered("trade-decline", tradeId, "Снимите готовность (F7), чтобы отклонить обмен."))
		{
			return false;
		}
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add(tradeId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	internal static void ApplyPropose(Command c, Human issuer)
	{
		string[] parts = (c.Data ?? "").Split('|');
		if (parts.Length < 6)
		{
			return;
		}
		if (!int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cash))
		{
			cash = 0;
		}
		TradeOffer offer = new TradeOffer
		{
			Id = parts[0],
			FromTeamId = parts[1],
			ToTeamId = parts[2],
			GivePlayerId = parts[3],
			WantPlayerId = parts[4],
			CashFromProposer = cash,
			Day = c.Day
		};
		Pending.RemoveAll((TradeOffer t) => t.Id == offer.Id);
		Pending.Add(offer);

		Human fromH = Session.OwnerOfTeam(offer.FromTeamId);
		Human toH = Session.OwnerOfTeam(offer.ToTeamId);
		string giveNick = PlayerNick(offer.GivePlayerId);
		string wantNick = PlayerNick(offer.WantPlayerId);
		string cashStr = FormatCash(offer.CashFromProposer, offer.FromTeamId, offer.ToTeamId);

		MpLog.Event("trade-propose", $"{offer.Id}: {offer.FromTeamId}({giveNick}) <-> {offer.ToTeamId}({wantNick}) cash={offer.CashFromProposer}");

		if (toH != null && fromH?.Team != null)
		{
			try
			{
				using (Context.Enter(toH))
				{
					DataEmail email = new DataEmail(EmailAuthorFactory.Create(fromH.Team), isIncoming: true)
					{
						Date = GlobalValues.CurrentDate,
						IsRead = false
					};
					email.WithSubject($"Предложение обмена: {giveNick} ↔ {wantNick}")
						.WithBodyBeforeContent(
							$"Менеджер {VrsCore.TeamName(offer.FromTeamId)} предлагает обмен игроками:\n\n" +
							$"• Вы получаете: {giveNick}\n" +
							$"• Вы отдаёте: {wantNick}\n" +
							(string.IsNullOrEmpty(cashStr) ? "" : $"• Доплата: {cashStr}\n") +
							"\nОткройте «Зона игроков → Обмен», чтобы принять или отклонить сделку.");
					DataEmails.Add(email);
				}
			}
			catch (Exception ex)
			{
				MpLog.Error("ManagerTrades.ApplyPropose email", ex);
			}
		}

		if (Session.Local != null)
		{
			if (Session.Local.TeamId == offer.FromTeamId)
			{
				MpGame.Notice($"Предложение обмена ({giveNick} ↔ {wantNick}) отправлено клубу {VrsCore.TeamName(offer.ToTeamId)}.");
			}
			else if (Session.Local.TeamId == offer.ToTeamId)
			{
				MpGame.Notice($"{VrsCore.TeamName(offer.FromTeamId)} предлагает обмен: {giveNick} ↔ {wantNick}! Откройте «Зона игроков → Обмен».");
			}
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyAccept(Command c, Human issuer)
	{
		string tradeId = c.Data ?? "";
		_inFlight.Remove(tradeId);
		TradeOffer offer = Pending.FirstOrDefault((TradeOffer t) => t.Id == tradeId);
		if (offer == null)
		{
			return;
		}
		Pending.Remove(offer);

		Human fromH = Session.OwnerOfTeam(offer.FromTeamId);
		Human toH = Session.OwnerOfTeam(offer.ToTeamId);
		DataPlayer giveP = DataBase<DataPlayers, DataPlayer>.Get(offer.GivePlayerId);
		DataPlayer wantP = DataBase<DataPlayers, DataPlayer>.Get(offer.WantPlayerId);
		if (fromH?.Team == null || toH?.Team == null || giveP == null || wantP == null)
		{
			MpLog.Event("trade-failed", tradeId + ": missing team or player");
			PlayerAreaPage.MarkDirty();
			return;
		}
		if (giveP.TeamId != fromH.TeamId || wantP.TeamId != toH.TeamId)
		{
			MpLog.Event("trade-failed", tradeId + ": player already moved");
			if (Session.Local == fromH || Session.Local == toH)
			{
				MpGame.Notice("Обмен отменён: один из игроков уже сменил клуб.");
			}
			PlayerAreaPage.MarkDirty();
			return;
		}

		int cash = offer.CashFromProposer;
		if (cash > 0)
		{
			BudgetLedger payer = Context.Club(fromH);
			if (payer != null && payer.TransferBudget < cash)
			{
				MpLog.Event("trade-failed", $"{tradeId}: {fromH.TeamId} budget {payer.TransferBudget} < {cash}");
				if (Session.Local == fromH || Session.Local == toH)
				{
					MpGame.Notice($"Обмен сорвался: у {VrsCore.TeamName(fromH.TeamId)} недостаточно трансферного бюджета (${cash:N0}).");
				}
				PlayerAreaPage.MarkDirty();
				return;
			}
		}
		else if (cash < 0)
		{
			int need = -cash;
			BudgetLedger payer = Context.Club(toH);
			if (payer != null && payer.TransferBudget < need)
			{
				MpLog.Event("trade-failed", $"{tradeId}: {toH.TeamId} budget {payer.TransferBudget} < {need}");
				if (Session.Local == fromH || Session.Local == toH)
				{
					MpGame.Notice($"Обмен сорвался: у {VrsCore.TeamName(toH.TeamId)} недостаточно трансферного бюджета (${need:N0}).");
				}
				PlayerAreaPage.MarkDirty();
				return;
			}
		}

		try
		{
			bool giveWasMain = fromH.Team.MainSquad != null && fromH.Team.MainSquad.Contains(giveP.Id);
			bool wantWasMain = toH.Team.MainSquad != null && toH.Team.MainSquad.Contains(wantP.Id);
			if (giveWasMain) fromH.Team.RemovePlayerFromMainSquad(giveP.Id);
			if (wantWasMain) toH.Team.RemovePlayerFromMainSquad(wantP.Id);

			fromH.Team.RemoveUser(giveP);
			toH.Team.RemoveUser(wantP);

			toH.Team.AddUser(giveP);
			fromH.Team.AddUser(wantP);

			if (wantWasMain) toH.Team.AddPlayerToMainSquad(giveP.Id);
			if (giveWasMain) fromH.Team.AddPlayerToMainSquad(wantP.Id);

			if (cash > 0)
			{
				using (Context.Enter(fromH))
				{
					FinancesEventEngine.Instance?.FinanceOperation(-cash, FinanceType.TRANSFER, $"Обмен: {giveP.Nick} ↔ {wantP.Nick} ({VrsCore.TeamName(toH.TeamId)})", Context.Club(fromH));
				}
				using (Context.Enter(toH))
				{
					FinancesEventEngine.Instance?.FinanceOperation(cash, FinanceType.TRANSFER, $"Обмен: {wantP.Nick} ↔ {giveP.Nick} ({VrsCore.TeamName(fromH.TeamId)})", Context.Club(toH));
				}
			}
			else if (cash < 0)
			{
				int amt = -cash;
				using (Context.Enter(toH))
				{
					FinancesEventEngine.Instance?.FinanceOperation(-amt, FinanceType.TRANSFER, $"Обмен: {wantP.Nick} ↔ {giveP.Nick} ({VrsCore.TeamName(fromH.TeamId)})", Context.Club(toH));
				}
				using (Context.Enter(fromH))
				{
					FinancesEventEngine.Instance?.FinanceOperation(amt, FinanceType.TRANSFER, $"Обмен: {giveP.Nick} ↔ {wantP.Nick} ({VrsCore.TeamName(toH.TeamId)})", Context.Club(fromH));
				}
			}

			MpLog.Event("trade-completed", $"{tradeId}: {fromH.TeamId}({giveP.Nick}) <-> {toH.TeamId}({wantP.Nick}) cash={cash}");
			MpGame.Notice($"Обмен завершён! {giveP.Nick} → {VrsCore.TeamName(toH.TeamId)}, {wantP.Nick} → {VrsCore.TeamName(fromH.TeamId)}.");
		}
		catch (Exception ex)
		{
			MpLog.Error("ManagerTrades.ApplyAccept swap", ex);
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyDecline(Command c, Human issuer)
	{
		string tradeId = c.Data ?? "";
		_inFlight.Remove(tradeId);
		TradeOffer offer = Pending.FirstOrDefault((TradeOffer t) => t.Id == tradeId);
		if (offer == null)
		{
			PlayerAreaPage.MarkDirty();
			return;
		}
		Pending.Remove(offer);
		MpLog.Event("trade-declined", $"{tradeId} by {issuer?.TeamId}");
		if (Session.Local != null && (Session.Local.TeamId == offer.FromTeamId || Session.Local.TeamId == offer.ToTeamId))
		{
			MpGame.Notice($"Предложение обмена ({PlayerNick(offer.GivePlayerId)} ↔ {PlayerNick(offer.WantPlayerId)}) отклонено.");
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static string PlayerNick(string id)
	{
		try
		{
			return DataBase<DataPlayers, DataPlayer>.Get(id)?.Nick ?? id ?? "?";
		}
		catch
		{
			return id ?? "?";
		}
	}

	internal static string FormatCash(int cashFromProposer, string fromTeamId, string toTeamId)
	{
		if (cashFromProposer == 0)
		{
			return "";
		}
		if (cashFromProposer > 0)
		{
			return $"{VrsCore.TeamName(fromTeamId)} доплачивает ${cashFromProposer:N0}";
		}
		return $"{VrsCore.TeamName(toTeamId)} доплачивает ${(-cashFromProposer):N0}";
	}
}
