using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace EM2026.Multiplayer;

internal static class CoopRivalry
{
	internal sealed class BetOffer
	{
		public string Id { get; set; }
		public string FromTeamId { get; set; }
		public string ToTeamId { get; set; }
		public string Kind { get; set; } // "derby" or "tour"
		public string TargetId { get; set; }
		public string TargetName { get; set; }
		public int Stake { get; set; }
		public long CreatedTicks { get; set; }
		public bool Accepted { get; set; }
		public bool Settled { get; set; }
		public string WinnerTeamId { get; set; }
		public string Summary { get; set; }
	}

	internal sealed class ScrimOffer
	{
		public string Id { get; set; }
		public string FromTeamId { get; set; }
		public string ToTeamId { get; set; }
		public long CreatedTicks { get; set; }
		public bool Is3D { get; set; }
		public int MapsCount { get; set; } = 3;
	}

	internal sealed class ScrimRecord
	{
		public long DateTicks { get; set; }
		public string TeamA { get; set; }
		public string TeamB { get; set; }
		public int ScoreA { get; set; }
		public int ScoreB { get; set; }
		public string Maps { get; set; }
		public string WinnerTeamId { get; set; }
		public string MvpNick { get; set; }
	}

	internal sealed class NapPact
	{
		public string TeamA { get; set; }
		public string TeamB { get; set; }
		public long UntilTicks { get; set; }
	}

	internal sealed class AchievementUnlock
	{
		public string Key { get; set; }
		public string TeamId { get; set; }
		public long DateTicks { get; set; }
		public string Detail { get; set; }
	}

	internal sealed class RivalrySave
	{
		public List<BetOffer> Bets { get; set; } = new List<BetOffer>();
		public List<ScrimOffer> ScrimOffers { get; set; } = new List<ScrimOffer>();
		public List<ScrimRecord> ScrimHistory { get; set; } = new List<ScrimRecord>();
		public Dictionary<string, long> LastScrimTicks { get; set; } = new Dictionary<string, long>(StringComparer.Ordinal);
		public List<NapPact> Pacts { get; set; } = new List<NapPact>();
		public Dictionary<string, List<string>> ProtectedTargets { get; set; } = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		public Dictionary<string, AchievementUnlock> Achievements { get; set; } = new Dictionary<string, AchievementUnlock>(StringComparer.Ordinal);
		public Dictionary<string, int> NotifiedTitles { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);
		public Dictionary<string, int> NotifiedVrsBand { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);
		public bool MilestonesSeeded { get; set; }
	}

	private static readonly string[] CsMaps = new string[7] { "Mirage", "Inferno", "Nuke", "Ancient", "Anubis", "Dust2", "Train" };

	internal static readonly List<BetOffer> Bets = new List<BetOffer>();
	internal static readonly List<ScrimOffer> ScrimOffers = new List<ScrimOffer>();
	internal static readonly List<ScrimRecord> ScrimHistory = new List<ScrimRecord>();
	internal static readonly Dictionary<string, long> LastScrimTicks = new Dictionary<string, long>(StringComparer.Ordinal);
	internal static readonly List<NapPact> Pacts = new List<NapPact>();
	internal static readonly Dictionary<string, List<string>> ProtectedTargets = new Dictionary<string, List<string>>(StringComparer.Ordinal);
	internal static readonly Dictionary<string, AchievementUnlock> Achievements = new Dictionary<string, AchievementUnlock>(StringComparer.Ordinal);
	private static readonly Dictionary<string, int> _notifiedTitles = new Dictionary<string, int>(StringComparer.Ordinal);
	private static readonly Dictionary<string, int> _notifiedVrsBand = new Dictionary<string, int>(StringComparer.Ordinal);
	private static readonly HashSet<string> _notifiedSharedTours = new HashSet<string>(StringComparer.Ordinal);
	private static bool _milestonesSeeded;

	private static readonly HashSet<string> _inFlight = new HashSet<string>(StringComparer.Ordinal);
	private static int _seq;

	public static void Reset()
	{
		Bets.Clear();
		ScrimOffers.Clear();
		ScrimHistory.Clear();
		LastScrimTicks.Clear();
		Pacts.Clear();
		ProtectedTargets.Clear();
		Achievements.Clear();
		_notifiedTitles.Clear();
		_notifiedVrsBand.Clear();
		_notifiedSharedTours.Clear();
		_milestonesSeeded = false;
		_inFlight.Clear();
		_seq = 0;
	}

	public static bool IsInFlight(string key) => !string.IsNullOrEmpty(key) && _inFlight.Contains(key);

	public static int IncomingCountForLocal()
	{
		string my = Session.Local?.TeamId;
		if (string.IsNullOrEmpty(my)) return 0;
		int bets = Bets.Count((BetOffer b) => !b.Accepted && !b.Settled && b.ToTeamId == my);
		int scrims = ScrimOffers.Count((ScrimOffer s) => s.ToTeamId == my);
		return bets + scrims;
	}

	public static string PairKey(string a, string b)
	{
		return string.CompareOrdinal(a ?? "", b ?? "") <= 0 ? $"{a}|{b}" : $"{b}|{a}";
	}

	// ==================== FEATURE #1: BETS ====================

