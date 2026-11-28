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

	private static string _tradeToTeam;

	private static string _tradeGiveId;

	private static string _tradeWantId;

	private static int _tradeCash;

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
		("КЛУБ", 190f),
		("РОЛЬ", 120f),
		("ВОЗР.", 50f),
		("ЗВЁЗДЫ", 60f),
		("КАРТЫ", 60f),
		("РЕЙТИНГ", 70f),
		("K/D", 60f),
		("ADR", 60f),
		("KAST", 66f),
		("HS%", 60f),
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
		MpGame.Notice("The Player area couldn't be shown (the error is in BepInEx\\LogOutput.log).");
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
				PageKit.Note(PageKit.Card(_content, name, null, -1f), "This part couldn't be shown (the error is in BepInEx\\LogOutput.log).", PageKit.Gold);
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
		WindowHost.Title("Зона игроков", num.ToString(PageKit.Inv) + ((num == 1) ? " МЕНЕДЖЕР" : " МЕНЕДЖЕРА") + " • ТЕКУЩАЯ КАРЬЕРА");
		MpUi.Clear(_content);
		int incomingTrades = ManagerTrades.IncomingCountForLocal();
		string tradeLabel = (incomingTrades > 0) ? $"Обмен ({incomingTrades})" : "Обмен";
		PageKit.Tabs(_content, new(string, bool, Action)[3]
		{
			("Клубы", _tab == 0, delegate
			{
				Pick(0);
			}),
			("Игроки", _tab == 1, delegate
			{
				Pick(1);
			}),
			(tradeLabel, _tab == 2, delegate
			{
				Pick(2);
			})
		}, "Все клубы и академии менеджеров в этой карьере (включая оффлайн)");
		if (_tab == 0)
		{
			ClubsTab(list);
			return;
		}
		if (_tab == 2)
		{
			Section("Обмен игроками", delegate
			{
				TradesTab(list);
			});
			return;
		}
		Section("Players", delegate
		{
			PlayersTab(list);
		});
	}

	private static void Pick(int tab)
	{
		if (_tab != tab)
		{
			_tab = tab;
			Redraw();
		}
	}

	private static void ClubsTab(List<PlayerArea.Club> clubs)
	{
		Section("Leaderboard", delegate
		{
			Leaderboard(clubs);
		});
		DateTime today = PlayerArea.Today;
		List<PlayerArea.Club> mains = clubs.Where((PlayerArea.Club c) => !c.IsAcademy).ToList();
		List<PlayerArea.Clash> clashes = (mains.Count >= 2) ? PlayerArea.Clashes(clubs, today.AddDays(-365.0)) : new List<PlayerArea.Clash>();
		List<PlayerArea.Move> moves = PlayerArea.Moves(clubs, today.AddDays(-365.0), 40);
		Dictionary<string, PlayerArea.TransferBalance> balances = PlayerArea.TransferBalances(clubs);
		Section("Зал славы коопа", delegate
		{
			HallOfFame(clubs, mains, clashes, moves, balances);
		});
		if (mains.Count >= 2)
		{
			Section("Сравнение клубов", delegate
			{
				ClubVsClub(mains, balances);
			});
			Section("Очные встречи", delegate
			{
				Transform parent = PageKit.HRow(_content, "Clashes");
				HeadToHead(parent, mains, clashes);
				Latest(parent, clubs, clashes);
			});
		}
		Section("Ближайшие турниры", delegate
		{
			Events(clubs, PlayerArea.Events(clubs));
		});
		Section("Трансферы", delegate
		{
			Moves(clubs, moves.Take(30).ToList());
		});
		Transform card = PageKit.Card(_content, "Откуда эти данные", null, -1f);
		PageKit.Note(card, "Очки VRS, места, статистика за год, титулы и призовые берутся из данных iamgri mod. В «Очных встречах» учитываются все серии между клубами менеджеров. Форма — последние 5 серий клуба.", PageKit.Soft);
		PageKit.Note(card, "Трансферы берутся из истории контрактов игры и предконтрактов iamgri. Открытие этой страницы никак не влияет на синхронизацию карьеры.", PageKit.Dim);
	}

	private static void HallOfFame(List<PlayerArea.Club> allClubs, List<PlayerArea.Club> mains, List<PlayerArea.Clash> clashes, List<PlayerArea.Move> moves, Dictionary<string, PlayerArea.TransferBalance> balances)
	{
		if (mains.Count == 0)
		{
			return;
		}
		Transform card = PageKit.Card(_content, "Зал славы коопа", "рекорды и соперничество менеджеров в этой карьере", -1f);
		PageKit.Head(card, ("НОМИНАЦИЯ", 240f), ("ЛИДЕР / РЕКОРД", -1f), ("ПОКАЗАТЕЛЬ", 220f));

		// 1. Most Titles
		PlayerArea.Club topTitles = mains.OrderByDescending((PlayerArea.Club c) => c.Titles).ThenByDescending((PlayerArea.Club c) => c.Prize).FirstOrDefault();
		if (topTitles != null)
		{
			GameObject row = PageKit.Row(card, 42f);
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
			GameObject row = PageKit.Row(card, 42f);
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
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, "Король очных встреч (H2H)", 240f, 15f, bold: true, PageKit.Soft);
			if (clashes.Count == 0)
			{
				PageKit.Cell(row, "Клубы менеджеров ещё не встречались друг с другом", -1f, 15f, bold: false, PageKit.Dim);
				PageKit.Cell(row, "0:0", 220f, 15f, bold: false, PageKit.Dim);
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
			GameObject row = PageKit.Row(card, 42f);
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
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, "Сильнейшая пятёрка", 240f, 15f, bold: true, PageKit.Soft);
			PageKit.Cell(row, topSquad.Name + (string.IsNullOrEmpty(topSquad.Manager) ? "" : (" (" + topSquad.Manager + ")")), -1f, 15f, bold: true, PageKit.Text);
			PageKit.Cell(row, topSquad.FiveStars.ToString("0.00", PageKit.Inv) + " ★", 220f, 16f, bold: true, PageKit.Text);
		}

		// 6. Top-rated Player across all managers' rosters
		try
		{
			List<PlayerArea.PlayerRow> allPlayers = PlayerArea.Players(allClubs, PlayerArea.Today.AddDays(-365.0));
			PlayerArea.PlayerRow mvp = allPlayers.Where((PlayerArea.PlayerRow p) => p.Maps >= 5).OrderByDescending((PlayerArea.PlayerRow p) => p.Rating).FirstOrDefault()
				?? allPlayers.OrderByDescending((PlayerArea.PlayerRow p) => p.Stars).FirstOrDefault();
			if (mvp != null)
			{
				GameObject row = PageKit.Row(card, 42f);
				PageKit.Cell(row, "Звезда коопа (игрок)", 240f, 15f, bold: true, PageKit.Soft);
				PageKit.Cell(row, $"{mvp.Nick}  ({mvp.ClubName})", -1f, 15f, bold: true, PageKit.Text);
				string val = mvp.Maps >= 5
					? $"{mvp.Rating.ToString("0.00", PageKit.Inv)} rtg ({mvp.Maps} карт)"
					: (mvp.Stars.ToString("0.0", PageKit.Inv) + " ★");
				PageKit.Cell(row, val, 220f, 16f, bold: true, PageKit.Good);
			}
		}
		catch
		{
		}

		// 7. Transfer Balance (Feature #10)
		if (balances != null && balances.Count > 0)
		{
			PlayerArea.TransferBalance bestBal = balances.Values.OrderByDescending((PlayerArea.TransferBalance b) => b.Net).FirstOrDefault();
			if (bestBal != null && (bestBal.Spent > 0 || bestBal.Earned > 0))
			{
				GameObject row = PageKit.Row(card, 42f);
				PageKit.Cell(row, "Трансферный баланс", 240f, 15f, bold: true, PageKit.Soft);
				PageKit.Cell(row, $"{VrsCore.TeamName(bestBal.TeamId)}  (потрачено {PageKit.Money(bestBal.Spent)} / продано {PageKit.Money(bestBal.Earned)})", -1f, 15f, bold: false, PageKit.Text);
				string netTxt = (bestBal.Net >= 0 ? "+" : "-") + PageKit.Money(Math.Abs(bestBal.Net));
				PageKit.Cell(row, netTxt, 220f, 16f, bold: true, bestBal.Net >= 0 ? PageKit.Good : PageKit.Bad);
			}
		}

		// 8. Yearly Champions History (Feature #6)
		List<PlayerArea.YearChampion> years = PlayerArea.YearlyChampions(mains);
		if (years.Count > 0)
		{
			Transform yCard = PageKit.Card(_content, "Итоги по годам", "лучший клуб среди менеджеров в каждом календарном году", -1f);
			PageKit.Head(yCard, ("ГОД", 90f), ("ЧЕМПИОН ГОДА", -1f), ("ТИТУЛЫ", 110f), ("ПРИЗОВЫЕ", 160f));
			foreach (PlayerArea.YearChampion y in years)
			{
				GameObject yRow = PageKit.Row(yCard, 40f);
				PageKit.Cell(yRow, y.Year.ToString(PageKit.Inv), 90f, 16f, bold: true, PageKit.Gold);
				PlayerArea.Club mc = mains.FirstOrDefault((PlayerArea.Club c) => c.TeamId == y.TeamId);
				string label = VrsCore.TeamName(y.TeamId) + ((mc != null && !string.IsNullOrEmpty(mc.Manager)) ? ("  (" + mc.Manager + ")") : "");
				PageKit.Cell(yRow, label, -1f, 15f, bold: true, PageKit.Text);
				PageKit.Cell(yRow, y.Titles > 0 ? $"{y.Titles} тит." : "—", 110f, 15f, bold: y.Titles > 0, y.Titles > 0 ? PageKit.Gold : PageKit.Dim);
				PageKit.Cell(yRow, y.Prize > 0 ? PageKit.Money(y.Prize) : "—", 160f, 15f, bold: false, y.Prize > 0 ? PageKit.Good : PageKit.Dim);
			}
		}
	}

	private static void ClubVsClub(List<PlayerArea.Club> mains, Dictionary<string, PlayerArea.TransferBalance> balances)
	{
		if (mains.Count < 2)
		{
			return;
		}
		PlayerArea.Club a = mains.FirstOrDefault((PlayerArea.Club c) => c.Local) ?? mains[0];
		PlayerArea.Club b = mains.FirstOrDefault((PlayerArea.Club c) => c != a) ?? mains[1];
		Transform card = PageKit.Card(_content, $"Сравнение клубов: {a.Name} vs {b.Name}", "прямое сравнение показателей двух клубов", -1f);
		PageKit.Head(card, ("ПОКАЗАТЕЛЬ", 240f), (a.Name.ToUpperInvariant(), -1f), (b.Name.ToUpperInvariant(), -1f));

		void CompareRow(string metric, string va, string vb, int winner)
		{
			GameObject r = PageKit.Row(card, 38f);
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
	}

	private static void TradesTab(List<PlayerArea.Club> clubs)
	{
		Human local = Session.Local;
		if (local == null)
		{
			return;
		}
		List<Human> others = Session.Humans.Where((Human h) => h != local).ToList();
		if (others.Count == 0)
		{
			Transform emptyCard = PageKit.Card(_content, "Обмен игроками", "прямые обмены 1-на-1 между менеджерами", -1f);
			PageKit.Note(emptyCard, "В этой сессии пока только один менеджер. Когда подключится друг, здесь можно будет предлагать прямые обмены игроками (+ доплата).", PageKit.Soft);
			return;
		}

		// 1. Incoming & outgoing pending trades
		List<ManagerTrades.TradeOffer> incoming = ManagerTrades.Pending.Where((ManagerTrades.TradeOffer t) => t.ToTeamId == local.TeamId).ToList();
		List<ManagerTrades.TradeOffer> outgoing = ManagerTrades.Pending.Where((ManagerTrades.TradeOffer t) => t.FromTeamId == local.TeamId).ToList();

		if (incoming.Count > 0)
		{
			Transform inCard = PageKit.Card(_content, "Входящие предложения обмена", "нажмите «Принять», чтобы мгновенно обменяться игроками", -1f);
			foreach (ManagerTrades.TradeOffer t in incoming)
			{
				string tid = t.Id;
				string cash = ManagerTrades.FormatCash(t.CashFromProposer, t.FromTeamId, t.ToTeamId);
				string desc = $"{VrsCore.TeamName(t.FromTeamId)} отдаёт {ManagerTrades.PlayerNick(t.GivePlayerId)} за вашего {ManagerTrades.PlayerNick(t.WantPlayerId)}" + (string.IsNullOrEmpty(cash) ? "" : ("  •  " + cash));
				GameObject row = PageKit.Row(inCard, 48f);
				PageKit.Cell(row, desc, -1f, 15f, bold: true, PageKit.Gold);
				PageKit.Btn(row, "Принять", 120f, delegate { ManagerTrades.Accept(tid); }, accent: true);
				PageKit.Btn(row, "Отклонить", 120f, delegate { ManagerTrades.Decline(tid); }, accent: false);
			}
		}

		if (outgoing.Count > 0)
		{
			Transform outCard = PageKit.Card(_content, "Ваши отправленные обмены", "ожидают ответа друга", -1f);
			foreach (ManagerTrades.TradeOffer t in outgoing)
			{
				string tid = t.Id;
				string cash = ManagerTrades.FormatCash(t.CashFromProposer, t.FromTeamId, t.ToTeamId);
				string desc = $"Вы отдаёте {ManagerTrades.PlayerNick(t.GivePlayerId)} → {VrsCore.TeamName(t.ToTeamId)} за {ManagerTrades.PlayerNick(t.WantPlayerId)}" + (string.IsNullOrEmpty(cash) ? "" : ("  •  " + cash));
				GameObject row = PageKit.Row(outCard, 44f);
				PageKit.Cell(row, desc, -1f, 15f, bold: false, PageKit.Soft);
				PageKit.Btn(row, "Отменить", 120f, delegate { ManagerTrades.Decline(tid); }, accent: false);
			}
		}

		// 2. Propose new trade builder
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
		{
			_tradeGiveId = myPlayers.FirstOrDefault()?.Id;
		}
		if (string.IsNullOrEmpty(_tradeWantId) || !theirPlayers.Any((DataPlayer p) => p.Id == _tradeWantId))
		{
			_tradeWantId = theirPlayers.FirstOrDefault()?.Id;
		}

		// Pick your player
		PageKit.Note(buildCard, "1. Вы отдаёте (" + VrsCore.TeamName(local.TeamId) + "):", PageKit.Soft);
		List<(string, bool, Action)> giveTabs = new List<(string, bool, Action)>();
		foreach (DataPlayer p in myPlayers)
		{
			string pid = p.Id;
			giveTabs.Add(($"{p.Nick} ({(p.Rating / 4f):0.0}★)", _tradeGiveId == pid, delegate
			{
				_tradeGiveId = pid;
				Redraw();
			}));
		}
		if (giveTabs.Count > 0) PageKit.Tabs(buildCard, giveTabs);

		// Pick friend's player
		PageKit.Note(buildCard, "2. Вы получаете (" + VrsCore.TeamName(target.TeamId) + "):", PageKit.Soft);
		List<(string, bool, Action)> wantTabs = new List<(string, bool, Action)>();
		foreach (DataPlayer p in theirPlayers)
		{
			string pid = p.Id;
			wantTabs.Add(($"{p.Nick} ({(p.Rating / 4f):0.0}★)", _tradeWantId == pid, delegate
			{
				_tradeWantId = pid;
				Redraw();
			}));
		}
		if (wantTabs.Count > 0) PageKit.Tabs(buildCard, wantTabs);

		// Cash adjustment buttons
		string cashSummary = _tradeCash == 0
			? "Без доплаты ($0)"
			: (_tradeCash > 0
				? $"Вы доплачиваете ${(_tradeCash):N0}"
				: $"{VrsCore.TeamName(target.TeamId)} доплачивает ${(-_tradeCash):N0}");
		PageKit.Note(buildCard, "3. Доплата: " + cashSummary, PageKit.Gold);
		GameObject cashRow = PageKit.Row(buildCard, 46f, line: false);
		PageKit.Btn(cashRow, "-$500K", 96f, delegate { _tradeCash -= 500000; Redraw(); });
		PageKit.Btn(cashRow, "-$100K", 96f, delegate { _tradeCash -= 100000; Redraw(); });
		PageKit.Btn(cashRow, "-$50K", 86f, delegate { _tradeCash -= 50000; Redraw(); });
		PageKit.Btn(cashRow, "Сброс", 86f, delegate { _tradeCash = 0; Redraw(); });
		PageKit.Btn(cashRow, "+$50K", 86f, delegate { _tradeCash += 50000; Redraw(); });
		PageKit.Btn(cashRow, "+$100K", 96f, delegate { _tradeCash += 100000; Redraw(); });
		PageKit.Btn(cashRow, "+$500K", 96f, delegate { _tradeCash += 500000; Redraw(); });

		// Send button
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
			if (club.IsAcademy)
			{
				text = text + "  <size=75%><color=#" + PageKit.Hex(PageKit.Gold) + ">академия</color></size>";
			}
			if (club.Local)
			{
				text = text + "  <size=75%><color=#" + PageKit.Hex(PageKit.Accent) + ">вы</color></size>";
			}
			else if (!club.Online)
			{
				text = text + "  <size=75%><color=#" + PageKit.Hex(PageKit.Dim) + ">оффлайн</color></size>";
			}
			PageKit.Cell(row, text, -1f, 18f, !club.IsAcademy, club.IsAcademy ? PageKit.Soft : PageKit.Text);
			PageKit.Cell(row, string.IsNullOrEmpty(club.Manager) ? "—" : club.Manager, 160f, 15f, bold: false, PageKit.Soft);
			VrsCore.View standing = club.Standing;
			string text2 = ((standing.Points > 0) ? (standing.Points.ToString("#,0", PageKit.Inv) + " pts" + ((standing.Place > 0) ? ("  <color=#" + PageKit.Hex(PageKit.Soft) + ">#" + standing.Place.ToString(PageKit.Inv) + "</color>") : "")) : "unranked");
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
			if (club.Titles > 0 && club.LastTitle != null)
			{
				Hint(cell, "Last: " + club.LastTitle);
			}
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
			PageKit.Note(card, "Only one manager's club so far. Friends who join this career show up here, and stay listed while they're offline.", PageKit.Dim);
		}
	}

	private static void Hint(GameObject cell, string text)
	{
		PageKit.Place(PageKit.Txt(cell, text, 11f, bold: false, TextAlignmentOptions.BottomLeft, PageKit.Dim), 0f, 0f, 0f, 2f, -1f);
	}

	private static void HeadToHead(Transform parent, List<PlayerArea.Club> clubs, List<PlayerArea.Clash> clashes)
	{
		float val = 190f + 78f * (float)clubs.Count + 84f + 44f + 24f + 12f * (float)(clubs.Count + 1);
		Transform card = PageKit.Card(parent, "Очные встречи", "победы:поражения за год", Math.Min(val, 1000f));
		List<(string, float)> list = new List<(string, float)> { ("", 190f) };
		foreach (PlayerArea.Club club4 in clubs)
		{
			list.Add((Short(club4.Nick), 78f));
		}
		list.Add(("ИТОГО", 84f));
		PageKit.Head(card, list.ToArray());
		foreach (PlayerArea.Club club2 in clubs)
		{
			GameObject row = PageKit.Row(card, 44f);
			PageKit.Cell(row, club2.Name, 190f, 16f, bold: true, PageKit.Text);
			int num = 0;
			int num2 = 0;
			foreach (PlayerArea.Club club3 in clubs)
			{
				if (club3 == club2)
				{
					PageKit.Cell(row, "—", 78f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
					continue;
				}
				int num3 = clashes.Count((PlayerArea.Clash c) => Won(c, club2.TeamId, club3.TeamId));
				int num4 = clashes.Count((PlayerArea.Clash c) => Won(c, club3.TeamId, club2.TeamId));
				num += num3;
				num2 += num4;
				if (num3 + num4 == 0)
				{
					PageKit.Cell(row, "·", 78f, 18f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
				}
				else
				{
					PageKit.Pill(row, num3.ToString(PageKit.Inv) + ":" + num4.ToString(PageKit.Inv), 78f, (num3 > num4) ? PageKit.PillGood : ((num3 < num4) ? PageKit.PillBad : PageKit.PillMid));
				}
			}
			if (num + num2 == 0)
			{
				PageKit.Cell(row, "—", 84f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
			}
			else
			{
				VrsCorePage.WL(row, num, num2);
			}
		}
		if (clashes.Count == 0)
		{
			PageKit.Note(card, "Клубы менеджеров ещё не встречались за последний год.", PageKit.Dim);
		}
	}

	private static bool Won(PlayerArea.Clash c, string winner, string loser)
	{
		if (!(c.T1 == winner) || !(c.T2 == loser) || !c.OneWon)
		{
			if (c.T2 == winner && c.T1 == loser)
			{
				return !c.OneWon;
			}
			return false;
		}
		return true;
	}

	private static void Latest(Transform parent, List<PlayerArea.Club> clubs, List<PlayerArea.Clash> clashes)
	{
		Transform card = PageKit.Card(parent, "Последние дерби", (clashes.Count == 0) ? null : (clashes.Count.ToString(PageKit.Inv) + " матчей за год"), -1f);
		if (clashes.Count == 0)
		{
			PageKit.Note(card, "Когда клубы менеджеров сыграют друг против друга, результаты появятся здесь.", PageKit.Dim);
			return;
		}
		PageKit.Head(card, ("ДАТА", 96f), ("ТУРНИР", -1f), ("", 150f), ("", 60f), ("", 150f));
		foreach (PlayerArea.Clash item in clashes.Take(12))
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, item.Date.ToString("d MMM yy", PageKit.Inv), 96f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Event ?? "", -1f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, NickOf(clubs, item.T1), 150f, 15f, item.OneWon, item.OneWon ? PageKit.Text : PageKit.Dim, TextAlignmentOptions.MidlineRight);
			PageKit.Pill(row, (item.S1 + item.S2 > 0) ? (item.S1.ToString(PageKit.Inv) + ":" + item.S2.ToString(PageKit.Inv)) : (item.OneWon ? "W:L" : "L:W"), 60f, PageKit.PillMid);
			PageKit.Cell(row, NickOf(clubs, item.T2), 150f, 15f, !item.OneWon, (!item.OneWon) ? PageKit.Text : PageKit.Dim);
		}
	}

	private static void Events(List<PlayerArea.Club> clubs, List<PlayerArea.Upcoming> events)
	{
		int sharedCount = events.Count((PlayerArea.Upcoming e) => e.Who.Count >= 2);
		string evCap = (events.Count == 0)
			? null
			: (events.Count.ToString(PageKit.Inv) + " турниров" + ((sharedCount > 0) ? $" • ★ {sharedCount} общих" : ""));
		Transform card = PageKit.Card(_content, "Ближайшие турниры", evCap, -1f);
		if (events.Count == 0)
		{
			PageKit.Note(card, "Сейчас нет активных или предстоящих турниров с участием клубов менеджеров.", PageKit.Dim);
			return;
		}
		PageKit.Head(card, ("ТУРНИР", -1f), ("ТИР", 74f), ("ДАТЫ", 170f), ("", 70f), ("ПРИЗОВЫЕ", 96f), ("КЛУБЫ МЕНЕДЖЕРОВ", 430f));
		foreach (PlayerArea.Upcoming item in events.OrderByDescending((PlayerArea.Upcoming e) => e.Who.Count >= 2).ThenBy((PlayerArea.Upcoming e) => e.Start).Take(24))
		{
			GameObject row = PageKit.Row(card, 42f);
			bool shared = item.Who.Count >= 2;
			string sharedTag = shared ? ("<color=#" + PageKit.Hex(PageKit.Gold) + ">★ ОБЩИЙ</color>  ") : "";
			PageKit.Cell(row, sharedTag + (item.Running ? ("<color=#" + PageKit.Hex(PageKit.Good) + ">идёт</color>  ") : "") + item.Name, -1f, 16f, bold: true, shared ? PageKit.Gold : PageKit.Text);
			PageKit.Cell(row, item.Tier, 74f, 15f, bold: false, (item.Tier == "Major") ? PageKit.Gold : PageKit.Soft);
			PageKit.Cell(row, PageKit.Range(item.Start, item.End), 170f, 15f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Lan ? "LAN" : "Online", 70f, 14f, item.Lan, item.Lan ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, (item.Prize > 0) ? PageKit.Money(item.Prize) : "—", 96f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, string.Join(", ", item.Who.Select(((string Team, string Status) w) => NickOf(clubs, w.Team) + " <color=#" + PageKit.Hex(PageKit.Dim) + ">" + w.Status + "</color>")), 430f, 15f, bold: false, PageKit.Text);
		}
		if (events.Count > 24)
		{
			PageKit.Note(card, $"The first 24 of {events.Count}.", PageKit.Dim);
		}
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
			if (club.AcademyId != null)
			{
				hashSet.Add(club.AcademyId);
			}
		}
		foreach (PlayerArea.Move move in moves)
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, move.Date.ToString("d MMM yy", PageKit.Inv), 110f, 14f, bold: false, move.Agreed ? PageKit.Gold : PageKit.Soft);
			PageKit.Cell(row, move.Nick ?? "?", 170f, 16f, bold: true, PageKit.Text);
			PageKit.Cell(row, Side(move.From), -1f, 15f, hashSet.Contains(move.From ?? ""), hashSet.Contains(move.From ?? "") ? PageKit.Text : PageKit.Soft);
			PageKit.Cell(row, "→", 30f, 15f, bold: false, PageKit.Dim, TextAlignmentOptions.Center);
			PageKit.Cell(row, Side(move.To), -1f, 15f, hashSet.Contains(move.To ?? ""), hashSet.Contains(move.To ?? "") ? PageKit.Text : PageKit.Soft);
			string text = (move.Agreed ? "agreed, joins then" : (move.Loan ? ("loan" + ((move.Price > 0) ? (", " + PageKit.Money(move.Price)) : "")) : ((move.Price > 0) ? PageKit.Money(move.Price) : "free")));
			PageKit.Cell(row, text, 170f, 15f, move.Price > 0 && !move.Loan, move.Agreed ? PageKit.Gold : ((move.Price > 0) ? PageKit.Text : PageKit.Soft));
		}
		static string Side(string id)
		{
			if (!string.IsNullOrEmpty(id))
			{
				return VrsCore.TeamName(id);
			}
			return "free agent";
		}
	}

	private static void PlayersTab(List<PlayerArea.Club> clubs)
	{
		if (_filter != null && !clubs.Any((PlayerArea.Club c) => c.TeamId == _filter))
		{
			_filter = null;
		}
		List<(string, bool, Action)> list = new List<(string, bool, Action)> { ("Все клубы", _filter == null, delegate
		{
			Filter(null);
		}) };
		foreach (PlayerArea.Club club in clubs)
		{
			string id = club.TeamId;
			list.Add((Short(club.Nick), _filter == id, delegate
			{
				Filter(id);
			}));
		}
		PageKit.Tabs(_content, list);
		PageKit.Tabs(_content, new(string, bool, Action)[2]
		{
			("За год", !_allTime, delegate
			{
				Period(allTime: false);
			}),
			("За всё время", _allTime, delegate
			{
				Period(allTime: true);
			})
		}, "статистика игроков iamgri • нажмите на колонку для сортировки");
		List<PlayerArea.PlayerRow> list2 = PlayerArea.Players(clubs, _allTime ? DateTime.MinValue : PlayerArea.Today.AddDays(-365.0));
		if (_filter != null)
		{
			list2 = list2.Where((PlayerArea.PlayerRow p) => p.Club == _filter).ToList();
		}
		Sort(list2);
		int num = list2.Sum((PlayerArea.PlayerRow p) => p.Maps);
		Transform card = PageKit.Card(_content, "Players", list2.Count.ToString(PageKit.Inv) + ((list2.Count == 1) ? " player" : " players") + ((num > 0) ? (" • " + num.ToString("#,0", PageKit.Inv) + " maps") : ""), -1f);
		if (!PlayerArea.StatsReady())
		{
			PageKit.Note(card, "iamgri is still reading its player stats (it takes a few minutes after the career loads); the numbers fill in as it goes.", PageKit.Gold);
		}
		PageKit.HeadSort(card, ClickSort, PlayerCols.Select(((string Text, float Width) c, int i) => (Arrow(c.Text, i), Width: c.Width)).ToArray());
		DateTime dateTime = PlayerArea.Today.AddMonths(6);
		foreach (PlayerArea.PlayerRow item in list2.Take(160))
		{
			GameObject row = PageKit.Row(card, 42f);
			PageKit.Cell(row, item.Nick + (item.Academy ? ("  <size=75%><color=#" + PageKit.Hex(PageKit.Dim) + ">academy</color></size>") : ""), -1f, 16f, bold: true, PageKit.Text);
			PageKit.Cell(row, item.ClubName, 190f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, item.Role ?? "", 120f, 14f, bold: false, PageKit.Soft);
			PageKit.Cell(row, (item.Age > 0) ? item.Age.ToString(PageKit.Inv) : "—", 50f, 15f, bold: false, PageKit.Text);
			PageKit.Cell(row, item.Stars.ToString("0.0", PageKit.Inv), 60f, 15f, bold: false, PageKit.Text);
			bool flag = item.Maps > 0;
			PageKit.Cell(row, item.Maps.ToString(PageKit.Inv), 60f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? item.Rating.ToString("0.00", PageKit.Inv) : "—", 70f, 15f, flag, (!flag) ? PageKit.Dim : ((item.Rating >= 1.1f) ? PageKit.Good : ((item.Rating < 0.95f) ? PageKit.Bad : PageKit.Text)));
			PageKit.Cell(row, flag ? item.KD.ToString("0.00", PageKit.Inv) : "—", 60f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? item.Adr.ToString("0.0", PageKit.Inv) : "—", 60f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? (item.KastPct.ToString("0", PageKit.Inv) + "%") : "—", 66f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			PageKit.Cell(row, flag ? (item.HsPct.ToString("0", PageKit.Inv) + "%") : "—", 60f, 15f, bold: false, flag ? PageKit.Text : PageKit.Dim);
			bool flag2 = item.ContractEnd.Year > 1900;
			PageKit.Cell(row, flag2 ? PageKit.Day(item.ContractEnd) : "—", 116f, 14f, bold: false, (!flag2) ? PageKit.Dim : ((item.ContractEnd <= dateTime) ? PageKit.Gold : PageKit.Soft));
		}
		if (list2.Count > 160)
		{
			PageKit.Note(card, $"The first 160 of {list2.Count}; pick a club above to see the rest.", PageKit.Dim);
		}
		if (list2.Count == 0)
		{
			PageKit.Note(card, "No players.", PageKit.Dim);
		}
	}

	private static string Arrow(string text, int col)
	{
		if (col != _sort || string.IsNullOrEmpty(text))
		{
			return text;
		}
		return text + (_asc ? " ▲" : " ▼");
	}

	private static void Filter(string club)
	{
		if (_filter != club)
		{
			_filter = club;
			Redraw();
		}
	}

	private static void Period(bool allTime)
	{
		if (_allTime != allTime)
		{
			_allTime = allTime;
			Redraw();
		}
	}

	private static void ClickSort(int col)
	{
		if (col == _sort)
		{
			_asc = !_asc;
		}
		else
		{
			_sort = col;
			_asc = col <= 2 || col == 11;
		}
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
			if (stat && a.Maps > 0 != b.Maps > 0)
			{
				if (a.Maps > 0)
				{
					return -1;
				}
				return 1;
			}
			int num = (_asc ? by(a, b) : by(b, a));
			return (num == 0) ? string.Compare(a.Nick, b.Nick, StringComparison.OrdinalIgnoreCase) : num;
		});
	}

	private static string NickOf(List<PlayerArea.Club> clubs, string teamId)
	{
		PlayerArea.Club club = clubs.FirstOrDefault((PlayerArea.Club c) => c.TeamId == teamId);
		if (club == null)
		{
			return VrsCore.TeamName(teamId);
		}
		return club.Name;
	}

	private static string Short(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "?";
		}
		if (name.Length > 12)
		{
			return name.Substring(0, 11) + "…";
		}
		return name;
	}
}
