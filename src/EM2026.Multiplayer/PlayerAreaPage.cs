using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace EM2026.Multiplayer;

internal static class PlayerAreaPage
{
	private static GameObject _root;

	private static Transform _content;

	private static int _tab;

	private static string _filter;

	private static int _sort = 6;

	private static bool _asc;

	private static bool _allTime;

	private static long _builtFor = -1L;

	private static bool _broken;

	// Feature #10: Friend roster quick inspector toggle
	private static string _inspectRosterTeamId;

	// Trade builder state
	private static string _tradeToTeam;
	private static string _tradeGiveId;
	private static string _tradeWantId;
	private static int _tradeCash;

	// Rivalry tab state (#1 Bets, #3 Scrims, #4 Pacts)
	private static string _rivToTeam;
	private static string _betKind = "derby"; // "derby" or "tour"
	private static string _betTourId;
	private static string _betTourName;
	private static int _betStake = 100000;

	internal static void MarkDirty()
	{
		_builtFor = -1L;
		if (IsOpen)
		{
			Redraw();
		}
	}

	private static readonly (string Text, float Width)[] PlayerCols = new(string, float)[12]
	{
		("ИГРОК", -1f),
		("КЛУБ", 180f),
		("РОЛЬ", 116f),
		("ВОЗР.", 50f),
		("ЗВЁЗДЫ", 62f),
		("КАРТЫ", 58f),
		("РЕЙТИНГ", 72f),
		("K/D", 58f),
		("ADR", 58f),
		("KAST", 64f),
		("HS%", 58f),
		("КОНТРАКТ", 116f)
	};

	internal static bool IsOpen => WindowHost.Showing(_root);

	private static long DayNo => GlobalValues.CurrentDate.Ticks / 864000000000L;

	internal static bool Takes(string window)
	{
		return window == "tactic";
	}

	internal static void Open()
	{
		if (!Session.Active)
		{
			return;
		}
		try
		{
			Transform host = WindowHost.Host;
			if (!(host == null))
			{
				if (_root == null)
				{
					Build(host);
				}
				if (WindowHost.Show(_root, SidebarSkin.Item("tactic")))
				{
					Refresh();
					MpLog.Event("player-area", "page opened");
				}
			}
		}
		catch (Exception ex)
		{
			Failed(ex);
		}
	}

	internal static void Step()
	{
		if (!IsOpen)
		{
			return;
		}
		try
		{
			if (!Lockstep.Simulating && DayNo != _builtFor)
			{
				Refresh();
			}
		}
		catch (Exception ex)
		{
			Failed(ex);
		}
	}

	private static void Failed(Exception ex)
	{
		if (!_broken)
		{
			_broken = true;
			MpLog.Error("Player area", ex);
		}
		else
		{
			MpLog.Info("Player area: " + ex.GetBaseException().Message);
		}
		WindowHost.Hide();
		MpGame.Notice("Не удалось открыть «Зону игроков» (подробности в BepInEx\\LogOutput.log).");
	}

	private static void Section(string name, Action draw)
	{
		try
		{
			draw();
		}
		catch (Exception ex)
		{
			MpLog.Error("Player area: " + name, ex);
			try
			{
				PageKit.Note(PageKit.Card(_content, name, null, -1f), "Не удалось отобразить этот блок (подробности в BepInEx\\LogOutput.log).", PageKit.Gold);
			}
			catch
			{
			}
		}
	}

	private static void Build(Transform host)
	{
		Transform transform = host.Find("EMPlayerArea");
		if (transform != null)
		{
			UnityEngine.Object.Destroy(transform.gameObject);
		}
		_root = MpUi.Child(host, "EMPlayerArea");
		MpUi.Fill(_root, 10f, 10f, 8f, 8f);
		_content = PageKit.ScrollPage(_root);
		_root.SetActive(value: false);
	}

	private static void Redraw()
	{
		try
		{
			Refresh();
		}
		catch (Exception ex)
		{
			Failed(ex);
		}
	}

	private static void Refresh()
	{
		_builtFor = DayNo;
		List<PlayerArea.Club> list = PlayerArea.Clubs();
		int num = list.Count((PlayerArea.Club c) => !c.IsAcademy);
		WindowHost.Title("Зона игроков", num.ToString(PageKit.Inv) + ((num == 1) ? " МЕНЕДЖЕР" : " МЕНЕДЖЕРА") + " • СОВМЕСТНАЯ КАРЬЕРА");
		MpUi.Clear(_content);

		int incomingTrades = ManagerTrades.IncomingCountForLocal();
		string tradeLabel = (incomingTrades > 0) ? $"Обмен ({incomingTrades})" : "Обмен";
		int incomingRiv = CoopRivalry.IncomingCountForLocal();
		string rivLabel = (incomingRiv > 0) ? $"Соперничество ({incomingRiv})" : "Соперничество";

		PageKit.Tabs(_content, new(string, bool, Action)[5]
		{
			("Клубы", _tab == 0, delegate { Pick(0); }),
			("Зал славы", _tab == 1, delegate { Pick(1); }),
			("Игроки", _tab == 2, delegate { Pick(2); }),
			(tradeLabel, _tab == 3, delegate { Pick(3); }),
			(rivLabel, _tab == 4, delegate { Pick(4); })
		});

		switch (_tab)
		{
		case 0:
			ClubsTab(list);
			break;
		case 1:
			HallOfFameTab(list);
			break;
		case 2:
			Section("Игроки", delegate { PlayersTab(list); });
			break;
		case 3:
			Section("Обмен игроками", delegate { TradesTab(list); });
			break;
		case 4:
			Section("Соперничество", delegate { RivalryTab(list); });
			break;
		}
	}

	private static void Pick(int tab)
	{
		if (_tab != tab)
		{
			_tab = tab;
			Redraw();
		}
	}

	// ==================== TAB 0: CLUBS, 1v1 COMPARISON, ROSTER INSPECTOR, EVENTS, TRANSFERS ====================

	private static void ClubsTab(List<PlayerArea.Club> clubs)
	{
		DateTime today = PlayerArea.Today;
		List<PlayerArea.Club> mains = clubs.Where((PlayerArea.Club c) => !c.IsAcademy).ToList();
		Dictionary<string, PlayerArea.TransferBalance> balances = PlayerArea.TransferBalances(clubs);
		List<PlayerArea.Upcoming> upcoming = PlayerArea.Events(clubs);
		List<PlayerArea.Move> moves = PlayerArea.Moves(clubs, today.AddDays(-365.0), 40);
		List<CompetingOffers.BiddingWar> wars = CompetingOffers.ActiveWars();

		Section("Сводка коопа", delegate { CoopSummaryStrip(wars, upcoming); });
		List<CoopRivalry.ScrimOffer> incomingScrims = Session.Local == null
			? new List<CoopRivalry.ScrimOffer>()
			: CoopRivalry.ScrimOffers.Where((CoopRivalry.ScrimOffer x) => x.ToTeamId == Session.Local.TeamId).ToList();
		if (incomingScrims.Count > 0)
		{
			Section("Входящие вызовы на прак", delegate { IncomingScrimBannerCard(incomingScrims); });
		}
		if (wars.Count > 0)
		{
			Section("Активная борьба за игроков", delegate { ActiveBiddingWarsCard(wars); });
		}
		Section("Таблица лидеров", delegate { Leaderboard(clubs); });
		Section("Общие и ближайшие турниры", delegate { Events(clubs, upcoming); });

		if (mains.Count >= 2)
		{
			Section("Сравнение клубов (1 на 1)", delegate { ClubVsClub(clubs, mains, balances, upcoming); });
			Section("Пятёрка против Пятёрки (по ролям)", delegate { FiveVsFiveRoles(clubs, mains); });
		}

		Section("Трансферы", delegate { Moves(clubs, moves.Take(30).ToList()); });
	}

	private static void CoopSummaryStrip(List<CompetingOffers.BiddingWar> wars, List<PlayerArea.Upcoming> upcoming)
	{
		int sharedTours = upcoming.Count((PlayerArea.Upcoming e) => e.Who.Count >= 2);
		int activeBets = CoopRivalry.Bets.Count((CoopRivalry.BetOffer b) => b.Accepted && !b.Settled);
		int activePacts = CoopRivalry.Pacts.Count;
		int unlockedAch = CoopRivalry.Achievements.Count;
		Transform card = PageKit.Card(_content, "Обзор коопа", "быстрый статус всех совместных механик", -1f);
		GameObject row = PageKit.Row(card, 44f, line: false);
		PageKit.Cell(row, wars.Count > 0 ? $"[!] Борьба за игроков: {wars.Count}" : "Борьба за игроков: нет", -1f, 15f, bold: wars.Count > 0, wars.Count > 0 ? PageKit.Gold : PageKit.Dim);
		PageKit.Cell(row, sharedTours > 0 ? $"★ Общих турниров: {sharedTours}" : "★ Общих турниров: 0", -1f, 15f, bold: sharedTours > 0, sharedTours > 0 ? PageKit.Gold : PageKit.Soft);
		PageKit.Cell(row, $"Споры / Пакты: {activeBets} / {activePacts}", -1f, 15f, bold: activeBets > 0 || activePacts > 0, PageKit.Soft);
		PageKit.Cell(row, $"Достижения: {unlockedAch} / 8", 170f, 15f, bold: unlockedAch > 0, unlockedAch > 0 ? PageKit.Good : PageKit.Soft);
		PageKit.Btn(row, "Зал славы →", 128f, delegate { Pick(1); }, accent: false);
		PageKit.Btn(row, "Соперничество →", 154f, delegate { Pick(4); }, accent: false);
	}

	private static void IncomingScrimBannerCard(List<CoopRivalry.ScrimOffer> offers)
	{
		Transform card = PageKit.Card(_content, "[!] Входящий вызов на прак", "примите вызов, чтобы начать бан/пик карт и 3D-симуляцию вдвоём", -1f);
		foreach (CoopRivalry.ScrimOffer s in offers)
		{
			string sid = s.Id;
			bool is3d = s.Is3D;
			int bo = (s.MapsCount == 1) ? 1 : 3;
			bool busy = CoopRivalry.IsInFlight("scr:" + sid);
			GameObject r = PageKit.Row(card, 48f);
			string msg = is3d
				? $"{VrsCore.TeamName(s.FromTeamId)} вызывает вас на живой 3D-прак (BO{bo}, бан/пик + 3D)!"
				: $"{VrsCore.TeamName(s.FromTeamId)} вызывает ваш состав на быстрый спарринг BO3!";
			PageKit.Cell(r, msg, -1f, 15f, bold: true, PageKit.Gold);
			PageKit.Btn(r, busy ? "Загрузка..." : (is3d ? $"Принять 3D (BO{bo})" : "Принять BO3"), 176f, busy ? null : (Action)delegate
			{
				if (is3d) CoopRivalry.AcceptScrim3D(sid);
				else CoopRivalry.AcceptScrim(sid);
			}, accent: !busy);
			PageKit.Btn(r, "Отклонить", 116f, busy ? null : (Action)delegate
			{
				if (is3d) CoopRivalry.DeclineScrim3D(sid);
				else CoopRivalry.DeclineScrim(sid);
			});
		}
	}