	public static bool ProposeBet(string toTeamId, string kind, string targetId, string targetName, int stake)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(toTeamId) || stake <= 0) return false;
		string id = $"bet_{Session.Local.Slot}_{MpLog.Day}_{++_seq}";
		string safeName = (targetName ?? "").Replace('|', '/');
		string data = string.Join("|",
			id,
			Session.Local.TeamId,
			toTeamId,
			kind ?? "derby",
			targetId ?? "",
			safeName,
			stake.ToString(CultureInfo.InvariantCulture),
			GlobalValues.CurrentDate.Ticks.ToString(CultureInfo.InvariantCulture));
		return CommandBus.IssueOrdered("bet-propose", data, "Снимите готовность (F7), чтобы предложить пари.");
	}

	public static bool AcceptBet(string betId)
	{
		if (string.IsNullOrEmpty(betId) || _inFlight.Contains("bet:" + betId)) return false;
		if (!CommandBus.IssueOrdered("bet-accept", betId, "Снимите готовность (F7), чтобы принять пари.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("bet:" + betId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	public static bool DeclineBet(string betId)
	{
		if (string.IsNullOrEmpty(betId) || _inFlight.Contains("bet:" + betId)) return false;
		if (!CommandBus.IssueOrdered("bet-decline", betId, "Снимите готовность (F7), чтобы отклонить пари.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("bet:" + betId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	internal static void ApplyBetPropose(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 8) return;
		if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int stake) || stake <= 0) return;
		if (!long.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)) ticks = GlobalValues.CurrentDate.Ticks;

		BetOffer offer = new BetOffer
		{
			Id = p[0],
			FromTeamId = p[1],
			ToTeamId = p[2],
			Kind = p[3],
			TargetId = p[4],
			TargetName = p[5],
			Stake = stake,
			CreatedTicks = ticks,
			Accepted = false,
			Settled = false
		};
		Bets.RemoveAll((BetOffer b) => b.Id == offer.Id);
		Bets.Add(offer);

		string desc = BetSubject(offer);
		MpLog.Event("bet-propose", $"{offer.Id}: {offer.FromTeamId} vs {offer.ToTeamId} ({desc}) stake=${offer.Stake}");

		Human fromH = Session.OwnerOfTeam(offer.FromTeamId);
		Human toH = Session.OwnerOfTeam(offer.ToTeamId);
		if (toH != null && fromH?.Team != null)
		{
			SendMailSafe(toH, fromH.Team,
				$"Пари на ${offer.Stake:N0}: {desc}",
				$"Менеджер {VrsCore.TeamName(offer.FromTeamId)} вызывает вас на пари!\n\n" +
				$"• Условие: {desc}\n" +
				$"• Ставка: ${offer.Stake:N0} из трансферного бюджета\n\n" +
				"Откройте «Зона игроков → Соперничество», чтобы принять или отклонить пари.");
		}
		if (Session.Local != null)
		{
			if (Session.Local.TeamId == offer.FromTeamId)
				MpGame.Notice($"Пари на ${offer.Stake:N0} ({desc}) отправлено клубу {VrsCore.TeamName(offer.ToTeamId)}.");
			else if (Session.Local.TeamId == offer.ToTeamId)
				MpGame.Notice($"{VrsCore.TeamName(offer.FromTeamId)} предлагает пари на ${offer.Stake:N0} ({desc})! Откройте «Зона игроков → Соперничество».");
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyBetAccept(Command c, Human issuer)
	{
		string id = c.Data ?? "";
		_inFlight.Remove("bet:" + id);
		BetOffer b = Bets.FirstOrDefault((BetOffer x) => x.Id == id && !x.Accepted && !x.Settled);
		if (b == null) return;

		Human fromH = Session.OwnerOfTeam(b.FromTeamId);
		Human toH = Session.OwnerOfTeam(b.ToTeamId);
		if (fromH == null || toH == null) return;

		BudgetLedger lFrom = Context.Club(fromH);
		BudgetLedger lTo = Context.Club(toH);
		if ((lFrom != null && lFrom.TransferBudget < b.Stake) || (lTo != null && lTo.TransferBudget < b.Stake))
		{
			Bets.Remove(b);
			MpLog.Event("bet-failed", $"{id}: insufficient transfer budget for ${b.Stake}");
			if (Session.Local == fromH || Session.Local == toH)
				MpGame.Notice($"Пари отменено: у одного из клубов недостаточно трансферного бюджета (${b.Stake:N0}).");
			PlayerAreaPage.MarkDirty();
			return;
		}

		b.Accepted = true;
		MpLog.Event("bet-accepted", $"{id}: {b.FromTeamId} vs {b.ToTeamId} ${b.Stake}");
		if (Session.Local == fromH || Session.Local == toH)
			MpGame.Notice($"Пари принято! {VrsCore.TeamName(b.FromTeamId)} vs {VrsCore.TeamName(b.ToTeamId)} • ${b.Stake:N0} ({BetSubject(b)}).");
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyBetDecline(Command c, Human issuer)
	{
		string id = c.Data ?? "";
		_inFlight.Remove("bet:" + id);
		BetOffer b = Bets.FirstOrDefault((BetOffer x) => x.Id == id && !x.Settled);
		if (b == null) return;
		Bets.Remove(b);
		MpLog.Event("bet-declined", $"{id} by {issuer?.TeamId}");
		if (Session.Local != null && (Session.Local.TeamId == b.FromTeamId || Session.Local.TeamId == b.ToTeamId))
			MpGame.Notice($"Пари ({BetSubject(b)}, ${b.Stake:N0}) отменено.");
		PlayerAreaPage.MarkDirty();
	}

	internal static string BetSubject(BetOffer b)
	{
		if (b == null) return "";
		return b.Kind == "tour"
			? ("турнир " + (string.IsNullOrEmpty(b.TargetName) ? b.TargetId : b.TargetName))
			: "следующее очное дерби";
	}

	// ==================== FEATURE #3: SCRIMS (BO3) ====================

	public static int ScrimCooldownLeftDays(string teamA, string teamB)
	{
		if (string.IsNullOrEmpty(teamA) || string.IsNullOrEmpty(teamB)) return 0;
		string key = PairKey(teamA, teamB);
		if (!LastScrimTicks.TryGetValue(key, out long lastTicks) || lastTicks <= 0) return 0;
		DateTime last = new DateTime(lastTicks).Date;
		DateTime today = new DateTime(GlobalValues.CurrentDate.Ticks).Date;
		int passed = (int)(today - last).TotalDays;
		return Math.Max(0, 30 - passed);
	}

	public static bool ProposeScrim(string toTeamId)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(toTeamId)) return false;
		int cd = ScrimCooldownLeftDays(Session.Local.TeamId, toTeamId);
		if (cd > 0)
		{
			MpGame.Notice($"Спарринг с {VrsCore.TeamName(toTeamId)} доступен через {cd} дн.");
			return false;
		}
		string id = $"scr_{Session.Local.Slot}_{MpLog.Day}_{++_seq}";
		string data = string.Join("|", id, Session.Local.TeamId, toTeamId, GlobalValues.CurrentDate.Ticks.ToString(CultureInfo.InvariantCulture));
		return CommandBus.IssueOrdered("scrim-propose", data, "Снимите готовность (F7), чтобы вызвать на спарринг.");
	}

	public static bool AcceptScrim(string scrimId)
	{
		if (string.IsNullOrEmpty(scrimId) || _inFlight.Contains("scr:" + scrimId)) return false;
		if (!CommandBus.IssueOrdered("scrim-accept", scrimId, "Снимите готовность (F7), чтобы принять спарринг.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("scr:" + scrimId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	public static bool DeclineScrim(string scrimId)
	{
		if (string.IsNullOrEmpty(scrimId) || _inFlight.Contains("scr:" + scrimId)) return false;
		if (!CommandBus.IssueOrdered("scrim-decline", scrimId, "Снимите готовность (F7), чтобы отклонить спарринг.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("scr:" + scrimId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	internal static void ApplyScrimPropose(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 4) return;
		if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)) ticks = GlobalValues.CurrentDate.Ticks;
		ScrimOffer o = new ScrimOffer { Id = p[0], FromTeamId = p[1], ToTeamId = p[2], CreatedTicks = ticks };
		ScrimOffers.RemoveAll((ScrimOffer x) => x.Id == o.Id);
		ScrimOffers.Add(o);
		MpLog.Event("scrim-propose", $"{o.Id}: {o.FromTeamId} vs {o.ToTeamId}");

		Human fromH = Session.OwnerOfTeam(o.FromTeamId);
		Human toH = Session.OwnerOfTeam(o.ToTeamId);
		if (toH != null && fromH?.Team != null)
		{
			SendMailSafe(toH, fromH.Team,
				$"Вызов на спарринг (BO3) от {VrsCore.TeamName(o.FromTeamId)}",
				$"Клуб {VrsCore.TeamName(o.FromTeamId)} приглашает ваш состав на закрытый тренировочный матч (BO3).\n\n" +
				"• Без влияния на рейтинг VRS и турниры\n" +
				"• Оба состава получат прибавку к форме (+2 победителю, +1 проигравшему)\n\n" +
				"Примите вызов в «Зона игроков → Соперничество».");
		}
		if (Session.Local != null)
		{
			if (Session.Local.TeamId == o.FromTeamId)
				MpGame.Notice($"Приглашение на спарринг отправлено клубу {VrsCore.TeamName(o.ToTeamId)}.");
			else if (Session.Local.TeamId == o.ToTeamId)
				MpGame.Notice($"{VrsCore.TeamName(o.FromTeamId)} вызывает вас на спарринг (BO3)! Откройте «Зона игроков → Соперничество».");
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyScrimAccept(Command c, Human issuer)
	{
		string id = c.Data ?? "";
		_inFlight.Remove("scr:" + id);
		ScrimOffer o = ScrimOffers.FirstOrDefault((ScrimOffer x) => x.Id == id);
		if (o == null) return;
		ScrimOffers.Remove(o);

		Human hA = Session.OwnerOfTeam(o.FromTeamId);
		Human hB = Session.OwnerOfTeam(o.ToTeamId);
		if (hA?.Team == null || hB?.Team == null) return;

		// 100% deterministic local PRNG (never touches MyRandom or UnityEngine.Random!)
		uint seed = HashSeed(GlobalValues.WorldSeed, GlobalValues.CurrentDate.Ticks, o.Id, o.FromTeamId, o.ToTeamId);
		List<DataPlayer> squadA = SortedMainFive(hA.Team);
		List<DataPlayer> squadB = SortedMainFive(hB.Team);
		double powA = SquadPower(squadA);
		double powB = SquadPower(squadB);

		// Pick 3 unique maps deterministically
		List<string> pool = new List<string>(CsMaps);
		List<string> pickedMaps = new List<string>(3);
		for (int i = 0; i < 3; i++)
		{
			int idx = (int)(NextU32(ref seed) % (uint)pool.Count);
			pickedMaps.Add(pool[idx]);
			pool.RemoveAt(idx);
		}

		int winsA = 0;
		int winsB = 0;
		List<string> mapScores = new List<string>(3);
		for (int m = 0; m < 3 && winsA < 2 && winsB < 2; m++)
		{
			double diff = (powA - powB) * 0.14;
			double probA = Math.Max(0.20, Math.Min(0.80, 0.50 + diff));
			double roll = (NextU32(ref seed) % 10000u) / 10000.0;
			bool aWon = roll < probA;
			int loserRounds = (int)(NextU32(ref seed) % 12u); // 0..11
			int winR = 13;
			int loseR = Math.Max(4, loserRounds);
			if (loseR == 11 && (NextU32(ref seed) % 3u) == 0)
			{
				winR = 16;
				loseR = 14;
			}
			if (aWon)
			{
				winsA++;
				mapScores.Add($"{pickedMaps[m]} {winR}:{loseR}");
			}
			else
			{
				winsB++;
				mapScores.Add($"{pickedMaps[m]} {loseR}:{winR}");
			}
		}

		bool teamAWon = winsA > winsB;
		Human winner = teamAWon ? hA : hB;
		Human loser = teamAWon ? hB : hA;
		List<DataPlayer> winSquad = teamAWon ? squadA : squadB;
		List<DataPlayer> loseSquad = teamAWon ? squadB : squadA;

		// Deterministic small form boost for both starting fives
		foreach (DataPlayer pl in winSquad)
		{
			try { if (pl.Form < 100) pl.Form = Math.Min(100, pl.Form + 2); } catch { }
		}
		foreach (DataPlayer pl in loseSquad)
		{
			try { if (pl.Form < 100) pl.Form = Math.Min(100, pl.Form + 1); } catch { }
		}

		// Pick MVP deterministically from winning squad
		string mvpNick = "—";
		if (winSquad.Count > 0)
		{
			DataPlayer mvp = winSquad.OrderByDescending((DataPlayer pl) => pl.Rating + ((NextU32(ref seed) % 100u) / 50f)).ThenBy((DataPlayer pl) => pl.Id, StringComparer.Ordinal).First();
			mvpNick = mvp.Nick ?? mvp.Id;
		}

		string mapsText = string.Join(", ", mapScores);
		ScrimRecord rec = new ScrimRecord
		{
			DateTicks = GlobalValues.CurrentDate.Ticks,
			TeamA = o.FromTeamId,
			TeamB = o.ToTeamId,
			ScoreA = winsA,
			ScoreB = winsB,
			Maps = mapsText,
			WinnerTeamId = winner.TeamId,
			MvpNick = mvpNick
		};
		ScrimHistory.Insert(0, rec);
		if (ScrimHistory.Count > 40) ScrimHistory.RemoveRange(40, ScrimHistory.Count - 40);
		LastScrimTicks[PairKey(o.FromTeamId, o.ToTeamId)] = GlobalValues.CurrentDate.Ticks;

		string nameA = VrsCore.TeamName(o.FromTeamId);
		string nameB = VrsCore.TeamName(o.ToTeamId);
		string report = $"Спарринг завершён: {nameA} {winsA}:{winsB} {nameB}\n" +
			$"• Карты: {mapsText}\n" +
			$"• MVP матча: {mvpNick}\n" +
			$"• Бонус формы: +2 ({VrsCore.TeamName(winner.TeamId)}), +1 ({VrsCore.TeamName(loser.TeamId)})";

		SendMailSafe(hA, hB.Team, $"Итоги спарринга: {nameA} {winsA}:{winsB} {nameB}", report);
		SendMailSafe(hB, hA.Team, $"Итоги спарринга: {nameA} {winsA}:{winsB} {nameB}", report);

		MpLog.Event("scrim-done", $"{o.Id}: {o.FromTeamId} {winsA}:{winsB} {o.ToTeamId} ({mapsText}) MVP={mvpNick}");
		if (Session.Local == hA || Session.Local == hB)
			MpGame.Notice($"Спарринг: {nameA} {winsA}:{winsB} {nameB} ({mapsText}) • MVP: {mvpNick}!");
		PlayerAreaPage.MarkDirty();
	}

	public static bool ProposeScrim3D(string toTeamId, int mapsCount)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(toTeamId)) return false;
		if (CoopScrim3D.Active)
		{
			MpGame.Notice("3D-прак уже идёт!");
			return false;
		}
		int bo = (mapsCount == 1) ? 1 : 3;
		DataTeam myTeam = Session.Local.Team;
		DataTeam otherTeam = DataBase<DataTeams, DataTeam>.Get(toTeamId);
		if ((myTeam?.GetMainSquadPlayers()?.Count ?? 0) < 5 || (otherTeam?.GetMainSquadPlayers()?.Count ?? 0) < 5)
		{
			MpGame.Notice("Для 3D-прака у обеих команд должно быть минимум 5 игроков в основе.");
			return false;
		}
		string id = $"scr3d_{Session.Local.Slot}_{MpLog.Day}_{++_seq}";
		string data = string.Join("|",
			id,
			Session.Local.TeamId,
			toTeamId,
			GlobalValues.CurrentDate.Ticks.ToString(CultureInfo.InvariantCulture),
			bo.ToString(CultureInfo.InvariantCulture));
		return CommandBus.IssueOrdered("scrim3d-propose", data, "Снимите готовность (F7), чтобы вызвать друга на 3D-прак.");
	}

	public static bool AcceptScrim3D(string scrimId)
	{
		if (string.IsNullOrEmpty(scrimId) || _inFlight.Contains("scr:" + scrimId) || CoopScrim3D.Active) return false;
		if (!CommandBus.IssueOrdered("scrim3d-accept", scrimId, "Снимите готовность (F7), чтобы принять 3D-прак.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("scr:" + scrimId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	public static bool DeclineScrim3D(string scrimId)
	{
		if (string.IsNullOrEmpty(scrimId) || _inFlight.Contains("scr:" + scrimId)) return false;
		if (!CommandBus.IssueOrdered("scrim3d-decline", scrimId, "Снимите готовность (F7), чтобы отклонить приглашение.")) return false;
		if (CommandBus.HostOrders != null && CommandBus.HostOrders())
		{
			_inFlight.Add("scr:" + scrimId);
			PlayerAreaPage.MarkDirty();
		}
		return true;
	}

	internal static void ApplyScrim3DPropose(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 4) return;
		if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)) ticks = GlobalValues.CurrentDate.Ticks;
		int bo = 3;
		if (p.Length >= 5 && int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedBo) && parsedBo == 1) bo = 1;

		ScrimOffer o = new ScrimOffer
		{
			Id = p[0],
			FromTeamId = p[1],
			ToTeamId = p[2],
			CreatedTicks = ticks,
			Is3D = true,
			MapsCount = bo
		};
		ScrimOffers.RemoveAll((ScrimOffer x) => x.Id == o.Id);
		ScrimOffers.Add(o);
		MpLog.Event("scrim3d-propose", $"{o.Id}: {o.FromTeamId} vs {o.ToTeamId} BO{bo}");

		Human fromH = Session.OwnerOfTeam(o.FromTeamId);
		Human toH = Session.OwnerOfTeam(o.ToTeamId);
		if (toH != null && fromH?.Team != null)
		{
			SendMailSafe(toH, fromH.Team,
				$"Вызов на 3D-прак (BO{bo}) от {VrsCore.TeamName(o.FromTeamId)}",
				$"Клуб {VrsCore.TeamName(o.FromTeamId)} вызывает ваш состав на живой 3D-прак (BO{bo}) с ручным бан/пиком карт!\n\n" +
				"• Интерактивный бан/пик карт и выбор сторон между вами и другом\n" +
				"• Полная 3D-симуляция матча с выбором тактик и закупок на каждый раунд\n" +
				"• Без влияния на рейтинг VRS и турниры\n\n" +
				"Примите вызов в «Зона игроков → Клубы» или «Соперничество».");
		}
		if (Session.Local != null)
		{
			if (Session.Local.TeamId == o.FromTeamId)
				MpGame.Notice($"Вызов на 3D-прак (BO{bo}) отправлен клубу {VrsCore.TeamName(o.ToTeamId)}!");
			else if (Session.Local.TeamId == o.ToTeamId)
				MpGame.Notice($"{VrsCore.TeamName(o.FromTeamId)} вызывает вас на 3D-прак (BO{bo})! Откройте «Зона игроков» и нажмите «Принять 3D-прак»!");
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyScrim3DAccept(Command c, Human issuer)
	{
		string id = c.Data ?? "";
		_inFlight.Remove("scr:" + id);
		ScrimOffer o = ScrimOffers.FirstOrDefault((ScrimOffer x) => x.Id == id);
		if (o == null) return;
		ScrimOffers.Remove(o);

		Human hA = Session.OwnerOfTeam(o.FromTeamId);
		Human hB = Session.OwnerOfTeam(o.ToTeamId);
		if (hA?.Team == null || hB?.Team == null) return;

		uint uSeed = HashSeed(GlobalValues.WorldSeed, GlobalValues.CurrentDate.Ticks, o.Id, o.FromTeamId, o.ToTeamId);
		int seed = (int)(uSeed & 0x7FFFFFFFu);
		if (seed == 0) seed = 1337;

		MpLog.Event("scrim3d-accept", $"{o.Id}: {o.FromTeamId} vs {o.ToTeamId} BO{o.MapsCount} seed={seed}");
		CoopScrim3D.Begin(o.Id, o.FromTeamId, o.ToTeamId, o.MapsCount, seed);
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyScrim3DFinish(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 7) return;
		string id = p[0];
		string teamA = p[1];
		string teamB = p[2];
		int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int winsA);
		int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int winsB);
		string mapsText = p[5];
		string mvpNick = p[6];
		if (winsA + winsB <= 0) return;

		Human hA = Session.OwnerOfTeam(teamA);
		Human hB = Session.OwnerOfTeam(teamB);
		if (hA?.Team == null || hB?.Team == null) return;

		bool teamAWon = winsA >= winsB;
		Human winner = teamAWon ? hA : hB;
		Human loser = teamAWon ? hB : hA;

		// Apply +2/+1 form bonus only if off 14-day bonus cooldown (3D scrims themselves can be played anytime!)
		bool bonusGiven = false;
		string pk = PairKey(teamA, teamB);
		long todayTicks = GlobalValues.CurrentDate.Ticks;
		if (!LastScrimTicks.TryGetValue(pk, out long lastTicks) || (new DateTime(todayTicks).Date - new DateTime(lastTicks).Date).Days >= 14)
		{
			bonusGiven = true;
			LastScrimTicks[pk] = todayTicks;
			foreach (DataPlayer pl in SortedMainFive(winner.Team))
			{
				try { if (pl.Form < 100) pl.Form = Math.Min(100, pl.Form + 2); } catch { }
			}
			foreach (DataPlayer pl in SortedMainFive(loser.Team))
			{
				try { if (pl.Form < 100) pl.Form = Math.Min(100, pl.Form + 1); } catch { }
			}
		}

		ScrimRecord rec = new ScrimRecord
		{
			DateTicks = todayTicks,
			TeamA = teamA,
			TeamB = teamB,
			ScoreA = winsA,
			ScoreB = winsB,
			Maps = "[3D] " + mapsText,
			WinnerTeamId = winner.TeamId,
			MvpNick = mvpNick
		};
		ScrimHistory.Insert(0, rec);
		if (ScrimHistory.Count > 40) ScrimHistory.RemoveRange(40, ScrimHistory.Count - 40);

		string nameA = VrsCore.TeamName(teamA);
		string nameB = VrsCore.TeamName(teamB);
		string report = $"3D-прак завершён: {nameA} {winsA}:{winsB} {nameB}\n" +
			$"• Карты: {mapsText}\n" +
			$"• MVP матча: {mvpNick}\n" +
			(bonusGiven
				? $"• Бонус формы: +2 ({VrsCore.TeamName(winner.TeamId)}), +1 ({VrsCore.TeamName(loser.TeamId)})"
				: "• Тренировочная сессия (бонус формы на перезарядке 14 дн.)");

		SendMailSafe(hA, hB.Team, $"Итоги 3D-прака: {nameA} {winsA}:{winsB} {nameB}", report);
		SendMailSafe(hB, hA.Team, $"Итоги 3D-прака: {nameA} {winsA}:{winsB} {nameB}", report);

		MpLog.Event("scrim3d-finish", $"{id}: {teamA} {winsA}:{winsB} {teamB} ({mapsText}) MVP={mvpNick} bonus={bonusGiven}");
		if (Session.Local == hA || Session.Local == hB)
			MpGame.Notice($"Итоги 3D-прака: {nameA} {winsA}:{winsB} {nameB} ({mapsText}) • MVP: {mvpNick}!");
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyScrimDecline(Command c, Human issuer)
	{
		string id = c.Data ?? "";
		_inFlight.Remove("scr:" + id);
		ScrimOffer o = ScrimOffers.FirstOrDefault((ScrimOffer x) => x.Id == id);
		if (o == null) return;
		ScrimOffers.Remove(o);
		MpLog.Event("scrim-declined", $"{id} by {issuer?.TeamId}");
		if (Session.Local != null && (Session.Local.TeamId == o.FromTeamId || Session.Local.TeamId == o.ToTeamId))
			MpGame.Notice($"Приглашение на спарринг ({VrsCore.TeamName(o.FromTeamId)} vs {VrsCore.TeamName(o.ToTeamId)}) отклонено.");
		PlayerAreaPage.MarkDirty();
	}

	// ==================== FEATURE #4: NON-AGGRESSION PACT & PROTECTED TARGETS ====================

	public static bool SetNap(string otherTeamId, int days)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(otherTeamId) || days <= 0) return false;
		string data = string.Join("|", "nap", Session.Local.TeamId, otherTeamId, days.ToString(CultureInfo.InvariantCulture));
		return CommandBus.IssueOrdered("pact-set", data, "Снимите готовность (F7), чтобы заключить пакт.");
	}

	public static bool ClearNap(string otherTeamId)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(otherTeamId)) return false;
		string data = string.Join("|", "nap", Session.Local.TeamId, otherTeamId, "");
		return CommandBus.IssueOrdered("pact-clear", data, "Снимите готовность (F7), чтобы расторгнуть пакт.");
	}

	public static bool AddProtectedTarget(string playerId)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(playerId)) return false;
		string data = string.Join("|", "target", Session.Local.TeamId, "", playerId);
		return CommandBus.IssueOrdered("pact-set", data, "Снимите готовность (F7), чтобы отметить неприкосновенную цель.");
	}

	public static bool RemoveProtectedTarget(string playerId)
	{
		if (!Session.Active || Session.Local == null || string.IsNullOrEmpty(playerId)) return false;
		string data = string.Join("|", "target", Session.Local.TeamId, "", playerId);
		return CommandBus.IssueOrdered("pact-clear", data, "Снимите готовность (F7), чтобы снять метку с цели.");
	}

	internal static void ApplyPactSet(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 4) return;
		string kind = p[0];
		string teamA = p[1];
		string teamB = p[2];
		string val = p[3];

		if (kind == "nap")
		{
			if (!int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int days) || days <= 0) days = 30;
			DateTime until = new DateTime(GlobalValues.CurrentDate.Ticks).Date.AddDays(days);
			string pk = PairKey(teamA, teamB);
			Pacts.RemoveAll((NapPact x) => PairKey(x.TeamA, x.TeamB) == pk);
			Pacts.Add(new NapPact { TeamA = teamA, TeamB = teamB, UntilTicks = until.Ticks });
			MpLog.Event("pact-nap-set", $"{teamA} <-> {teamB} for {days}d (until {until:yyyy-MM-dd})");
			if (Session.Local != null && (Session.Local.TeamId == teamA || Session.Local.TeamId == teamB))
				MpGame.Notice($"Пакт о ненападении заключён между {VrsCore.TeamName(teamA)} и {VrsCore.TeamName(teamB)} на {days} дн.!");
		}
		else if (kind == "target" && !string.IsNullOrEmpty(val))
		{
			if (!ProtectedTargets.TryGetValue(teamA, out List<string> list))
			{
				list = (ProtectedTargets[teamA] = new List<string>());
			}
			if (!list.Contains(val))
			{
				if (list.Count >= 2) list.RemoveAt(0);
				list.Add(val);
			}
			string nick = ManagerTrades.PlayerNick(val);
			MpLog.Event("pact-target-set", $"{teamA} marked {val} ({nick})");
			if (Session.Local != null)
			{
				if (Session.Local.TeamId == teamA)
					MpGame.Notice($"Игрок {nick} отмечен как ваша неприкосновенная цель на рынке.");
				else
					MpGame.Notice($"{VrsCore.TeamName(teamA)} отметил игрока {nick} как свою приоритетную трансферную цель.");
			}
		}
		PlayerAreaPage.MarkDirty();
	}

	internal static void ApplyPactClear(Command c, Human issuer)
	{
		string[] p = (c.Data ?? "").Split('|');
		if (p.Length < 4) return;
		string kind = p[0];
		string teamA = p[1];
		string teamB = p[2];
		string val = p[3];

		if (kind == "nap")
		{
			string pk = PairKey(teamA, teamB);
			Pacts.RemoveAll((NapPact x) => PairKey(x.TeamA, x.TeamB) == pk);
			MpLog.Event("pact-nap-clear", $"{teamA} <-> {teamB}");
			if (Session.Local != null && (Session.Local.TeamId == teamA || Session.Local.TeamId == teamB))
				MpGame.Notice($"Пакт о ненападении между {VrsCore.TeamName(teamA)} и {VrsCore.TeamName(teamB)} расторгнут.");
		}
		else if (kind == "target" && !string.IsNullOrEmpty(val))
		{
			if (ProtectedTargets.TryGetValue(teamA, out List<string> list))
			{
				list.Remove(val);
			}
			MpLog.Event("pact-target-clear", $"{teamA} unmarked {val}");
		}
		PlayerAreaPage.MarkDirty();
	}

	public static int ActiveNapDaysLeft(string teamA, string teamB)
	{
		string pk = PairKey(teamA, teamB);
		long todayTicks = new DateTime(GlobalValues.CurrentDate.Ticks).Date.Ticks;
		NapPact pact = Pacts.FirstOrDefault((NapPact x) => PairKey(x.TeamA, x.TeamB) == pk && x.UntilTicks >= todayTicks);
		if (pact == null) return 0;
		return Math.Max(1, (int)(new DateTime(pact.UntilTicks).Date - new DateTime(todayTicks).Date).TotalDays);
	}

	public static string ProtectedByOtherTeam(string playerId, string myTeamId)
	{
		if (string.IsNullOrEmpty(playerId)) return null;
		foreach (KeyValuePair<string, List<string>> kv in ProtectedTargets)
		{
			if (kv.Key != myTeamId && kv.Value != null && kv.Value.Contains(playerId))
			{
				return kv.Key;
			}
		}
		return null;
	}

	public static void WarnOnOffer(Human bidder, DataUser target)
	{
		if (!Session.Active || bidder == null || target == null) return;
		try
		{
			string nick = target.TryCast<DataPlayer>()?.Nick ?? target.Nick ?? target.Id;
			// 1. Check protected transfer target of another manager
			string protectorTeam = ProtectedByOtherTeam(target.Id, bidder.TeamId);
			if (!string.IsNullOrEmpty(protectorTeam))
			{
				MpLog.Event("pact-target-warning", $"{bidder.TeamId} bid on {nick} protected by {protectorTeam}");
				if (Session.Local == bidder)
					MpGame.Notice($"Внимание: на игрока {nick} уже поставил метку {VrsCore.TeamName(protectorTeam)} (неприкосновенная цель)!");
				else if (Session.Local != null && Session.Local.TeamId == protectorTeam)
					MpGame.Notice($"Внимание: {VrsCore.TeamName(bidder.TeamId)} отправил предложение по вашей отмеченной цели {nick}!");
			}
			// 2. Check active Non-Aggression Pact if bidding on friend's player
			if (!string.IsNullOrEmpty(target.TeamId))
			{
				Human owner = Session.OwnerOfTeam(target.TeamId);
				if (owner != null && owner != bidder && ActiveNapDaysLeft(bidder.TeamId, owner.TeamId) > 0)
				{
					MpLog.Event("pact-nap-warning", $"{bidder.TeamId} bid on {owner.TeamId}'s {nick} during NAP");
					if (Session.Local == bidder || Session.Local == owner)
						MpGame.Notice($"Напоминание о пакте: действует пакт о ненападении между {VrsCore.TeamName(bidder.TeamId)} и {VrsCore.TeamName(owner.TeamId)} ({nick})!");
				}
			}
		}
		catch
		{
		}
	}

	// ==================== DETERMINISTIC DAILY TICK (BEFORE CHECKSUM!) ====================

	public static void TickDay()
	{
		if (!Session.Active) return;
		try
		{
			DateTime today = new DateTime(GlobalValues.CurrentDate.Ticks).Date;
			long todayTicks = today.Ticks;
			Pacts.RemoveAll((NapPact x) => x.UntilTicks < todayTicks);

			List<BetOffer> activeBets = Bets.Where((BetOffer b) => b.Accepted && !b.Settled).ToList();
			bool scanToday = !_milestonesSeeded || activeBets.Count > 0 || today.DayOfWeek == DayOfWeek.Monday || today.Day == 1;
			if (!scanToday)
			{
				return;
			}

			List<PlayerArea.Club> clubs = PlayerArea.Clubs();
			bool wasSeeded = _milestonesSeeded;
			UpdateAchievementsAndMilestones(clubs, todayTicks);
			NotifySharedTournaments(clubs, quiet: !wasSeeded);

			if (activeBets.Count == 0) return;

			foreach (BetOffer bet in activeBets)
			{
				if (bet.Kind == "derby")
				{
					DateTime since = new DateTime(bet.CreatedTicks).Date;
					List<PlayerArea.Clash> clashes = PlayerArea.Clashes(clubs, since);
					PlayerArea.Clash match = clashes
						.Where((PlayerArea.Clash cl) =>
							(cl.T1 == bet.FromTeamId && cl.T2 == bet.ToTeamId) ||
							(cl.T1 == bet.ToTeamId && cl.T2 == bet.FromTeamId))
						.OrderBy((PlayerArea.Clash cl) => cl.Date)
						.FirstOrDefault();
					if (match != null)
					{
						string winnerId = match.OneWon ? match.T1 : match.T2;
						string loserId = match.OneWon ? match.T2 : match.T1;
						string score = (match.S1 + match.S2 > 0) ? $"{match.S1}:{match.S2}" : "победа";
						SettleBet(bet, winnerId, loserId, $"{VrsCore.TeamName(winnerId)} выиграл дерби ({score})");
					}
				}
				else if (bet.Kind == "tour" && !string.IsNullOrEmpty(bet.TargetId))
				{
					TrySettleTournamentBet(bet);
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("CoopRivalry.TickDay", ex);
		}
	}

	private static void NotifySharedTournaments(List<PlayerArea.Club> clubs, bool quiet)
	{
		if (Session.Humans.Count < 2 || clubs == null || clubs.Count < 2)
		{
			return;
		}
		try
		{
			List<PlayerArea.Upcoming> upcoming = PlayerArea.Events(clubs);
			foreach (PlayerArea.Upcoming ev in upcoming)
			{
				if (ev == null || string.IsNullOrEmpty(ev.Id) || ev.Who.Count < 2)
				{
					continue;
				}
				if (_notifiedSharedTours.Add(ev.Id) && !quiet)
				{
					string whoText = string.Join(" и ", ev.Who.Select(((string Team, string Status) w) => VrsCore.TeamName(w.Team)));
					MpGame.Notice($"★ Общий турнир: {whoText} вместе на {ev.Name}! (см. «Зона игроков» -> «Клубы»)");
				}
			}
		}
		catch
		{
		}
	}

	private static void UpdateAchievementsAndMilestones(List<PlayerArea.Club> allClubs, long todayTicks)
	{
		if (allClubs == null || allClubs.Count == 0) return;
		List<PlayerArea.Club> mains = allClubs.Where((PlayerArea.Club c) => !c.IsAcademy).OrderBy((PlayerArea.Club c) => c.TeamId, StringComparer.Ordinal).ToList();
		if (mains.Count == 0) return;

		bool quiet = !_milestonesSeeded;

		void TryUnlock(string key, string title, string teamId, string detail)
		{
			if (Achievements.ContainsKey(key)) return;
			Achievements[key] = new AchievementUnlock
			{
				Key = key,
				TeamId = teamId,
				DateTicks = todayTicks,
				Detail = detail ?? ""
			};
			MpLog.Event("coop-achievement", $"{key}: {teamId} ({detail})");
			if (!quiet)
			{
				MpGame.Notice($"Достижение коопа: {VrsCore.TeamName(teamId)} первым открыл «{title}»!");
			}
		}

		// Feature #1 & #5: Trophies, VRS Milestones & Achievements
		foreach (PlayerArea.Club c in mains)
		{
			// 1. First trophy
			if (c.Titles > 0)
			{
				TryUnlock("first_trophy", "Первый трофей", c.TeamId, c.LastTitle ?? "Турнир");
				if (!string.IsNullOrEmpty(c.LastTitle) && c.LastTitle.IndexOf("Major", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					TryUnlock("major_winner", "Чемпион мейджора", c.TeamId, c.LastTitle);
				}
			}
			// 2. World #1 VRS
			if (c.Standing.Points > 0 && c.Standing.Place == 1)
			{
				TryUnlock("world_no1", "Топ-1 мира VRS", c.TeamId, $"{c.Standing.Points:N0} pts");
			}
			// 3. $1M prize money
			if (c.Prize >= 1000000L)
			{
				TryUnlock("millionaire", "Миллионер ($1M призовых)", c.TeamId, PageKit.Money(c.Prize));
			}

			// Feature #5: Friend big milestone notifications
			_notifiedTitles.TryGetValue(c.TeamId, out int prevTitles);
			if (c.Titles > prevTitles)
			{
				_notifiedTitles[c.TeamId] = c.Titles;
				if (!quiet && !c.Local)
				{
					string tName = string.IsNullOrEmpty(c.LastTitle) ? "турнир" : c.LastTitle;
					MpGame.Notice($"Трофей друга! {c.Name} выиграл {tName} (всего титулов: {c.Titles})!");
				}
			}
			else if (quiet)
			{
				_notifiedTitles[c.TeamId] = c.Titles;
			}

			int curBand = (c.Standing.Points > 0 && c.Standing.Place > 0)
				? (c.Standing.Place == 1 ? 2 : (c.Standing.Place <= 5 ? 1 : 0))
				: 0;
			_notifiedVrsBand.TryGetValue(c.TeamId, out int prevBand);
			if (curBand > prevBand)
			{
				_notifiedVrsBand[c.TeamId] = curBand;
				if (!quiet && !c.Local)
				{
					if (curBand == 2)
						MpGame.Notice($"Рекорд друга! {c.Name} вышел на #1 место мира в рейтинге VRS!");
					else if (curBand == 1)
						MpGame.Notice($"Прорыв друга! {c.Name} вошёл в Топ-5 мира VRS (#{c.Standing.Place})!");
				}
			}
			else if (quiet)
			{
				_notifiedVrsBand[c.TeamId] = curBand;
			}
		}

		// 4. Derby King (3+ H2H wins)
		if (!Achievements.ContainsKey("derby_king") && mains.Count >= 2)
		{
			List<PlayerArea.Clash> clashes = PlayerArea.Clashes(allClubs, DateTime.MinValue);
			foreach (PlayerArea.Club c in mains)
			{
				int w = clashes.Count((PlayerArea.Clash cl) => (cl.T1 == c.TeamId && cl.OneWon) || (cl.T2 == c.TeamId && !cl.OneWon));
				if (w >= 3)
				{
					TryUnlock("derby_king", "Король дерби (3+ побед)", c.TeamId, $"{w} побед в дерби");
					break;
				}
			}
		}

		// 5. Big Transfer ($500K+)
		if (!Achievements.ContainsKey("big_transfer"))
		{
			List<PlayerArea.Move> moves = PlayerArea.Moves(allClubs, DateTime.MinValue, 60);
			PlayerArea.Move big = moves.FirstOrDefault((PlayerArea.Move m) => m.Price >= 500000L && mains.Any((PlayerArea.Club c) => c.TeamId == m.To));
			if (big != null)
			{
				TryUnlock("big_transfer", "Громкий трансфер ($500K+)", big.To, $"{big.Nick} за {PageKit.Money(big.Price)}");
			}
		}

		_milestonesSeeded = true;
	}

	private static void TrySettleTournamentBet(BetOffer bet)
	{
		DataTournament tour = ChunkedStorage<DataTournaments, DataTournament>.Get(bet.TargetId);
		if (tour == null || tour.State != TournamentState.Finished) return;

		int placeA = int.MaxValue;
		int placeB = int.MaxValue;
		try
		{
			if (Iamgri.CoreType("PlayerStatsData")?.GetField("_info", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dict && dict.Contains(bet.TargetId))
			{
				object ev = dict[bet.TargetId];
				IDictionary places = VrsCore.Get<IDictionary>(ev, "Places");
				if (places != null)
				{
					if (places.Contains(bet.FromTeamId) && places[bet.FromTeamId] is int pa) placeA = pa;
					if (places.Contains(bet.ToTeamId) && places[bet.ToTeamId] is int pb) placeB = pb;
				}
			}
		}
		catch
		{
		}

		if (placeA == placeB)
		{
			bet.Settled = true;
			bet.WinnerTeamId = "";
			bet.Summary = $"Ничья на {bet.TargetName} (деньги остались при клубах)";
			MpLog.Event("bet-draw", $"{bet.Id}: draw on {bet.TargetId}");
			if (Session.Local != null && (Session.Local.TeamId == bet.FromTeamId || Session.Local.TeamId == bet.ToTeamId))
				MpGame.Notice($"Пари по турниру {bet.TargetName} завершилось вничью — деньги остались у клубов.");
			return;
		}
		string winnerId = (placeA < placeB) ? bet.FromTeamId : bet.ToTeamId;
		string loserId = (placeA < placeB) ? bet.ToTeamId : bet.FromTeamId;
		int wp = Math.Min(placeA, placeB);
		int lp = Math.Max(placeA, placeB);
		SettleBet(bet, winnerId, loserId, $"{VrsCore.TeamName(winnerId)} (#{wp}) выше {VrsCore.TeamName(loserId)} (#{lp}) на {bet.TargetName}");
	}

	private static void SettleBet(BetOffer bet, string winnerId, string loserId, string summary)
	{
		bet.Settled = true;
		bet.WinnerTeamId = winnerId;
		bet.Summary = summary;

		Human winH = Session.OwnerOfTeam(winnerId);
		Human loseH = Session.OwnerOfTeam(loserId);
		if (winH != null && loseH != null && bet.Stake > 0)
		{
			int payout = bet.Stake;
			BudgetLedger loseLedger = Context.Club(loseH);
			if (loseLedger != null && loseLedger.TransferBudget < payout)
			{
				payout = Math.Max(0, loseLedger.TransferBudget);
			}
			if (payout > 0)
			{
				try
				{
					using (Context.Enter(loseH))
					{
						FinancesEventEngine.Instance?.FinanceOperation(-payout, FinanceType.TRANSFER, $"Проигрыш пари ({BetSubject(bet)})", Context.Club(loseH));
					}
					using (Context.Enter(winH))
					{
						FinancesEventEngine.Instance?.FinanceOperation(payout, FinanceType.TRANSFER, $"Выигрыш пари ({BetSubject(bet)})", Context.Club(winH));
					}
				}
				catch (Exception ex)
				{
					MpLog.Error("CoopRivalry.SettleBet finance", ex);
				}
			}
			MpLog.Event("bet-settled", $"{bet.Id}: winner={winnerId} loser={loserId} payout=${payout} ({summary})");
			if (Session.Local == winH || Session.Local == loseH)
				MpGame.Notice($"Пари разыграно! {summary} • Выигрыш: ${payout:N0}!");
		}
		PlayerAreaPage.MarkDirty();
	}

	// ==================== PERSISTENCE (MP_rivalry.json) ====================

	public static void SaveTo(string folder)
	{
		try
		{
			if (string.IsNullOrEmpty(folder)) return;
			RivalrySave save = new RivalrySave
			{
				Bets = Bets.Take(50).ToList(),
				ScrimOffers = ScrimOffers.ToList(),
				ScrimHistory = ScrimHistory.Take(40).ToList(),
				LastScrimTicks = new Dictionary<string, long>(LastScrimTicks, StringComparer.Ordinal),
				Pacts = Pacts.ToList(),
				ProtectedTargets = ProtectedTargets.ToDictionary((KeyValuePair<string, List<string>> kv) => kv.Key, (KeyValuePair<string, List<string>> kv) => new List<string>(kv.Value), StringComparer.Ordinal),
				Achievements = new Dictionary<string, AchievementUnlock>(Achievements, StringComparer.Ordinal),
				NotifiedTitles = new Dictionary<string, int>(_notifiedTitles, StringComparer.Ordinal),
				NotifiedVrsBand = new Dictionary<string, int>(_notifiedVrsBand, StringComparer.Ordinal),
				MilestonesSeeded = _milestonesSeeded
			};
			File.WriteAllText(Path.Combine(folder, "MP_rivalry.json"), JsonSerializer.Serialize(save));
		}
		catch (Exception ex)
		{
			MpLog.Error("CoopRivalry.SaveTo", ex);
		}
	}

	public static void LoadFrom(string folder)
	{
		try
		{
			Reset();
			if (string.IsNullOrEmpty(folder)) return;
			string path = Path.Combine(folder, "MP_rivalry.json");
			if (!File.Exists(path)) return;
			RivalrySave save = JsonSerializer.Deserialize<RivalrySave>(File.ReadAllText(path));
			if (save == null) return;
			if (save.Bets != null) Bets.AddRange(save.Bets);
			if (save.ScrimOffers != null) ScrimOffers.AddRange(save.ScrimOffers);
			if (save.ScrimHistory != null) ScrimHistory.AddRange(save.ScrimHistory);
			if (save.LastScrimTicks != null)
			{
				foreach (KeyValuePair<string, long> kv in save.LastScrimTicks) LastScrimTicks[kv.Key] = kv.Value;
			}
			if (save.Pacts != null) Pacts.AddRange(save.Pacts);
			if (save.ProtectedTargets != null)
			{
				foreach (KeyValuePair<string, List<string>> kv in save.ProtectedTargets)
				{
					ProtectedTargets[kv.Key] = new List<string>(kv.Value ?? new List<string>());
				}
			}
			if (save.Achievements != null)
			{
				foreach (KeyValuePair<string, AchievementUnlock> kv in save.Achievements) Achievements[kv.Key] = kv.Value;
			}
			if (save.NotifiedTitles != null)
			{
				foreach (KeyValuePair<string, int> kv in save.NotifiedTitles) _notifiedTitles[kv.Key] = kv.Value;
			}
			if (save.NotifiedVrsBand != null)
			{
				foreach (KeyValuePair<string, int> kv in save.NotifiedVrsBand) _notifiedVrsBand[kv.Key] = kv.Value;
			}
			_milestonesSeeded = save.MilestonesSeeded;
			MpLog.Event("rivalry-loaded", $"bets={Bets.Count} scrims={ScrimHistory.Count} pacts={Pacts.Count} ach={Achievements.Count}");
		}
		catch (Exception ex)
		{
			MpLog.Error("CoopRivalry.LoadFrom", ex);
		}
	}

	// ==================== HELPERS ====================

	private static List<DataPlayer> SortedMainFive(DataTeam team)
	{
		List<DataPlayer> list = new List<DataPlayer>();
		try
		{
			Il2CppSystem.Collections.Generic.List<DataPlayer> main = team?.GetMainSquadPlayers();
			for (int i = 0; main != null && i < main.Count; i++)
			{
				if (main[i] != null) list.Add(main[i]);
			}
		}
		catch { }
		list.Sort((DataPlayer a, DataPlayer b) => string.CompareOrdinal(a.Id, b.Id));
		return list;
	}

	private static double SquadPower(List<DataPlayer> squad)
	{
		if (squad == null || squad.Count == 0) return 10.0;
		double sum = 0.0;
		foreach (DataPlayer p in squad)
		{
			double rating = p.Rating; // ~0..20
			double form = Math.Max(40, Math.Min(100, p.Form));
			sum += rating * (0.85 + 0.15 * (form / 100.0));
		}
		return sum / squad.Count;
	}

	private static uint HashSeed(int worldSeed, long ticks, string a, string b, string c)
	{
		uint h = 2166136261u;
		void Mix(uint v) { h = (h ^ v) * 16777619u; }
		Mix((uint)worldSeed);
		Mix((uint)(ticks & 0xFFFFFFFFL));
		Mix((uint)((ticks >> 32) & 0xFFFFFFFFL));
		foreach (string s in new[] { a ?? "", b ?? "", c ?? "" })
		{
			for (int i = 0; i < s.Length; i++) Mix(s[i]);
		}
		return h == 0 ? 1u : h;
	}

	private static uint NextU32(ref uint state)
	{
		uint x = state;
		x ^= x << 13;
		x ^= x >> 17;
		x ^= x << 5;
		state = x == 0 ? 1u : x;
		return state;
	}

	private static void SendMailSafe(Human recipient, DataTeam senderTeam, string subject, string body)
	{
		if (recipient == null || senderTeam == null) return;
		try
		{
			using (Context.Enter(recipient))
			{
				DataEmail email = new DataEmail(EmailAuthorFactory.Create(senderTeam), isIncoming: true)
				{
					Date = GlobalValues.CurrentDate,
					IsRead = false
				};
				email.WithSubject(subject).WithBodyBeforeContent(body);
				DataEmails.Add(email);
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("CoopRivalry.SendMailSafe", ex);
		}
	}
}