	private static void ActiveBiddingWarsCard(List<CompetingOffers.BiddingWar> wars)
	{
		Transform card = PageKit.Card(_content, "[!] Активная борьба за игроков", $"{wars.Count} игрок(а) с конкурирующими ставками менеджеров", -1f);
		PageKit.Head(card, ("ИГРОК", 170f), ("ТЕКУЩИЙ КЛУБ", 170f), ("СТАВКИ МЕНЕДЖЕРОВ", -1f), ("ЛИДЕР", 160f));
		foreach (CompetingOffers.BiddingWar w in wars)
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, w.Nick ?? "?", 170f, 15f, bold: true, PageKit.Gold);
			PageKit.Cell(row, w.CurrentClub ?? "—", 170f, 14f, bold: false, PageKit.Soft);
			string bidsText = string.Join("   vs   ", w.Bids.Select(((string TeamId, int Fee, int Salary, bool IsLoan) b) =>
			{
				string amt = b.Fee > 0 ? PageKit.Money(b.Fee) : (b.Salary > 0 ? (PageKit.Money(b.Salary) + "/м") : "контракт");
				return $"{VrsCore.TeamName(b.TeamId)}: {amt}" + (b.IsLoan ? " (аренда)" : "");
			}));
			PageKit.Cell(row, bidsText, -1f, 14f, bold: false, PageKit.Text);
			string leader = w.Bids.Count > 0 ? ("★ " + VrsCore.TeamName(w.Bids[0].TeamId)) : "—";
			PageKit.Cell(row, leader, 160f, 14f, bold: true, PageKit.Good);
		}
	}

	// ==================== TAB 1: HALL OF FAME, TOP-10 PLAYERS, YEARLY CHAMPIONS, FULL DERBY ARCHIVE ====================

	private static void HallOfFameTab(List<PlayerArea.Club> clubs)
	{
		DateTime today = PlayerArea.Today;
		List<PlayerArea.Club> mains = clubs.Where((PlayerArea.Club c) => !c.IsAcademy).ToList();
		List<PlayerArea.Clash> allClashes = (mains.Count >= 2) ? PlayerArea.Clashes(clubs, DateTime.MinValue) : new List<PlayerArea.Clash>();
		List<PlayerArea.Move> moves = PlayerArea.Moves(clubs, DateTime.MinValue, 200);
		Dictionary<string, PlayerArea.TransferBalance> balances = PlayerArea.TransferBalances(clubs);
		List<PlayerArea.PlayerRow> allPlayers = PlayerArea.Players(clubs, today.AddDays(-365.0));

		Section("Зал славы коопа", delegate { HallOfFame(clubs, mains, allClashes, moves, balances, allPlayers); });
		Section("Доска достижений коопа", delegate { AchievementsBoard(); });
		Section("Топ-10 игроков коопа", delegate { TopCoopPlayers(allPlayers); });
		Section("Итоги по годам", delegate { YearlyChampionsCard(mains); });

		if (mains.Count >= 2)
		{
			Section("Подробная история всех дерби", delegate
			{
				HeadToHead(_content, mains, allClashes);
				FullDerbyArchive(_content, clubs, allClashes);
			});
		}
	}

	private static void HallOfFame(
		List<PlayerArea.Club> allClubs,
		List<PlayerArea.Club> mains,
		List<PlayerArea.Clash> clashes,
		List<PlayerArea.Move> moves,
		Dictionary<string, PlayerArea.TransferBalance> balances,
		List<PlayerArea.PlayerRow> allPlayers)
	{
		if (mains.Count == 0) return;

		Transform card = PageKit.Card(_content, "Зал славы коопа", "рекорды и соперничество менеджеров за всю карьеру", -1f);
		PageKit.Head(card, ("НОМИНАЦИЯ", 240f), ("ЛИДЕР / РЕКОРД", -1f), ("ПОКАЗАТЕЛЬ", 220f));

		// 1. Most Titles
		PlayerArea.Club topTitles = mains.OrderByDescending((PlayerArea.Club c) => c.Titles).ThenByDescending((PlayerArea.Club c) => c.Prize).FirstOrDefault();
		if (topTitles != null)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Лидер по титулам", 240f, 15f, bold: true, PageKit.Gold);
			string who = topTitles.Titles > 0
				? (topTitles.Name + (string.IsNullOrEmpty(topTitles.Manager) ? "" : (" (" + topTitles.Manager + ")")) + (string.IsNullOrEmpty(topTitles.LastTitle) ? "" : (" • " + topTitles.LastTitle)))
				: "Пока без трофеев";
			PageKit.Cell(row, who, -1f, 15f, bold: topTitles.Titles > 0, topTitles.Titles > 0 ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, topTitles.Titles > 0 ? ($"{topTitles.Titles} тит.") : "—", 220f, 16f, bold: true, topTitles.Titles > 0 ? PageKit.Gold : PageKit.Dim);
		}

		// 2. Most Prize Money
		PlayerArea.Club topPrize = mains.OrderByDescending((PlayerArea.Club c) => c.Prize).FirstOrDefault();
		if (topPrize != null)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Лидер по призовым (год)", 240f, 15f, bold: true, PageKit.Soft);
			string who = topPrize.Prize > 0
				? (topPrize.Name + (string.IsNullOrEmpty(topPrize.Manager) ? "" : (" (" + topPrize.Manager + ")")))
				: "Пока без призовых";
			PageKit.Cell(row, who, -1f, 15f, bold: topPrize.Prize > 0, topPrize.Prize > 0 ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, topPrize.Prize > 0 ? PageKit.Money(topPrize.Prize) : "—", 220f, 16f, bold: true, topPrize.Prize > 0 ? PageKit.Good : PageKit.Dim);
		}

		// 3. Best H2H derby leader
		if (mains.Count >= 2)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Король очных встреч (H2H)", 240f, 15f, bold: true, PageKit.Soft);
			if (clashes.Count == 0)
			{
				PageKit.Cell(row, "Клубы менеджеров ещё не встречались друг с другом", -1f, 15f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "0 : 0", 220f, 15f, bold: false, PageKit.Dim);
			}
			else
			{
				PlayerArea.Club bestH2H = null;
				int bestW = -1;
				int bestL = 0;
				foreach (PlayerArea.Club c in mains)
				{
					int w = clashes.Count((PlayerArea.Clash cl) => (cl.T1 == c.TeamId && cl.OneWon) || (cl.T2 == c.TeamId && !cl.OneWon));
					int l = clashes.Count((PlayerArea.Clash cl) => (cl.T1 == c.TeamId && !cl.OneWon) || (cl.T2 == c.TeamId && cl.OneWon));
					if (w > bestW || (w == bestW && l < bestL))
					{
						bestH2H = c;
						bestW = w;
						bestL = l;
					}
				}
				PageKit.Cell(row, bestH2H.Name + (string.IsNullOrEmpty(bestH2H.Manager) ? "" : (" (" + bestH2H.Manager + ")")), -1f, 15f, bold: true, PageKit.Text);
				PageKit.Cell(row, $"{bestW}W – {bestL}L", 220f, 16f, bold: true, bestW >= bestL ? PageKit.Good : PageKit.Soft);
			}
		}

		// 4. Most Expensive Transfer
		PlayerArea.Move topMove = moves.Where((PlayerArea.Move m) => m.Price > 0).OrderByDescending((PlayerArea.Move m) => m.Price).FirstOrDefault();
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Самый дорогой трансфер", 240f, 15f, bold: true, PageKit.Soft);
			if (topMove == null)
			{
				PageKit.Cell(row, "Платных трансферов пока не было", -1f, 15f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "—", 220f, 15f, bold: false, PageKit.Dim);
			}
			else
			{
				string fromName = string.IsNullOrEmpty(topMove.From) ? "св. агент" : VrsCore.TeamName(topMove.From);
				string toName = string.IsNullOrEmpty(topMove.To) ? "св. агент" : VrsCore.TeamName(topMove.To);
				PageKit.Cell(row, $"{topMove.Nick}  ({fromName} → {toName})", -1f, 15f, bold: true, PageKit.Text);
				PageKit.Cell(row, PageKit.Money(topMove.Price), 220f, 16f, bold: true, PageKit.Gold);
			}
		}

		// 5. Strongest Starting Five
		PlayerArea.Club topSquad = mains.OrderByDescending((PlayerArea.Club c) => c.FiveStars).FirstOrDefault();
		if (topSquad != null && topSquad.FiveStars > 0f)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Сильнейшая пятёрка", 240f, 15f, bold: true, PageKit.Soft);
			PageKit.Cell(row, topSquad.Name + (string.IsNullOrEmpty(topSquad.Manager) ? "" : (" (" + topSquad.Manager + ")")), -1f, 15f, bold: true, PageKit.Text);
			PageKit.Cell(row, topSquad.FiveStars.ToString("0.00", PageKit.Inv) + " ★", 220f, 16f, bold: true, PageKit.Text);
		}

		// 6. Top-rated Player across all managers' rosters
		PlayerArea.PlayerRow mvp = allPlayers.Where((PlayerArea.PlayerRow p) => p.Maps >= 5).OrderByDescending((PlayerArea.PlayerRow p) => p.Rating).FirstOrDefault()
			?? allPlayers.OrderByDescending((PlayerArea.PlayerRow p) => p.Stars).FirstOrDefault();
		if (mvp != null)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Звезда коопа (игрок)", 240f, 15f, bold: true, PageKit.Soft);
			PageKit.Cell(row, $"{mvp.Nick}  ({mvp.ClubName})", -1f, 15f, bold: true, PageKit.Text);
			string val = mvp.Maps >= 5
				? $"{mvp.Rating.ToString("0.00", PageKit.Inv)} rtg ({mvp.Maps} карт)"
				: (mvp.Stars.ToString("0.0", PageKit.Inv) + " ★");
			PageKit.Cell(row, val, 220f, 16f, bold: true, PageKit.Good);
		}

		// 7. Transfer Balance (ALWAYS VISIBLE!)
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, "Трансферный баланс", 240f, 15f, bold: true, PageKit.Soft);
			PlayerArea.TransferBalance bestBal = balances?.Values.OrderByDescending((PlayerArea.TransferBalance b) => b.Net).FirstOrDefault();
			if (bestBal != null && (bestBal.Spent > 0 || bestBal.Earned > 0))
			{
				PageKit.Cell(row, $"{VrsCore.TeamName(bestBal.TeamId)}  (куплено {PageKit.Money(bestBal.Spent)} / продано {PageKit.Money(bestBal.Earned)})", -1f, 15f, bold: false, PageKit.Text);
				string netTxt = (bestBal.Net >= 0 ? "+" : "-") + PageKit.Money(Math.Abs(bestBal.Net));
				PageKit.Cell(row, netTxt, 220f, 16f, bold: true, bestBal.Net >= 0 ? PageKit.Good : PageKit.Bad);
			}
			else
			{
				PageKit.Cell(row, "Платных покупок и продаж пока не было", -1f, 15f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "$0", 220f, 15f, bold: false, PageKit.Dim);
			}
		}
	}

	// ==================== FEATURE #1: CO-OP ACHIEVEMENTS BOARD ====================

	private static void AchievementsBoard()
	{
		var defs = new (string Key, string Title, string Cond)[]
		{
			("first_trophy", "Первый трофей", "Выиграть любой турнир"),
			("major_winner", "Чемпион мейджора", "Выиграть Major-турнир"),
			("world_no1", "Топ-1 мира VRS", "Занять #1 место в мировом рейтинге VRS"),
			("millionaire", "Миллионер ($1M+)", "Набрать $1,000,000+ призовых за год"),
			("derby_king", "Король дерби", "Одержать 3+ побед в очных встречах (H2H)"),
			("big_transfer", "Громкий трансфер", "Подписать игрока за $500,000+")
		};
		int unlocked = defs.Count(d => CoopRivalry.Achievements.ContainsKey(d.Key));
		Transform card = PageKit.Card(_content, "Доска достижений коопа", $"открыто {unlocked} из {defs.Length} • кто первый выполнил в этой карьере", -1f);
		PageKit.Head(card, ("СТАТУС", 118f), ("ДОСТИЖЕНИЕ", 240f), ("КТО ОТКРЫЛ / УСЛОВИЕ", -1f), ("ДАТА", 114f));
		foreach (var d in defs)
		{
			GameObject row = PageKit.Row(card, 38f);
			if (CoopRivalry.Achievements.TryGetValue(d.Key, out CoopRivalry.AchievementUnlock u) && u != null)
			{
				PageKit.Pill(row, "ОТКРЫТО", 118f, PageKit.PillGood);
				PageKit.Cell(row, d.Title, 240f, 15f, bold: true, PageKit.Gold);
				string det = string.IsNullOrEmpty(u.Detail) ? "" : ("  •  " + u.Detail);
				PageKit.Cell(row, "★ " + VrsCore.TeamName(u.TeamId) + det, -1f, 15f, bold: true, PageKit.Text);
				PageKit.Cell(row, u.DateTicks > 0 ? new DateTime(u.DateTicks).ToString("d MMM yy", PageKit.Inv) : "—", 114f, 14f, bold: false, PageKit.Soft);
			}
			else
			{
				PageKit.Pill(row, "ЗАКРЫТО", 118f, PageKit.PillMid);
				PageKit.Cell(row, d.Title, 240f, 15f, bold: false, PageKit.Soft);
				PageKit.Cell(row, d.Cond, -1f, 14f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "—", 114f, 14f, bold: false, PageKit.Dim);
			}
		}
	}

	// ==================== FEATURE #7: TOP-10 CO-OP PLAYERS ====================

	private static void TopCoopPlayers(List<PlayerArea.PlayerRow> allPlayers)
	{
		Transform card = PageKit.Card(_content, "Топ-10 игроков коопа", "лучшие игроки среди всех клубов менеджеров (рейтинг HLTV / звёзды)", -1f);
		if (allPlayers == null || allPlayers.Count == 0)
		{
			PageKit.Note(card, "Игроки пока не загружены.", PageKit.Dim);
			return;
		}
		List<PlayerArea.PlayerRow> top10 = allPlayers
			.Where((PlayerArea.PlayerRow p) => !p.Academy)
			.OrderByDescending((PlayerArea.PlayerRow p) => p.Maps >= 5 ? 1 : 0)
			.ThenByDescending((PlayerArea.PlayerRow p) => p.Maps >= 5 ? p.Rating : p.Stars)
			.ThenByDescending((PlayerArea.PlayerRow p) => p.Stars)
			.Take(10)
			.ToList();

		PageKit.Head(card, ("#", 34f), ("ИГРОК", -1f), ("КЛУБ", 180f), ("РОЛЬ", 112f), ("ЗВЁЗДЫ", 72f), ("ПОТЕНЦ.", 76f), ("HLTV", 76f), ("ЗАРПЛАТА", 104f), ("КОНТРАКТ", 112f));
		for (int i = 0; i < top10.Count; i++)
		{
			PlayerArea.PlayerRow p = top10[i];
			GameObject row = PageKit.Row(card, 38f);
			PageKit.Cell(row, (i + 1).ToString(PageKit.Inv), 34f, 16f, bold: true, i == 0 ? PageKit.Gold : (i < 3 ? PageKit.Good : PageKit.Soft));
			PageKit.Cell(row, p.Nick ?? "?", -1f, 15f, bold: true, i == 0 ? PageKit.Gold : PageKit.Text);
			PageKit.Cell(row, p.ClubName ?? "", 180f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, string.IsNullOrEmpty(p.Role) ? "—" : p.Role, 112f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, p.Stars.ToString("0.0", PageKit.Inv) + " ★", 72f, 15f, bold: true, PageKit.Text);
			PageKit.Cell(row, p.PotentialStars > 0f ? (p.PotentialStars.ToString("0.0", PageKit.Inv) + " ★") : "—", 76f, 14f, bold: false, p.PotentialStars > p.Stars + 0.3f ? PageKit.Good : PageKit.Dim);
			bool hasMaps = p.Maps > 0;
			PageKit.Cell(row, hasMaps ? p.Rating.ToString("0.00", PageKit.Inv) : "—", 76f, 15f, hasMaps, !hasMaps ? PageKit.Dim : (p.Rating >= 1.12f ? PageKit.Good : (p.Rating < 0.95f ? PageKit.Bad : PageKit.Text)));
			PageKit.Cell(row, p.Salary > 0 ? (PageKit.Money(p.Salary) + "/м") : "—", 104f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, p.ContractEnd.Year > 1900 ? PageKit.Day(p.ContractEnd) : "—", 112f, 14f, bold: false, PageKit.Soft);
		}
	}

	private static void YearlyChampionsCard(List<PlayerArea.Club> mains)
	{
		List<PlayerArea.YearChampion> years = PlayerArea.YearlyChampions(mains);
		Transform yCard = PageKit.Card(_content, "Итоги по годам", "лучший клуб среди менеджеров в каждом календарном году", -1f);
		if (years.Count == 0)
		{
			PageKit.Note(yCard, $"В {PlayerArea.Today.Year} году ещё нет завершённых турниров с участием ваших клубов — итоги года появятся после первого финала.", PageKit.Dim);
			return;
		}
		PageKit.Head(yCard, ("ГОД", 90f), ("ЧЕМПИОН ГОДА", -1f), ("ТИТУЛЫ", 110f), ("ПРИЗОВЫЕ", 160f));
		foreach (PlayerArea.YearChampion y in years)
		{
			GameObject yRow = PageKit.Row(yCard, 38f);
			PageKit.Cell(yRow, y.Year.ToString(PageKit.Inv), 90f, 16f, bold: true, PageKit.Gold);
			PlayerArea.Club mc = mains.FirstOrDefault((PlayerArea.Club c) => c.TeamId == y.TeamId);
			string label = VrsCore.TeamName(y.TeamId) + ((mc != null && !string.IsNullOrEmpty(mc.Manager)) ? ("  (" + mc.Manager + ")") : "");
			PageKit.Cell(yRow, label, -1f, 15f, bold: true, PageKit.Text);
			PageKit.Cell(yRow, y.Titles > 0 ? $"{y.Titles} тит." : "—", 110f, 15f, bold: y.Titles > 0, y.Titles > 0 ? PageKit.Gold : PageKit.Dim);
			PageKit.Cell(yRow, y.Prize > 0 ? PageKit.Money(y.Prize) : "—", 160f, 15f, bold: false, y.Prize > 0 ? PageKit.Good : PageKit.Dim);
		}
	}

	// ==================== CLUB VS CLUB (1v1) + FEATURE #10: FRIEND ROSTER & CONTRACTS ====================

	private static void ClubVsClub(List<PlayerArea.Club> allClubs, List<PlayerArea.Club> mains, Dictionary<string, PlayerArea.TransferBalance> balances, List<PlayerArea.Upcoming> upcoming)
	{
		if (mains.Count < 2) return;

		PlayerArea.Club a = mains.FirstOrDefault((PlayerArea.Club c) => c.Local) ?? mains[0];
		PlayerArea.Club b = mains.FirstOrDefault((PlayerArea.Club c) => c != a) ?? mains[1];

		Transform card = PageKit.Card(_content, $"Сравнение клубов: {a.Name} vs {b.Name}", "прямое сравнение показателей двух клубов", -1f);
		PageKit.Head(card, ("ПОКАЗАТЕЛЬ", 240f), (a.Name.ToUpperInvariant(), -1f), (b.Name.ToUpperInvariant(), -1f));

		void CompareRow(string metric, string va, string vb, int winner)
		{
			GameObject r = PageKit.Row(card, 36f);
			PageKit.Cell(r, metric, 240f, 14f, bold: true, PageKit.Soft);
			PageKit.Cell(r, va, -1f, 15f, bold: winner == 1, winner == 1 ? PageKit.Good : PageKit.Text);
			PageKit.Cell(r, vb, -1f, 15f, bold: winner == 2, winner == 2 ? PageKit.Good : PageKit.Text);
		}

		CompareRow("Рейтинг VRS",
			a.Standing.Points > 0 ? $"{a.Standing.Points:N0} pts (#{a.Standing.Place})" : "—",
			b.Standing.Points > 0 ? $"{b.Standing.Points:N0} pts (#{b.Standing.Place})" : "—",
			a.Standing.Points > b.Standing.Points ? 1 : (b.Standing.Points > a.Standing.Points ? 2 : 0));

		CompareRow("Сила пятёрки",
			a.FiveStars > 0f ? a.FiveStars.ToString("0.00", PageKit.Inv) + " ★" : "—",
			b.FiveStars > 0f ? b.FiveStars.ToString("0.00", PageKit.Inv) + " ★" : "—",
			a.FiveStars > b.FiveStars + 0.01f ? 1 : (b.FiveStars > a.FiveStars + 0.01f ? 2 : 0));

		float ageA = PlayerArea.AverageAge(a.TeamId);
		float ageB = PlayerArea.AverageAge(b.TeamId);
		CompareRow("Средний возраст",
			ageA > 0f ? ageA.ToString("0.1", PageKit.Inv) + " лет" : "—",
			ageB > 0f ? ageB.ToString("0.1", PageKit.Inv) + " лет" : "—",
			0);

		Human hA = Session.OwnerOfTeam(a.TeamId);
		Human hB = Session.OwnerOfTeam(b.TeamId);
		long budA = hA != null ? (Context.Club(hA)?.TransferBudget ?? 0) : 0;
		long budB = hB != null ? (Context.Club(hB)?.TransferBudget ?? 0) : 0;
		CompareRow("Трансферный бюджет",
			PageKit.Money(budA),
			PageKit.Money(budB),
			budA > budB ? 1 : (budB > budA ? 2 : 0));

		double wrA = (a.Wins + a.Losses > 0) ? (100.0 * a.Wins / (a.Wins + a.Losses)) : 0.0;
		double wrB = (b.Wins + b.Losses > 0) ? (100.0 * b.Wins / (b.Wins + b.Losses)) : 0.0;
		CompareRow("Винрейт за год",
			(a.Wins + a.Losses > 0) ? $"{wrA:0}% ({a.Wins}W–{a.Losses}L)" : "—",
			(b.Wins + b.Losses > 0) ? $"{wrB:0}% ({b.Wins}W–{b.Losses}L)" : "—",
			wrA > wrB + 0.5 ? 1 : (wrB > wrA + 0.5 ? 2 : 0));

		CompareRow("Титулы / Призовые",
			$"{a.Titles} тит. • {(a.Prize > 0 ? PageKit.Money(a.Prize) : "$0")}",
			$"{b.Titles} тит. • {(b.Prize > 0 ? PageKit.Money(b.Prize) : "$0")}",
			a.Titles != b.Titles ? (a.Titles > b.Titles ? 1 : 2) : (a.Prize > b.Prize ? 1 : (b.Prize > a.Prize ? 2 : 0)));

		balances.TryGetValue(a.TeamId, out PlayerArea.TransferBalance ba);
		balances.TryGetValue(b.TeamId, out PlayerArea.TransferBalance bb);
		long netA = ba?.Net ?? 0;
		long netB = bb?.Net ?? 0;
		CompareRow("Трансферный баланс",
			(ba != null && (ba.Spent > 0 || ba.Earned > 0)) ? $"{(netA >= 0 ? "+" : "-")}{PageKit.Money(Math.Abs(netA))} (куплено {PageKit.Money(ba.Spent)})" : "$0",
			(bb != null && (bb.Spent > 0 || bb.Earned > 0)) ? $"{(netB >= 0 ? "+" : "-")}{PageKit.Money(Math.Abs(netB))} (куплено {PageKit.Money(bb.Spent)})" : "$0",
			netA > netB ? 1 : (netB > netA ? 2 : 0));

		// Feature #9: 14-day schedule load comparison
		var schA = PlayerArea.EventsInNextDays(upcoming, a.TeamId, 14);
		var schB = PlayerArea.EventsInNextDays(upcoming, b.TeamId, 14);
		string sA = schA.Count > 0 ? $"{schA.Count} турн. ({Short(schA.Nearest)})" : "свободно (0 турн.)";
		string sB = schB.Count > 0 ? $"{schB.Count} турн. ({Short(schB.Nearest)})" : "свободно (0 турн.)";
		CompareRow("График на 14 дней", sA, sB, 0);

		// Feature #10: One-click friend roster & contracts button right inside ClubVsClub!
		GameObject btnRow = PageKit.Row(card, 48f, line: false);
		PageKit.Cell(btnRow, "Быстрый просмотр состава, зарплат и истекающих контрактов:", -1f, 14f, bold: false, PageKit.Soft);
		foreach (PlayerArea.Club other in mains.Where((PlayerArea.Club c) => !c.Local))
		{
			string tid = other.TeamId;
			bool showing = _inspectRosterTeamId == tid;
			PageKit.Btn(btnRow, showing ? $"Скрыть состав {Short(other.Name)}" : $"Состав и контракты {Short(other.Name)}", 260f, delegate
			{
				_inspectRosterTeamId = (_inspectRosterTeamId == tid) ? null : tid;
				Redraw();
			}, accent: !showing);
		}

		if (!string.IsNullOrEmpty(_inspectRosterTeamId))
		{
			PlayerArea.Club targetClub = mains.FirstOrDefault((PlayerArea.Club c) => c.TeamId == _inspectRosterTeamId);
			if (targetClub != null)
			{
				FriendRosterSnapshot(allClubs, targetClub);
			}
		}
	}

	// ==================== FEATURE #4: 5v5 ROLE-BY-ROLE COMPARISON ====================

	private static void FiveVsFiveRoles(List<PlayerArea.Club> allClubs, List<PlayerArea.Club> mains)
	{
		if (mains.Count < 2) return;
		PlayerArea.Club a = mains.FirstOrDefault((PlayerArea.Club c) => c.Local) ?? mains[0];
		PlayerArea.Club b = mains.FirstOrDefault((PlayerArea.Club c) => c != a) ?? mains[1];

		List<PlayerArea.PlayerRow> allP = PlayerArea.Players(new List<PlayerArea.Club> { a, b }, PlayerArea.Today.AddDays(-365.0));
		List<PlayerArea.PlayerRow> fiveA = BuildRoleSlots(allP.Where((PlayerArea.PlayerRow p) => p.Club == a.TeamId && p.IsMain).ToList());
		List<PlayerArea.PlayerRow> fiveB = BuildRoleSlots(allP.Where((PlayerArea.PlayerRow p) => p.Club == b.TeamId && p.IsMain).ToList());

		string[] labels = new string[5] { "AWPer", "IGL / Капитан", "Рифлер #1", "Рифлер #2", "Рифлер #3" };
		Transform card = PageKit.Card(_content, $"Пятёрка против Пятёрки (по ролям): {a.Name} vs {b.Name}", "прямое сравнение основных пятёрок по позициям", -1f);
		PageKit.Head(card, ("ПОЗИЦИЯ", 150f), (a.Name.ToUpperInvariant(), -1f), ("VS", 44f), (b.Name.ToUpperInvariant(), -1f));

		for (int i = 0; i < 5; i++)
		{
			PlayerArea.PlayerRow pa = i < fiveA.Count ? fiveA[i] : null;
			PlayerArea.PlayerRow pb = i < fiveB.Count ? fiveB[i] : null;
			int win = 0;
			if (pa != null && pb != null)
			{
				if (pa.Stars > pb.Stars + 0.05f) win = 1;
				else if (pb.Stars > pa.Stars + 0.05f) win = 2;
			}
			else if (pa != null) win = 1;
			else if (pb != null) win = 2;

			GameObject r = PageKit.Row(card, 38f);
			PageKit.Cell(r, labels[i], 150f, 14f, bold: true, PageKit.Gold);
			PageKit.Cell(r, FormatRolePlayer(pa), -1f, 14f, bold: win == 1, win == 1 ? PageKit.Good : PageKit.Text);
			PageKit.Cell(r, "vs", 44f, 13f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
			PageKit.Cell(r, FormatRolePlayer(pb), -1f, 14f, bold: win == 2, win == 2 ? PageKit.Good : PageKit.Text);
		}
	}

	private static List<PlayerArea.PlayerRow> BuildRoleSlots(List<PlayerArea.PlayerRow> main)
	{
		List<PlayerArea.PlayerRow> pool = new List<PlayerArea.PlayerRow>(main ?? Enumerable.Empty<PlayerArea.PlayerRow>());
		PlayerArea.PlayerRow[] slots = new PlayerArea.PlayerRow[5];

		PlayerArea.PlayerRow awp = pool.Where((PlayerArea.PlayerRow p) => (p.Role ?? "").IndexOf("AWP", StringComparison.OrdinalIgnoreCase) >= 0)
			.OrderByDescending((PlayerArea.PlayerRow p) => p.Stars).FirstOrDefault();
		if (awp != null) { slots[0] = awp; pool.Remove(awp); }

		PlayerArea.PlayerRow igl = pool.Where((PlayerArea.PlayerRow p) => (p.Role ?? "").IndexOf("IGL", StringComparison.OrdinalIgnoreCase) >= 0)
			.OrderByDescending((PlayerArea.PlayerRow p) => p.Stars).FirstOrDefault();
		if (igl != null) { slots[1] = igl; pool.Remove(igl); }

		pool.Sort((PlayerArea.PlayerRow x, PlayerArea.PlayerRow y) => y.Stars.CompareTo(x.Stars));
		int pi = 0;
		for (int i = 0; i < 5 && pi < pool.Count; i++)
		{
			if (slots[i] == null) slots[i] = pool[pi++];
		}
		return slots.ToList();
	}

	private static string FormatRolePlayer(PlayerArea.PlayerRow p)
	{
		if (p == null) return "—";
		string hltv = p.Maps > 0 ? $" • {p.Rating.ToString("0.00", PageKit.Inv)} rtg" : "";
		return $"{p.Nick}  ({p.Stars.ToString("0.0", PageKit.Inv)}★ • {p.Age}л{hltv})";
	}

	private static void FriendRosterSnapshot(List<PlayerArea.Club> allClubs, PlayerArea.Club friendClub)
	{
		List<PlayerArea.Club> subset = allClubs.Where((PlayerArea.Club c) => c.TeamId == friendClub.TeamId || c.ParentId == friendClub.TeamId).ToList();
		List<PlayerArea.PlayerRow> roster = PlayerArea.Players(subset, PlayerArea.Today.AddDays(-365.0))
			.OrderBy((PlayerArea.PlayerRow p) => p.Academy ? 2 : (p.IsMain ? 0 : 1))
			.ThenByDescending((PlayerArea.PlayerRow p) => p.Stars)
			.ToList();

		long totalWages = roster.Sum((PlayerArea.PlayerRow p) => (long)p.Salary);
		Transform card = PageKit.Card(_content, $"Состав и контракты: {friendClub.Name}", $"{roster.Count} игроков • зарплатная ведомость {PageKit.Money(totalWages)}/мес", -1f);
		PageKit.Head(card, ("СТАТУС", 104f), ("ИГРОК", -1f), ("РОЛЬ", 116f), ("ВОЗР.", 52f), ("ЗВЁЗДЫ", 70f), ("ПОТЕНЦ.", 74f), ("ФОРМА", 68f), ("ЗАРПЛАТА", 104f), ("КОНТРАКТ ДО", 122f));

		DateTime warn6m = PlayerArea.Today.AddMonths(6);
		DateTime warn3m = PlayerArea.Today.AddMonths(3);
		foreach (PlayerArea.PlayerRow p in roster)
		{
			GameObject row = PageKit.Row(card, 38f);
			if (p.Academy)
				PageKit.Pill(row, "АКАДЕМИЯ", 104f, PageKit.PillMid);
			else if (p.IsMain)
				PageKit.Pill(row, "ОСНОВА", 104f, PageKit.PillGood);
			else
				PageKit.Pill(row, "СКАМЕЙКА", 104f, PageKit.PillMid);

			PageKit.Cell(row, p.Nick ?? "?", -1f, 15f, bold: p.IsMain, PageKit.Text);
			PageKit.Cell(row, string.IsNullOrEmpty(p.Role) ? "—" : p.Role, 116f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, p.Age > 0 ? p.Age.ToString(PageKit.Inv) : "—", 52f, 14f, bold: false, PageKit.Text);
			PageKit.Cell(row, p.Stars.ToString("0.0", PageKit.Inv) + " ★", 70f, 15f, bold: true, PageKit.Text);
			PageKit.Cell(row, p.PotentialStars > 0f ? (p.PotentialStars.ToString("0.0", PageKit.Inv) + " ★") : "—", 74f, 14f, bold: false, p.PotentialStars > p.Stars + 0.3f ? PageKit.Good : PageKit.Dim);
			PageKit.Cell(row, p.Form > 0 ? (p.Form.ToString(PageKit.Inv) + "%") : "—", 68f, 14f, bold: false, p.Form >= 85 ? PageKit.Good : (p.Form < 60 ? PageKit.Bad : PageKit.Text));
			PageKit.Cell(row, p.Salary > 0 ? (PageKit.Money(p.Salary) + "/м") : "—", 104f, 14f, bold: false, PageKit.Soft);

			bool hasEnd = p.ContractEnd.Year > 1900;
			uint cCol = !hasEnd ? PageKit.Dim : (p.ContractEnd <= warn3m ? PageKit.Bad : (p.ContractEnd <= warn6m ? PageKit.Gold : PageKit.Soft));
			PageKit.Cell(row, hasEnd ? PageKit.Day(p.ContractEnd) : "—", 122f, 14f, bold: hasEnd && p.ContractEnd <= warn3m, cCol);
		}
	}

	// ==================== TAB 3: TRADES ====================

	private static void TradesTab(List<PlayerArea.Club> clubs)
	{
		Human local = Session.Local;
		if (local == null) return;

		List<Human> others = Session.Humans.Where((Human h) => h != local).ToList();
		if (others.Count == 0)
		{
			Transform emptyCard = PageKit.Card(_content, "Обмен игроками", "прямые обмены 1-на-1 между менеджерами", -1f);
			PageKit.Note(emptyCard, "В этой сессии пока только один менеджер. Когда подключится друг, здесь можно будет предлагать прямые обмены игроками (+ доплата).", PageKit.Soft);
			return;
		}

		List<CompetingOffers.BiddingWar> wars = CompetingOffers.ActiveWars();
		if (wars.Count > 0)
		{
			ActiveBiddingWarsCard(wars);
		}

		List<ManagerTrades.TradeOffer> incoming = ManagerTrades.Pending.Where((ManagerTrades.TradeOffer t) => t.ToTeamId == local.TeamId).ToList();
		List<ManagerTrades.TradeOffer> outgoing = ManagerTrades.Pending.Where((ManagerTrades.TradeOffer t) => t.FromTeamId == local.TeamId).ToList();

		if (incoming.Count > 0)
		{
			Transform inCard = PageKit.Card(_content, "Входящие предложения обмена", "нажмите «Принять», чтобы мгновенно обменяться игроками", -1f);
			foreach (ManagerTrades.TradeOffer t in incoming)
			{
				string tid = t.Id;
				bool busy = ManagerTrades.IsInFlight(tid);
				string cash = ManagerTrades.FormatCash(t.CashFromProposer, t.FromTeamId, t.ToTeamId);
				string desc = $"{VrsCore.TeamName(t.FromTeamId)} отдаёт {ManagerTrades.PlayerNick(t.GivePlayerId)} за вашего {ManagerTrades.PlayerNick(t.WantPlayerId)}" + (string.IsNullOrEmpty(cash) ? "" : ("  •  " + cash));
				GameObject row = PageKit.Row(inCard, 48f);
				PageKit.Cell(row, desc, -1f, 15f, bold: true, PageKit.Gold);
				PageKit.Btn(row, busy ? "Отправка..." : "Принять", 124f, busy ? null : (Action)delegate { ManagerTrades.Accept(tid); }, accent: !busy);
				PageKit.Btn(row, "Отклонить", 120f, busy ? null : (Action)delegate { ManagerTrades.Decline(tid); }, accent: false);
			}
		}

		if (outgoing.Count > 0)
		{
			Transform outCard = PageKit.Card(_content, "Ваши отправленные обмены", "ожидают ответа друга", -1f);
			foreach (ManagerTrades.TradeOffer t in outgoing)
			{
				string tid = t.Id;
				bool busy = ManagerTrades.IsInFlight(tid);
				string cash = ManagerTrades.FormatCash(t.CashFromProposer, t.FromTeamId, t.ToTeamId);
				string desc = $"Вы отдаёте {ManagerTrades.PlayerNick(t.GivePlayerId)} → {VrsCore.TeamName(t.ToTeamId)} за {ManagerTrades.PlayerNick(t.WantPlayerId)}" + (string.IsNullOrEmpty(cash) ? "" : ("  •  " + cash));
				GameObject row = PageKit.Row(outCard, 44f);
				PageKit.Cell(row, desc, -1f, 15f, bold: false, PageKit.Soft);
				PageKit.Btn(row, busy ? "Отмена..." : "Отменить", 120f, busy ? null : (Action)delegate { ManagerTrades.Decline(tid); }, accent: false);
			}
		}

		if (string.IsNullOrEmpty(_tradeToTeam) || !others.Any((Human h) => h.TeamId == _tradeToTeam))
		{
			_tradeToTeam = others[0].TeamId;
			_tradeWantId = null;
		}
		Human target = others.First((Human h) => h.TeamId == _tradeToTeam);

		Transform buildCard = PageKit.Card(_content, "Предложить обмен игроками", "выберите игрока своего клуба, игрока друга и (при желании) доплату", -1f);

		if (others.Count > 1)
		{
			List<(string, bool, Action)> clubTabs = new List<(string, bool, Action)>();
			foreach (Human h in others)
			{
				string tid = h.TeamId;
				clubTabs.Add((VrsCore.TeamName(tid), _tradeToTeam == tid, delegate
				{
					_tradeToTeam = tid;
					_tradeWantId = null;
					Redraw();
				}));
			}
			PageKit.Tabs(buildCard, clubTabs, "Клуб-партнёр по обмену");
		}

		List<DataPlayer> myPlayers = TeamPlayers(local.Team);
		List<DataPlayer> theirPlayers = TeamPlayers(target.Team);
		if (string.IsNullOrEmpty(_tradeGiveId) || !myPlayers.Any((DataPlayer p) => p.Id == _tradeGiveId))
			_tradeGiveId = myPlayers.FirstOrDefault()?.Id;
		if (string.IsNullOrEmpty(_tradeWantId) || !theirPlayers.Any((DataPlayer p) => p.Id == _tradeWantId))
			_tradeWantId = theirPlayers.FirstOrDefault()?.Id;

		PageKit.Note(buildCard, "1. Вы отдаёте (" + VrsCore.TeamName(local.TeamId) + "):", PageKit.Soft);
		List<(string, bool, Action)> giveTabs = new List<(string, bool, Action)>();
		foreach (DataPlayer p in myPlayers)
		{
			string pid = p.Id;
			giveTabs.Add(($"{p.Nick} ({(p.Rating / 4f):0.0}★)", _tradeGiveId == pid, delegate { _tradeGiveId = pid; Redraw(); }));
		}
		if (giveTabs.Count > 0) PageKit.Tabs(buildCard, giveTabs);

		PageKit.Note(buildCard, "2. Вы получаете (" + VrsCore.TeamName(target.TeamId) + "):", PageKit.Soft);
		List<(string, bool, Action)> wantTabs = new List<(string, bool, Action)>();
		foreach (DataPlayer p in theirPlayers)
		{
			string pid = p.Id;
			wantTabs.Add(($"{p.Nick} ({(p.Rating / 4f):0.0}★)", _tradeWantId == pid, delegate { _tradeWantId = pid; Redraw(); }));
		}
		if (wantTabs.Count > 0) PageKit.Tabs(buildCard, wantTabs);

		string cashSummary = _tradeCash == 0
			? "Без доплаты ($0)"
			: (_tradeCash > 0 ? $"Вы доплачиваете ${(_tradeCash):N0}" : $"{VrsCore.TeamName(target.TeamId)} доплачивает ${(-_tradeCash):N0}");
		PageKit.Note(buildCard, "3. Доплата: " + cashSummary, PageKit.Gold);
		GameObject cashRow = PageKit.Row(buildCard, 46f, line: false);
		PageKit.Btn(cashRow, "-$500K", 96f, delegate { _tradeCash -= 500000; Redraw(); });
		PageKit.Btn(cashRow, "-$100K", 96f, delegate { _tradeCash -= 100000; Redraw(); });
		PageKit.Btn(cashRow, "-$50K", 86f, delegate { _tradeCash -= 50000; Redraw(); });
		PageKit.Btn(cashRow, "Сброс", 86f, delegate { _tradeCash = 0; Redraw(); });
		PageKit.Btn(cashRow, "+$50K", 86f, delegate { _tradeCash += 50000; Redraw(); });
		PageKit.Btn(cashRow, "+$100K", 96f, delegate { _tradeCash += 100000; Redraw(); });
		PageKit.Btn(cashRow, "+$500K", 96f, delegate { _tradeCash += 500000; Redraw(); });

		GameObject sendRow = PageKit.Row(buildCard, 52f, line: false);
		string preview = (!string.IsNullOrEmpty(_tradeGiveId) && !string.IsNullOrEmpty(_tradeWantId))
			? $"{ManagerTrades.PlayerNick(_tradeGiveId)}  ↔  {ManagerTrades.PlayerNick(_tradeWantId)}   ({cashSummary})"
			: "Выберите обоих игроков";
		PageKit.Cell(sendRow, preview, -1f, 15f, bold: true, PageKit.Text);
		PageKit.Btn(sendRow, "Отправить обмен", 220f, delegate
		{
			if (!string.IsNullOrEmpty(_tradeGiveId) && !string.IsNullOrEmpty(_tradeWantId))
			{
				ManagerTrades.Propose(target.TeamId, _tradeGiveId, _tradeWantId, _tradeCash);
				_tradeCash = 0;
				Redraw();
			}
		}, accent: true);
	}

	// ==================== TAB 4: RIVALRY (#1 BETS, #3 SCRIMS, #4 PACTS & PROTECTED TARGETS) ====================

	private static void RivalryTab(List<PlayerArea.Club> clubs)
	{
		Human local = Session.Local;
		if (local == null) return;

		List<Human> others = Session.Humans.Where((Human h) => h != local).ToList();
		if (others.Count == 0)
		{
			Transform empty = PageKit.Card(_content, "Соперничество", "пари, спарринги и пакты с друзьями", -1f);
			PageKit.Note(empty, "В этой сессии пока только один менеджер. Когда подключится друг, здесь станут доступны пари, спарринги (BO3) и пакты.", PageKit.Soft);
			return;
		}

		if (string.IsNullOrEmpty(_rivToTeam) || !others.Any((Human h) => h.TeamId == _rivToTeam))
		{
			_rivToTeam = others[0].TeamId;
		}
		Human target = others.First((Human h) => h.TeamId == _rivToTeam);
		string targetName = VrsCore.TeamName(target.TeamId);

		if (others.Count > 1)
		{
			List<(string, bool, Action)> rivalTabs = new List<(string, bool, Action)>();
			foreach (Human h in others)
			{
				string tid = h.TeamId;
				rivalTabs.Add((VrsCore.TeamName(tid), _rivToTeam == tid, delegate { _rivToTeam = tid; Redraw(); }));
			}
			PageKit.Tabs(_content, rivalTabs, "Выберите клуб-соперник");
		}

		// --- SECTION 1: BETS (#1) ---
		Transform betCard = PageKit.Card(_content, "Пари между менеджерами", "ставка из трансферного бюджета на очное дерби или общий турнир", -1f);

		List<CoopRivalry.BetOffer> inBets = CoopRivalry.Bets.Where((CoopRivalry.BetOffer b) => !b.Accepted && !b.Settled && b.ToTeamId == local.TeamId).ToList();
		foreach (CoopRivalry.BetOffer b in inBets)
		{
			string bid = b.Id;
			bool busy = CoopRivalry.IsInFlight("bet:" + bid);
			GameObject r = PageKit.Row(betCard, 46f);
			PageKit.Cell(r, $"Входящее пари от {VrsCore.TeamName(b.FromTeamId)}: ${b.Stake:N0} на {CoopRivalry.BetSubject(b)}", -1f, 15f, bold: true, PageKit.Gold);
			PageKit.Btn(r, busy ? "Отправка..." : "Принять пари", 140f, busy ? null : (Action)delegate { CoopRivalry.AcceptBet(bid); }, accent: !busy);
			PageKit.Btn(r, "Отклонить", 116f, busy ? null : (Action)delegate { CoopRivalry.DeclineBet(bid); });
		}

		List<CoopRivalry.BetOffer> activeBets = CoopRivalry.Bets.Where((CoopRivalry.BetOffer b) => !b.Settled && (b.Accepted || b.FromTeamId == local.TeamId)).ToList();
		foreach (CoopRivalry.BetOffer b in activeBets)
		{
			string bid = b.Id;
			bool busy = CoopRivalry.IsInFlight("bet:" + bid);
			string status = b.Accepted ? "АКТИВНО" : "ЖДЁТ ОТВЕТА";
			GameObject r = PageKit.Row(betCard, 42f);
			PageKit.Pill(r, status, 126f, b.Accepted ? PageKit.PillGood : PageKit.PillMid);
			PageKit.Cell(r, $"{VrsCore.TeamName(b.FromTeamId)} vs {VrsCore.TeamName(b.ToTeamId)} • ${b.Stake:N0} ({CoopRivalry.BetSubject(b)})", -1f, 14f, bold: b.Accepted, PageKit.Text);
			if (!b.Accepted)
			{
				PageKit.Btn(r, busy ? "..." : "Отменить", 110f, busy ? null : (Action)delegate { CoopRivalry.DeclineBet(bid); });
			}
		}

		// Bet builder
		List<PlayerArea.Upcoming> sharedEvents = PlayerArea.Events(clubs)
			.Where((PlayerArea.Upcoming e) => e.Who.Any(w => w.Team == local.TeamId) && e.Who.Any(w => w.Team == target.TeamId))
			.ToList();

		List<(string, bool, Action)> betTypeTabs = new List<(string, bool, Action)>
		{
			("Следующее очное дерби", _betKind == "derby", delegate { _betKind = "derby"; Redraw(); })
		};
		foreach (PlayerArea.Upcoming ev in sharedEvents.Take(3))
		{
			string eid = ev.Id;
			string ename = ev.Name;
			betTypeTabs.Add(("Турнир: " + Short(ename), _betKind == "tour" && _betTourId == eid, delegate
			{
				_betKind = "tour";
				_betTourId = eid;
				_betTourName = ename;
				Redraw();
			}));
		}
		if (_betKind == "tour" && !sharedEvents.Any((PlayerArea.Upcoming e) => e.Id == _betTourId))
		{
			_betKind = "derby";
		}
		PageKit.Tabs(betCard, betTypeTabs, "Условие пари");

		GameObject stakeRow = PageKit.Row(betCard, 48f, line: false);
		PageKit.Cell(stakeRow, $"Ставка: ${_betStake:N0} против {targetName}", -1f, 15f, bold: true, PageKit.Gold);
		PageKit.Btn(stakeRow, "$50K", 76f, delegate { _betStake = 50000; Redraw(); }, accent: _betStake == 50000);
		PageKit.Btn(stakeRow, "$100K", 82f, delegate { _betStake = 100000; Redraw(); }, accent: _betStake == 100000);
		PageKit.Btn(stakeRow, "$250K", 82f, delegate { _betStake = 250000; Redraw(); }, accent: _betStake == 250000);
		PageKit.Btn(stakeRow, "$500K", 82f, delegate { _betStake = 500000; Redraw(); }, accent: _betStake == 500000);
		PageKit.Btn(stakeRow, "Предложить пари", 180f, delegate
		{
			CoopRivalry.ProposeBet(target.TeamId, _betKind, _betKind == "tour" ? _betTourId : "", _betKind == "tour" ? _betTourName : "", _betStake);
			Redraw();
		}, accent: true);

		List<CoopRivalry.BetOffer> settled = CoopRivalry.Bets.Where((CoopRivalry.BetOffer b) => b.Settled).Take(6).ToList();
		if (settled.Count > 0)
		{
			PageKit.Note(betCard, "Завершённые пари:", PageKit.Soft);
			foreach (CoopRivalry.BetOffer b in settled)
			{
				GameObject r = PageKit.Row(betCard, 34f);
				PageKit.Cell(r, b.Summary ?? CoopRivalry.BetSubject(b), -1f, 14f, bold: false, PageKit.Text);
				PageKit.Cell(r, $"${b.Stake:N0}", 110f, 14f, bold: true, PageKit.Gold);
			}
		}

		// --- SECTION 2: LIVE 3D SCRIMS (INTERACTIVE VETO + 3D MATCH) & QUICK SCRIM ---
		int cd = CoopRivalry.ScrimCooldownLeftDays(local.TeamId, target.TeamId);
		Transform scrimCard = PageKit.Card(_content, "Живой 3D-прак с другом (Бан/Пик + 3D-симуляция)", "ручной бан/пик карт и выбор сторон вдвоём • полная 3D-симуляция • без влияния на VRS и турниры", -1f);

		foreach (CoopRivalry.ScrimOffer s in CoopRivalry.ScrimOffers.Where((CoopRivalry.ScrimOffer x) => x.ToTeamId == local.TeamId).ToList())
		{
			string sid = s.Id;
			bool is3d = s.Is3D;
			int bo = (s.MapsCount == 1) ? 1 : 3;
			bool busy = CoopRivalry.IsInFlight("scr:" + sid);
			GameObject r = PageKit.Row(scrimCard, 48f);
			string label = is3d
				? $"{VrsCore.TeamName(s.FromTeamId)} вызывает вас на живой 3D-прак (BO{bo}, бан/пик + 3D)!"
				: $"{VrsCore.TeamName(s.FromTeamId)} вызывает вас на быстрый спарринг BO3!";
			PageKit.Cell(r, label, -1f, 15f, bold: true, PageKit.Gold);
			PageKit.Btn(r, busy ? "Загрузка..." : (is3d ? $"Принять 3D (BO{bo})" : "Принять BO3"), 172f, busy ? null : (Action)delegate
			{
				if (is3d) CoopRivalry.AcceptScrim3D(sid);
				else CoopRivalry.AcceptScrim(sid);
			}, accent: !busy);
			PageKit.Btn(r, "Отклонить", 116f, busy ? null : (Action)delegate
			{
				if (is3d) CoopRivalry.DeclineScrim3D(sid);
				else CoopRivalry.DeclineScrim(sid);
			});
		}

		GameObject scrimAct = PageKit.Row(scrimCard, 50f, line: false);
		bool pendingScrim = CoopRivalry.ScrimOffers.Any((CoopRivalry.ScrimOffer x) => x.FromTeamId == local.TeamId && x.ToTeamId == target.TeamId);
		string scrimStatus = pendingScrim
			? $"Вызов на прак уже отправлен клубу {targetName} (ждём ответа друга)."
			: $"Вызовите {targetName} на 3D-прак: вы оба сами баните/пикаете карты и играете в 3D!";
		PageKit.Cell(scrimAct, scrimStatus, -1f, 14.5f, bold: !pendingScrim, !pendingScrim ? PageKit.Text : PageKit.Soft);
		PageKit.Btn(scrimAct, "3D-прак BO3", 142f, pendingScrim ? null : (Action)delegate
		{
			CoopRivalry.ProposeScrim3D(target.TeamId, 3);
			Redraw();
		}, accent: !pendingScrim);
		PageKit.Btn(scrimAct, "3D-прак BO1", 142f, pendingScrim ? null : (Action)delegate
		{
			CoopRivalry.ProposeScrim3D(target.TeamId, 1);
			Redraw();
		}, accent: false);
		PageKit.Btn(scrimAct, cd > 0 ? $"Быстрый ({cd}д)" : "Быстрый BO3", 146f, (cd > 0 || pendingScrim) ? null : (Action)delegate
		{
			CoopRivalry.ProposeScrim(target.TeamId);
			Redraw();
		}, accent: false);

		if (CoopRivalry.ScrimHistory.Count > 0)
		{
			PageKit.Head(scrimCard, ("ДАТА", 96f), ("МАТЧ", 260f), ("СЧЁТ", 64f), ("КАРТЫ", -1f), ("MVP", 130f));
			foreach (CoopRivalry.ScrimRecord rec in CoopRivalry.ScrimHistory.Take(8))
			{
				GameObject r = PageKit.Row(scrimCard, 36f);
				PageKit.Cell(r, new DateTime(rec.DateTicks).ToString("d MMM yy", PageKit.Inv), 96f, 13f, bold: false, PageKit.Soft);
				PageKit.Cell(r, $"{VrsCore.TeamName(rec.TeamA)} vs {VrsCore.TeamName(rec.TeamB)}", 260f, 14f, bold: true, PageKit.Text);
				PageKit.Pill(r, $"{rec.ScoreA}:{rec.ScoreB}", 64f, PageKit.PillGood);
				PageKit.Cell(r, rec.Maps ?? "", -1f, 13f, bold: false, PageKit.Soft);
				PageKit.Cell(r, rec.MvpNick ?? "—", 130f, 14f, bold: true, PageKit.Gold);
			}
		}

		// --- SECTION 3: NON-AGGRESSION PACT & PROTECTED TARGETS (#4) ---
		Transform pactCard = PageKit.Card(_content, "Пакт о ненападении и «Неприкосновенные цели»", "договорённость на трансферном рынке с предупреждениями при пересечении", -1f);
		int napDays = CoopRivalry.ActiveNapDaysLeft(local.TeamId, target.TeamId);
		GameObject napRow = PageKit.Row(pactCard, 48f);
		PageKit.Cell(napRow, napDays > 0
			? $"Пакт с {targetName}: АКТИВЕН (осталось {napDays} дн.) — предупреждение при попытке переманить игрока."
			: $"Пакт о ненападении с {targetName} не заключён.", -1f, 15f, bold: napDays > 0, napDays > 0 ? PageKit.Good : PageKit.Soft);
		PageKit.Btn(napRow, "Пакт 30 дн.", 120f, delegate { CoopRivalry.SetNap(target.TeamId, 30); Redraw(); }, accent: napDays == 0);
		PageKit.Btn(napRow, "Пакт 90 дн.", 120f, delegate { CoopRivalry.SetNap(target.TeamId, 90); Redraw(); }, accent: false);
		if (napDays > 0)
		{
			PageKit.Btn(napRow, "Расторгнуть", 120f, delegate { CoopRivalry.ClearNap(target.TeamId); Redraw(); });
		}

		// Show current protected targets for both local & friends
		CoopRivalry.ProtectedTargets.TryGetValue(local.TeamId, out List<string> myTargets);
		myTargets ??= new List<string>();
		PageKit.Note(pactCard, $"Ваши неприкосновенные цели на рынке ({myTargets.Count}/2): друг получит предупреждение, если сделает ставку на этих игроков.", PageKit.Soft);
		foreach (string pid in myTargets.ToList())
		{
			string idCopy = pid;
			GameObject r = PageKit.Row(pactCard, 38f);
			PageKit.Pill(r, "ВАША ЦЕЛЬ", 110f, PageKit.PillGood);
			PageKit.Cell(r, ManagerTrades.PlayerNick(idCopy), -1f, 15f, bold: true, PageKit.Text);
			PageKit.Btn(r, "Снять метку", 126f, delegate { CoopRivalry.RemoveProtectedTarget(idCopy); Redraw(); });
		}

		foreach (Human h in others)
		{
			if (CoopRivalry.ProtectedTargets.TryGetValue(h.TeamId, out List<string> friendTargets) && friendTargets != null && friendTargets.Count > 0)
			{
				foreach (string pid in friendTargets)
				{
					GameObject r = PageKit.Row(pactCard, 36f);
					PageKit.Pill(r, "ЦЕЛЬ ДРУГА", 110f, PageKit.PillBad);
					PageKit.Cell(r, $"{ManagerTrades.PlayerNick(pid)}  —  отметил клуб {VrsCore.TeamName(h.TeamId)}", -1f, 14f, bold: true, PageKit.Gold);
				}
			}
		}

		// Quick picker for protected targets from Watchlist / active negotiations / top free agents
		List<DataPlayer> candidates = CandidateTransferTargets(local, myTargets);
		if (candidates.Count > 0)
		{
			PageKit.Note(pactCard, "Отметить игрока из списка отслеживания / переговоров / свободных агентов:", PageKit.Dim);
			List<(string, bool, Action)> pickTabs = new List<(string, bool, Action)>();
			foreach (DataPlayer p in candidates.Take(8))
			{
				string pid = p.Id;
				pickTabs.Add(($"+ {p.Nick} ({(p.Rating / 4f):0.0}★)", false, delegate
				{
					CoopRivalry.AddProtectedTarget(pid);
					Redraw();
				}));
			}
			PageKit.Tabs(pactCard, pickTabs);
		}
	}

	private static List<DataPlayer> CandidateTransferTargets(Human local, List<string> alreadyMarked)
	{
		List<DataPlayer> result = new List<DataPlayer>();
		HashSet<string> seen = new HashSet<string>(alreadyMarked ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
		HashSet<string> humanTeams = new HashSet<string>(Session.Humans.Select((Human h) => h.TeamId), StringComparer.Ordinal);
		try
		{
			// 1. Players in local watchlist (DataSavedUsers)
			if (Context.Get(local, "DataSavedUsers._Saved_k__BackingField") is Il2CppSystem.Collections.Generic.List<string> saved)
			{
				for (int i = 0; i < saved.Count; i++)
				{
					string id = saved[i];
					if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
					DataPlayer p = DataBase<DataPlayers, DataPlayer>.Get(id);
					if (p != null && !p.Retired && !humanTeams.Contains(p.TeamId ?? "")) result.Add(p);
				}
			}
			// 2. Players with open transfer/contract offers from local
			foreach (Il2CppSystem.Collections.Generic.List<ContractOffer> list in new[] { DataOffers.TransferOffers, DataOffers.ContractOffers })
			{
				for (int i = 0; list != null && i < list.Count; i++)
				{
					ContractOffer o = list[i];
					if (o != null && o.IsActiveNegolations && o.TeamInput == local.TeamId && !string.IsNullOrEmpty(o.UserId) && seen.Add(o.UserId))
					{
						DataPlayer p = DataBase<DataPlayers, DataPlayer>.Get(o.UserId);
						if (p != null && !p.Retired) result.Add(p);
					}
				}
			}
			// 3. Fallback: top free agents if watchlist is empty
			if (result.Count < 6)
			{
				Il2CppSystem.Collections.Generic.IReadOnlyList<DataPlayer> all = DataBase<DataPlayers, DataPlayer>.List;
				int cnt = all?.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataPlayer>>().Count ?? 0;
				List<DataPlayer> free = new List<DataPlayer>();
				for (int i = 0; i < cnt; i++)
				{
					DataPlayer p = all[i];
					if (p != null && !p.Retired && string.IsNullOrEmpty(p.TeamId) && !seen.Contains(p.Id))
					{
						free.Add(p);
					}
				}
				free.Sort((DataPlayer x, DataPlayer y) => y.Rating.CompareTo(x.Rating));
				foreach (DataPlayer p in free.Take(8 - result.Count))
				{
					if (seen.Add(p.Id)) result.Add(p);
				}
			}
		}
		catch
		{
		}
		return result;
	}

	private static List<DataPlayer> TeamPlayers(DataTeam team)
	{
		List<DataPlayer> list = new List<DataPlayer>();
		if (team == null) return list;
		try
		{
			Il2CppSystem.Collections.Generic.List<DataPlayer> all = team.GetAllPlayers();
			for (int i = 0; all != null && i < all.Count; i++)
			{
				DataPlayer p = all[i];
				if (p != null && p.TeamId == team.Id)
				{
					list.Add(p);
				}
			}
		}
		catch
		{
		}
		list.Sort((DataPlayer a, DataPlayer b) => b.Rating.CompareTo(a.Rating));
		return list;
	}

	private static void Leaderboard(List<PlayerArea.Club> clubs)
	{
		Transform card = PageKit.Card(_content, "Таблица лидеров", "клубы и академии менеджеров по очкам VRS", -1f);
		PageKit.Head(card, ("#", 34f), ("КЛУБ", -1f), ("МЕНЕДЖЕР", 160f), ("VRS", 150f), ("РЕГИОН", 130f), ("ЗА ГОД", 84f), ("ВИН %", 64f), ("ТИТУЛЫ", 64f), ("ПРИЗОВЫЕ", 112f), ("ФОРМА", 148f), ("СОСТАВ", 56f));
		foreach (PlayerArea.Club club in clubs)
		{
			GameObject row = PageKit.Row(card, 48f);
			PageKit.Cell(row, club.Rank.ToString(PageKit.Inv), 34f, 18f, bold: true, (club.Rank == 1) ? PageKit.Gold : PageKit.Soft);
			string text = club.Name;
			if (club.IsAcademy) text += "  <size=75%><color=#" + PageKit.Hex(PageKit.Gold) + ">академия</color></size>";
			if (club.Local) text += "  <size=75%><color=#" + PageKit.Hex(PageKit.Accent) + ">вы</color></size>";
			else if (!club.Online) text += "  <size=75%><color=#" + PageKit.Hex(PageKit.Dim) + ">оффлайн</color></size>";
			PageKit.Cell(row, text, -1f, 18f, !club.IsAcademy, club.IsAcademy ? PageKit.Soft : PageKit.Text);
			PageKit.Cell(row, string.IsNullOrEmpty(club.Manager) ? "—" : club.Manager, 160f, 15f, bold: false, PageKit.Soft);
			VrsCore.View standing = club.Standing;
			string text2 = (standing.Points > 0) ? (standing.Points.ToString("#,0", PageKit.Inv) + " pts" + ((standing.Place > 0) ? ("  <color=#" + PageKit.Hex(PageKit.Soft) + ">#" + standing.Place.ToString(PageKit.Inv) + "</color>") : "")) : "без рейтинга";
			PageKit.Cell(row, text2, 150f, 16f, standing.Points > 0, (standing.Points > 0) ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, (standing.Region != null && standing.RegionalPlace > 0) ? (standing.Region + " #" + standing.RegionalPlace.ToString(PageKit.Inv)) : "—", 130f, 15f, bold: false, PageKit.Soft);
			if (club.Wins + club.Losses > 0)
			{
				VrsCorePage.WL(row, club.Wins, club.Losses);
				PageKit.Cell(row, Math.Round(100.0 * (double)club.Wins / (double)(club.Wins + club.Losses)).ToString("0", PageKit.Inv) + "%", 64f, 15f, bold: false, PageKit.Text);
			}
			else
			{
				PageKit.Cell(row, "—", 84f, 15f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "—", 64f, 15f, bold: false, PageKit.Dim);
			}
			GameObject cell = PageKit.Cell(row, club.Titles.ToString(PageKit.Inv), 64f, 16f, club.Titles > 0, (club.Titles > 0) ? PageKit.Gold : PageKit.Dim);
			if (club.Titles > 0 && club.LastTitle != null) Hint(cell, "Посл.: " + club.LastTitle);
			PageKit.Cell(row, (club.Prize > 0) ? PageKit.Money(club.Prize) : "—", 112f, 15f, bold: false, (club.Prize > 0) ? PageKit.Text : PageKit.Dim);
			GameObject cell2 = PageKit.Slot(row, 148f);
			for (int i = 0; i < club.Form.Count; i++)
			{
				PageKit.PillIn(cell2, club.Form[i] ? "W" : "L", club.Form[i] ? PageKit.PillGood : PageKit.PillBad, (float)i * 29f, 25f);
			}
			PageKit.Cell(row, (club.FiveStars > 0f) ? club.FiveStars.ToString("0.0", PageKit.Inv) : "—", 56f, 15f, bold: false, PageKit.Text);
		}
		if (clubs.Count((PlayerArea.Club c) => !c.IsAcademy) == 1)
		{
			PageKit.Note(card, "Пока только один клуб менеджера. Подключившиеся друзья появятся здесь автоматически.", PageKit.Dim);
		}
	}

	private static void Hint(GameObject cell, string text)
	{
		PageKit.Place(PageKit.Txt(cell, text, 11f, bold: false, TextAlignmentOptions.BottomLeft, PageKit.Dim), 0f, 0f, 0f, 2f, -1f);
	}

	private static void HeadToHead(Transform parent, List<PlayerArea.Club> clubs, List<PlayerArea.Clash> clashes)
	{
		Transform card = PageKit.Card(parent, "Счёт очных встреч (H2H)", "победы:поражения за всю карьеру", -1f);
		List<(string, float)> list = new List<(string, float)> { ("КЛУБ", 200f) };
		foreach (PlayerArea.Club club4 in clubs) list.Add((Short(club4.Nick), 84f));
		list.Add(("ИТОГО", 96f));
		PageKit.Head(card, list.ToArray());
		foreach (PlayerArea.Club club2 in clubs)
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, club2.Name, 200f, 16f, bold: true, PageKit.Text);
			int num = 0;
			int num2 = 0;
			foreach (PlayerArea.Club club3 in clubs)
			{
				if (club3 == club2)
				{
					PageKit.Cell(row, "—", 84f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
					continue;
				}
				int num3 = clashes.Count((PlayerArea.Clash c) => Won(c, club2.TeamId, club3.TeamId));
				int num4 = clashes.Count((PlayerArea.Clash c) => Won(c, club3.TeamId, club2.TeamId));
				num += num3;
				num2 += num4;
				if (num3 + num4 == 0)
					PageKit.Cell(row, "·", 84f, 18f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
				else
					PageKit.Pill(row, num3.ToString(PageKit.Inv) + ":" + num4.ToString(PageKit.Inv), 84f, (num3 > num4) ? PageKit.PillGood : ((num3 < num4) ? PageKit.PillBad : PageKit.PillMid));
			}
			if (num + num2 == 0)
				PageKit.Cell(row, "—", 96f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
			else
				VrsCorePage.WL(row, num, num2);
		}
		if (clashes.Count == 0)
		{
			PageKit.Note(card, "Официальных дерби между клубами менеджеров пока не было.", PageKit.Dim);
		}
	}

	private static bool Won(PlayerArea.Clash c, string winner, string loser)
	{
		if (c.T1 == winner && c.T2 == loser && c.OneWon) return true;
		if (c.T2 == winner && c.T1 == loser && !c.OneWon) return true;
		return false;
	}

	// ==================== FEATURE #8: FULL ALL-TIME DERBY ARCHIVE ====================

	private static void FullDerbyArchive(Transform parent, List<PlayerArea.Club> clubs, List<PlayerArea.Clash> clashes)
	{
		Transform card = PageKit.Card(parent, "Подробная история всех дерби", (clashes.Count == 0) ? "архив всех очных матчей" : $"всего сыграно {clashes.Count} очных матчей", -1f);
		if (clashes.Count == 0)
		{
			PageKit.Note(card, "Когда клубы менеджеров встретятся на турнире, здесь появится полная хронология: дата, турнир, счёт по картам и победитель.", PageKit.Dim);
			return;
		}
		PageKit.Head(card, ("ДАТА", 104f), ("ТУРНИР", -1f), ("КОМАНДА 1", 160f), ("СЧЁТ", 72f), ("КОМАНДА 2", 160f), ("ПОБЕДИТЕЛЬ", 160f));
		foreach (PlayerArea.Clash item in clashes.Take(100))
		{
			GameObject row = PageKit.Row(card, 40f);
			PageKit.Cell(row, item.Date.ToString("d MMM yy", PageKit.Inv), 104f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Event ?? "Турнир", -1f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, NickOf(clubs, item.T1), 160f, 15f, item.OneWon, item.OneWon ? PageKit.Good : PageKit.Dim, TextAlignmentOptions.MidlineRight);
			PageKit.Pill(row, (item.S1 + item.S2 > 0) ? $"{item.S1}:{item.S2}" : (item.OneWon ? "W:L" : "L:W"), 72f, PageKit.PillMid);
			PageKit.Cell(row, NickOf(clubs, item.T2), 160f, 15f, !item.OneWon, !item.OneWon ? PageKit.Good : PageKit.Dim);
			string winnerName = NickOf(clubs, item.OneWon ? item.T1 : item.T2);
			PageKit.Cell(row, "★ " + winnerName, 160f, 14f, bold: true, PageKit.Gold);
		}
	}

	private static void Events(List<PlayerArea.Club> clubs, List<PlayerArea.Upcoming> events)
	{
		int sharedCount = events.Count((PlayerArea.Upcoming e) => e.Who.Count >= 2);
		string evCap = (events.Count == 0)
			? null
			: (events.Count.ToString(PageKit.Inv) + " турниров" + ((sharedCount > 0) ? $" • ★ {sharedCount} общих" : " • общих пока нет"));
		Transform card = PageKit.Card(_content, "Ближайшие турниры", evCap, -1f);
		if (events.Count == 0)
		{
			PageKit.Note(card, "Сейчас нет активных или предстоящих турниров с участием клубов менеджеров.", PageKit.Dim);
			return;
		}
		PageKit.Head(card, ("ТУРНИР", -1f), ("ТИР", 74f), ("ДАТЫ", 170f), ("ФОРМАТ", 72f), ("ПРИЗОВЫЕ", 96f), ("КЛУБЫ МЕНЕДЖЕРОВ", 420f));
		foreach (PlayerArea.Upcoming item in events.OrderByDescending((PlayerArea.Upcoming e) => e.Who.Count >= 2).ThenBy((PlayerArea.Upcoming e) => e.Start).Take(24))
		{
			GameObject row = PageKit.Row(card, 42f);
			bool shared = item.Who.Count >= 2;
			string sharedTag = shared ? ("<color=#" + PageKit.Hex(PageKit.Gold) + ">★ ОБЩИЙ</color>  ") : "";
			PageKit.Cell(row, sharedTag + (item.Running ? ("<color=#" + PageKit.Hex(PageKit.Good) + ">идёт</color>  ") : "") + item.Name, -1f, 16f, bold: true, shared ? PageKit.Gold : PageKit.Text);
			PageKit.Cell(row, item.Tier, 74f, 15f, bold: false, (item.Tier == "Major") ? PageKit.Gold : PageKit.Soft);
			PageKit.Cell(row, PageKit.Range(item.Start, item.End), 170f, 15f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Lan ? "LAN" : "Online", 72f, 14f, item.Lan, item.Lan ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, (item.Prize > 0) ? PageKit.Money(item.Prize) : "—", 96f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, string.Join(", ", item.Who.Select(((string Team, string Status) w) => NickOf(clubs, w.Team) + " <color=#" + PageKit.Hex(PageKit.Dim) + ">" + StatusRu(w.Status) + "</color>")), 420f, 15f, bold: false, PageKit.Text);
		}
		if (events.Count > 24)
		{
			PageKit.Note(card, $"Показаны первые 24 из {events.Count} турниров.", PageKit.Dim);
		}
	}

	private static string StatusRu(string s)
	{
		return s switch
		{
			"plays" => "играет",
			"qualified" => "прошёл",
			"registered" => "заявлен",
			"applied" => "подал заявку",
			"invited, to answer" => "приглашён",
			"invited to register" => "инвайт",
			_ => s ?? ""
		};
	}

	private static void Moves(List<PlayerArea.Club> clubs, List<PlayerArea.Move> moves)
	{
		Transform card = PageKit.Card(_content, "Трансферы", "входы и выходы в клубах менеджеров за год", -1f);
		if (moves.Count == 0)
		{
			PageKit.Note(card, "За последнее время переходов в клубах менеджеров не было.", PageKit.Dim);
			return;
		}
		PageKit.Head(card, ("ДАТА", 110f), ("ИГРОК", 170f), ("ОТКУДА", -1f), ("", 30f), ("КУДА", -1f), ("СДЕЛКА", 170f));
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (PlayerArea.Club club in clubs)
		{
			hashSet.Add(club.TeamId);
			if (club.AcademyId != null) hashSet.Add(club.AcademyId);
		}
		foreach (PlayerArea.Move move in moves)
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, move.Date.ToString("d MMM yy", PageKit.Inv), 110f, 14f, bold: false, move.Agreed ? PageKit.Gold : PageKit.Soft);
			PageKit.Cell(row, move.Nick ?? "?", 170f, 16f, bold: true, PageKit.Text);
			PageKit.Cell(row, Side(move.From), -1f, 15f, hashSet.Contains(move.From ?? ""), hashSet.Contains(move.From ?? "") ? PageKit.Text : PageKit.Soft);
			PageKit.Cell(row, "→", 30f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
			PageKit.Cell(row, Side(move.To), -1f, 15f, hashSet.Contains(move.To ?? ""), hashSet.Contains(move.To ?? "") ? PageKit.Text : PageKit.Soft);
			string text = move.Agreed ? "согласован переход" : (move.Loan ? ("аренда" + ((move.Price > 0) ? (", " + PageKit.Money(move.Price)) : "")) : ((move.Price > 0) ? PageKit.Money(move.Price) : "бесплатно"));
			PageKit.Cell(row, text, 170f, 15f, move.Price > 0 && !move.Loan, move.Agreed ? PageKit.Gold : ((move.Price > 0) ? PageKit.Text : PageKit.Soft));
		}
		static string Side(string id) => string.IsNullOrEmpty(id) ? "св. агент" : VrsCore.TeamName(id);
	}

	private static void PlayersTab(List<PlayerArea.Club> clubs)
	{
		if (_filter != null && !clubs.Any((PlayerArea.Club c) => c.TeamId == _filter)) _filter = null;
		List<(string, bool, Action)> list = new List<(string, bool, Action)> { ("Все клубы", _filter == null, delegate { Filter(null); }) };
		foreach (PlayerArea.Club club in clubs)
		{
			string id = club.TeamId;
			list.Add((Short(club.Nick), _filter == id, delegate { Filter(id); }));
		}
		PageKit.Tabs(_content, list);
		PageKit.Tabs(_content, new(string, bool, Action)[2]
		{
			("За год", !_allTime, delegate { Period(allTime: false); }),
			("За всё время", _allTime, delegate { Period(allTime: true); })
		}, "статистика игроков iamgri • нажмите на колонку для сортировки");

		List<PlayerArea.PlayerRow> list2 = PlayerArea.Players(clubs, _allTime ? DateTime.MinValue : PlayerArea.Today.AddDays(-365.0));
		if (_filter != null) list2 = list2.Where((PlayerArea.PlayerRow p) => p.Club == _filter).ToList();
		Sort(list2);
		int num = list2.Sum((PlayerArea.PlayerRow p) => p.Maps);
		Transform card = PageKit.Card(_content, "Игроки", list2.Count.ToString(PageKit.Inv) + " игр." + ((num > 0) ? (" • " + num.ToString("#,0", PageKit.Inv) + " карт") : ""), -1f);
		if (!PlayerArea.StatsReady())
		{
			PageKit.Note(card, "iamgri ещё подгружает статистику игроков (это занимает немного времени после загрузки карьеры).", PageKit.Gold);
		}
		PageKit.HeadSort(card, ClickSort, PlayerCols.Select(((string Text, float Width) c, int i) => (Arrow(c.Text, i), Width: c.Width)).ToArray());
		DateTime dateTime = PlayerArea.Today.AddMonths(6);
		foreach (PlayerArea.PlayerRow item in list2.Take(160))
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, item.Nick + (item.Academy ? ("  <size=75%><color=#" + PageKit.Hex(PageKit.Dim) + ">академия</color></size>") : ""), -1f, 16f, bold: true, PageKit.Text);
			PageKit.Cell(row, item.ClubName, 180f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Role ?? "", 116f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, (item.Age > 0) ? item.Age.ToString(PageKit.Inv) : "—", 50f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, item.Stars.ToString("0.0", PageKit.Inv), 62f, 15f, bold: false, PageKit.Text);
			bool flag = item.Maps > 0;
			PageKit.Cell(row, item.Maps.ToString(PageKit.Inv), 58f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? item.Rating.ToString("0.00", PageKit.Inv) : "—", 72f, 15f, flag, (!flag) ? PageKit.Dim : ((item.Rating >= 1.1f) ? PageKit.Good : ((item.Rating < 0.95f) ? PageKit.Bad : PageKit.Text)));
			PageKit.Cell(row, flag ? item.KD.ToString("0.00", PageKit.Inv) : "—", 58f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? item.Adr.ToString("0.0", PageKit.Inv) : "—", 58f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? (item.KastPct.ToString("0", PageKit.Inv) + "%") : "—", 64f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? (item.HsPct.ToString("0", PageKit.Inv) + "%") : "—", 58f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			bool flag2 = item.ContractEnd.Year > 1900;
			PageKit.Cell(row, flag2 ? PageKit.Day(item.ContractEnd) : "—", 116f, 14f, bold: false, (!flag2) ? PageKit.Dim : ((item.ContractEnd <= dateTime) ? PageKit.Gold : PageKit.Soft));
		}
		if (list2.Count > 160) PageKit.Note(card, $"Показаны первые 160 из {list2.Count}; выберите клуб выше, чтобы увидеть остальных.", PageKit.Dim);
		if (list2.Count == 0) PageKit.Note(card, "Игроков не найдено.", PageKit.Dim);
	}

	private static string Arrow(string text, int col)
	{
		if (col != _sort || string.IsNullOrEmpty(text)) return text;
		return text + (_asc ? " ▲" : " ▼");
	}

	private static void Filter(string club)
	{
		if (_filter != club) { _filter = club; Redraw(); }
	}

	private static void Period(bool allTime)
	{
		if (_allTime != allTime) { _allTime = allTime; Redraw(); }
	}

	private static void ClickSort(int col)
	{
		if (col == _sort) _asc = !_asc;
		else { _sort = col; _asc = col <= 2 || col == 11; }
		Redraw();
	}

	private static void Sort(List<PlayerArea.PlayerRow> rows)
	{
		Comparison<PlayerArea.PlayerRow> by = _sort switch
		{
			0 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => string.Compare(a.Nick, b.Nick, StringComparison.OrdinalIgnoreCase),
			1 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => string.Compare(a.ClubName, b.ClubName, StringComparison.OrdinalIgnoreCase),
			2 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => string.Compare(a.Role, b.Role, StringComparison.OrdinalIgnoreCase),
			3 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.Age.CompareTo(b.Age),
			4 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.Stars.CompareTo(b.Stars),
			5 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.Maps.CompareTo(b.Maps),
			7 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.KD.CompareTo(b.KD),
			8 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.Adr.CompareTo(b.Adr),
			9 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.KastPct.CompareTo(b.KastPct),
			10 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.HsPct.CompareTo(b.HsPct),
			11 => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.ContractEnd.CompareTo(b.ContractEnd),
			_ => (PlayerArea.PlayerRow a, PlayerArea.PlayerRow b) => a.Rating.CompareTo(b.Rating),
		};
		bool stat = _sort >= 6 && _sort <= 10;
		rows.Sort(delegate(PlayerArea.PlayerRow a, PlayerArea.PlayerRow b)
		{
			if (stat && a.Maps > 0 != b.Maps > 0) return a.Maps > 0 ? -1 : 1;
			int num = _asc ? by(a, b) : by(b, a);
			return (num == 0) ? string.Compare(a.Nick, b.Nick, StringComparison.OrdinalIgnoreCase) : num;
		});
	}

	private static string NickOf(List<PlayerArea.Club> clubs, string teamId)
	{
		PlayerArea.Club club = clubs.FirstOrDefault((PlayerArea.Club c) => c.TeamId == teamId);
		return club == null ? VrsCore.TeamName(teamId) : club.Name;
	}

	private static string Short(string name)
	{
		if (string.IsNullOrEmpty(name)) return "?";
		return (name.Length > 14) ? (name.Substring(0, 13) + "…") : name;
	}
}
