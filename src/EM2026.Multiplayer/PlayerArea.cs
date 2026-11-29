using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

internal static class PlayerArea
{
	internal sealed class Club
	{
		public string TeamId;

		public string AcademyId;

		public string ParentId;

		public string Name;

		public string Nick;

		public string Manager;

		public bool Online;

		public bool Local;

		public int Rank;

		public VrsCore.View Standing;

		public int Wins;

		public int Losses;

		public int Titles;

		public string LastTitle;

		public long Prize;

		public System.Collections.Generic.List<bool> Form = new System.Collections.Generic.List<bool>();

		public float FiveStars;

		public int Squad;

		public bool IsAcademy => ParentId != null;

		public string Main => ParentId ?? TeamId;
	}

	internal sealed class Clash
	{
		public string Id;

		public DateTime Date;

		public string Event;

		public string T1;

		public string T2;

		public int S1;

		public int S2;

		public bool OneWon;
	}

	internal sealed class Upcoming
	{
		public string Id;

		public string Name;

		public string Tier;

		public DateTime Start;

		public DateTime End;

		public bool Lan;

		public bool Running;

		public long Prize;

		public System.Collections.Generic.List<(string Team, string Status)> Who = new System.Collections.Generic.List<(string, string)>();
	}

	internal sealed class Move
	{
		public DateTime Date;

		public string Nick;

		public string From;

		public string To;

		public long Price;

		public bool Loan;

		public bool Agreed;
	}

	internal sealed class PlayerRow
	{
		public string Id;

		public string Nick;

		public string Club;

		public string ClubName;

		public bool Academy;

		public string Role;

		public int Age;

		public float Stars;

		public float PotentialStars;

		public int Form;

		public int Salary;

		public bool IsMain;

		public DateTime ContractEnd;

		public int Maps;

		public double RatingSum;

		public int Kills;

		public int Deaths;

		public int Rounds;

		public int Damage;

		public int Kast;

		public int Hs;

		public int Mvp;

		public float Rating
		{
			get
			{
				if (Maps <= 0)
				{
					return 0f;
				}
				return (float)(RatingSum / (double)Maps);
			}
		}

		public float KD
		{
			get
			{
				if (Deaths <= 0)
				{
					return Kills;
				}
				return (float)Kills / (float)Deaths;
			}
		}

		public float Adr
		{
			get
			{
				if (Rounds <= 0)
				{
					return 0f;
				}
				return (float)Damage / (float)Rounds;
			}
		}

		public float KastPct
		{
			get
			{
				if (Rounds <= 0)
				{
					return 0f;
				}
				return 100f * (float)Kast / (float)Rounds;
			}
		}

		public float HsPct
		{
			get
			{
				if (Kills <= 0)
				{
					return 0f;
				}
				return 100f * (float)Hs / (float)Kills;
			}
		}
	}

	private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	internal static DateTime Today => new DateTime(GlobalValues.CurrentDate.Ticks).Date;

	internal static System.Collections.Generic.List<Club> Clubs()
	{
		System.Collections.Generic.List<Club> list = new System.Collections.Generic.List<Club>();
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
		try
		{
			foreach (MpSave.PlayerEntry item in MpSave.KnownPlayers())
			{
				if (!string.IsNullOrEmpty(item.Team) && !string.IsNullOrEmpty(item.Name))
				{
					dictionary[item.Team] = item.Name;
				}
			}
		}
		catch
		{
		}
		foreach (Human human in Session.Humans)
		{
			dictionary.TryGetValue(human.TeamId, out var value);
			list.Add(new Club
			{
				TeamId = human.TeamId,
				AcademyId = human.AcademyId,
				Manager = (string.IsNullOrEmpty(human.PlayerName) ? value : human.PlayerName),
				Online = true,
				Local = (human == Session.Local)
			});
		}
		foreach (string mainTeam in AbsentClubs.MainTeams)
		{
			if (!list.Any((Club c) => c.TeamId == mainTeam))
			{
				string academyId = null;
				try
				{
					DataTeam dataTeam = DataBase<DataTeams, DataTeam>.Get(mainTeam);
					academyId = ((dataTeam == null) ? null : Session.FindAcademy(dataTeam));
				}
				catch
				{
				}
				dictionary.TryGetValue(mainTeam, out var value2);
				list.Add(new Club
				{
					TeamId = mainTeam,
					AcademyId = academyId,
					Manager = value2,
					Online = false
				});
			}
		}
		foreach (Club item2 in list.ToList())
		{
			try
			{
				DataTeam dataTeam3 = (string.IsNullOrEmpty(item2.AcademyId) ? null : DataBase<DataTeams, DataTeam>.Get(item2.AcademyId));
				if (dataTeam3 != null && !dataTeam3.IsDisbanded && !list.Any((Club c) => c.TeamId == dataTeam3.Id))
				{
					list.Add(new Club
					{
						TeamId = dataTeam3.Id,
						ParentId = item2.TeamId,
						Manager = item2.Manager,
						Online = item2.Online,
						Local = item2.Local
					});
				}
			}
			catch
			{
			}
		}
		DateTime since = Today.AddDays(-365.0);
		System.Collections.Generic.List<VrsCore.Match> list2 = VrsCore.Matches(since);
		System.Collections.Generic.Dictionary<string, (int, string)> dictionary2 = Titles(list.Select((Club c) => c.TeamId), since);
		foreach (Club item3 in list)
		{
			item3.Name = VrsCore.TeamName(item3.TeamId);
			item3.Nick = item3.Name;
			item3.Standing = VrsCore.Standing(item3.TeamId);
			item3.Prize = VrsCore.Prize(item3.TeamId, since);
			foreach (VrsCore.Match item4 in list2)
			{
				if (item4.T1 == item3.TeamId)
				{
					if (item4.OneWon)
					{
						item3.Wins++;
					}
					else
					{
						item3.Losses++;
					}
				}
				else if (item4.T2 == item3.TeamId)
				{
					if (item4.OneWon)
					{
						item3.Losses++;
					}
					else
					{
						item3.Wins++;
					}
				}
			}
			if (dictionary2.TryGetValue(item3.TeamId, out var value3))
			{
				(item3.Titles, item3.LastTitle) = value3;
			}
			try
			{
				DataTeam dataTeam4 = DataBase<DataTeams, DataTeam>.Get(item3.TeamId);
				if (dataTeam4 == null)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(dataTeam4.Nick) && NewTeam.DisplayName(item3.TeamId) == null)
				{
					item3.Nick = dataTeam4.Nick;
				}
				Il2CppSystem.Collections.Generic.List<bool> recentSeriesResults = dataTeam4.RecentSeriesResults;
				int num = recentSeriesResults?.Count ?? 0;
				for (int num2 = Math.Max(0, num - 5); num2 < num; num2++)
				{
					item3.Form.Add(recentSeriesResults[num2]);
				}
				Il2CppSystem.Collections.Generic.List<DataPlayer> mainSquadPlayers = dataTeam4.GetMainSquadPlayers();
				float num3 = 0f;
				int num4 = 0;
				int num5 = 0;
				while (mainSquadPlayers != null && num5 < mainSquadPlayers.Count)
				{
					DataPlayer dataPlayer = mainSquadPlayers[num5];
					if (dataPlayer != null)
					{
						num3 += dataPlayer.Rating / 4f;
						num4++;
					}
					num5++;
				}
				item3.FiveStars = ((num4 > 0) ? (num3 / (float)num4) : 0f);
				item3.Squad = dataTeam4.FullSquad?.Count ?? 0;
			}
			catch
			{
			}
		}
		list.Sort(delegate(Club a, Club b)
		{
			int num7 = b.Standing.Points.CompareTo(a.Standing.Points);
			if (num7 != 0)
			{
				return num7;
			}
			int num8 = ((a.Standing.Place > 0) ? a.Standing.Place : int.MaxValue).CompareTo((b.Standing.Place > 0) ? b.Standing.Place : int.MaxValue);
			return (num8 == 0) ? string.CompareOrdinal(a.Name, b.Name) : num8;
		});
		for (int num6 = 0; num6 < list.Count; num6++)
		{
			list[num6].Rank = num6 + 1;
		}
		return list;
	}

	private static System.Collections.Generic.Dictionary<string, (int Count, string Last)> Titles(System.Collections.Generic.IEnumerable<string> teams, DateTime since)
	{
		System.Collections.Generic.Dictionary<string, (int, string)> dictionary = new System.Collections.Generic.Dictionary<string, (int, string)>(StringComparer.Ordinal);
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(teams, StringComparer.Ordinal);
		System.Collections.Generic.Dictionary<string, DateTime> dictionary2 = new System.Collections.Generic.Dictionary<string, DateTime>(StringComparer.Ordinal);
		try
		{
			if (!(Iamgri.CoreType("PlayerStatsData")?.GetField("_info", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary3))
			{
				return dictionary;
			}
			foreach (object value3 in dictionary3.Values)
			{
				if (value3 == null || !VrsCore.Get<bool>(value3, "Done"))
				{
					continue;
				}
				DateTime dateTime = VrsCore.Get<DateTime>(value3, "End");
				if (dateTime < since)
				{
					continue;
				}
				IDictionary dictionary4 = VrsCore.Get<IDictionary>(value3, "Places");
				if (dictionary4 == null)
				{
					continue;
				}
				foreach (DictionaryEntry item2 in dictionary4)
				{
					if (item2.Key is string text && item2.Value is int num && num == 1 && hashSet.Contains(text))
					{
						dictionary.TryGetValue(text, out var value);
						string item = value.Item2;
						if (!dictionary2.TryGetValue(text, out var value2) || dateTime > value2)
						{
							dictionary2[text] = dateTime;
							item = VrsCore.Get<string>(value3, "Name");
						}
						dictionary[text] = (value.Item1 + 1, item);
					}
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	internal static System.Collections.Generic.List<Clash> Clashes(System.Collections.Generic.List<Club> clubs, DateTime since)
	{
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(clubs.Select((Club c) => c.TeamId), StringComparer.Ordinal);
		System.Collections.Generic.Dictionary<string, Clash> dictionary = new System.Collections.Generic.Dictionary<string, Clash>(StringComparer.Ordinal);
		foreach (VrsCore.Match item in VrsCore.Matches(since))
		{
			if (item.T1 != item.T2 && hashSet.Contains(item.T1) && hashSet.Contains(item.T2))
			{
				string key = item.Id ?? (item.Date.Ticks + item.T1 + item.T2);
				dictionary[key] = new Clash
				{
					Id = item.Id,
					Date = item.Date,
					Event = item.EventName,
					T1 = item.T1,
					T2 = item.T2,
					OneWon = item.OneWon
				};
			}
		}
		if (hashSet.Count >= 2)
		{
			foreach (DataTournament item2 in RecentTournaments(Today.AddDays(-10.0)))
			{
				try
				{
					Il2CppSystem.Collections.Generic.Dictionary<string, TeamTournamentState> participants = item2.Participants;
					if (participants == null || hashSet.Count((string m) => participants.ContainsKey(m)) < 2 || item2.MatchIdList == null)
					{
						continue;
					}
					Il2CppSystem.Collections.Generic.HashSet<string>.Enumerator enumerator3 = item2.MatchIdList.GetEnumerator();
					while (enumerator3.MoveNext())
					{
						string current3 = enumerator3.Current;
						if (string.IsNullOrEmpty(current3) || dictionary.ContainsKey(current3))
						{
							continue;
						}
						DataMatch dataMatch = ChunkedStorage<MatchStorage, DataMatch>.Get(current3);
						if (dataMatch != null && dataMatch.IsMatchOver && dataMatch.Team1Score != dataMatch.Team2Score && hashSet.Contains(dataMatch.Team1Id) && hashSet.Contains(dataMatch.Team2Id))
						{
							DateTime date = new DateTime(dataMatch.Date.Ticks).Date;
							if (!(date < since))
							{
								dictionary[current3] = new Clash
								{
									Id = current3,
									Date = date,
									Event = item2.Name,
									T1 = dataMatch.Team1Id,
									T2 = dataMatch.Team2Id,
									S1 = dataMatch.Team1Score,
									S2 = dataMatch.Team2Score,
									OneWon = (dataMatch.Team1Score > dataMatch.Team2Score)
								};
							}
						}
					}
				}
				catch
				{
				}
			}
		}
		System.Collections.Generic.List<Clash> list = dictionary.Values.ToList();
		foreach (Clash item3 in list)
		{
			if (item3.S1 != 0 || item3.S2 != 0 || string.IsNullOrEmpty(item3.Id))
			{
				continue;
			}
			try
			{
				DataMatch dataMatch2 = ChunkedStorage<MatchStorage, DataMatch>.Get(item3.Id);
				if (dataMatch2 != null && dataMatch2.Team1Id == item3.T1)
				{
					item3.S1 = dataMatch2.Team1Score;
					item3.S2 = dataMatch2.Team2Score;
				}
			}
			catch
			{
			}
		}
		list.Sort((Clash a, Clash b) => b.Date.CompareTo(a.Date));
		return list;
	}

	private static System.Collections.Generic.List<DataTournament> RecentTournaments(DateTime since)
	{
		System.Collections.Generic.List<DataTournament> list = new System.Collections.Generic.List<DataTournament>();
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
		try
		{
			Il2CppSystem.Collections.Generic.IReadOnlyList<DataTournament> activeTournaments = DataTournaments.ActiveTournaments;
			int num = activeTournaments?.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataTournament>>().Count ?? 0;
			for (int i = 0; i < num; i++)
			{
				DataTournament dataTournament = activeTournaments[i];
				if (dataTournament != null && hashSet.Add(dataTournament.Id))
				{
					list.Add(dataTournament);
				}
			}
		}
		catch
		{
		}
		try
		{
			if (Iamgri.CoreType("PlayerStatsData")?.GetField("_info", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary)
			{
				foreach (object value in dictionary.Values)
				{
					string text = VrsCore.Get<string>(value, "Id");
					if (!string.IsNullOrEmpty(text) && !(VrsCore.Get<DateTime>(value, "End") < since) && hashSet.Add(text))
					{
						DataTournament dataTournament2 = ChunkedStorage<DataTournaments, DataTournament>.Get(text);
						if (dataTournament2 != null)
						{
							list.Add(dataTournament2);
						}
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	internal static System.Collections.Generic.List<Upcoming> Events(System.Collections.Generic.List<Club> clubs)
	{
		System.Collections.Generic.Dictionary<string, Upcoming> dictionary = new System.Collections.Generic.Dictionary<string, Upcoming>(StringComparer.Ordinal);
		DateTime today = Today;
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(clubs.Select((Club club) => club.TeamId), StringComparer.Ordinal);
		try
		{
			if (Iamgri.CoreType("Invites")?.GetField("_recs", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary2)
			{
				foreach (DictionaryEntry item4 in dictionary2)
				{
					if (!(item4.Key is string id))
					{
						continue;
					}
					IDictionary dictionary3 = VrsCore.Get<IDictionary>(item4.Value, "St");
					if (dictionary3 == null)
					{
						continue;
					}
					bool flag = VrsCore.Get<bool>(item4.Value, "Closed");
					foreach (string item5 in hashSet)
					{
						if (dictionary3.Contains(item5) && dictionary3[item5] is char c)
						{
							string text = c switch
							{
								'A' => "plays", 
								'Q' => "qualified", 
								'R' => flag ? "registered" : "applied", 
								'P' => "invited, to answer", 
								'I' => "invited to register", 
								_ => null, 
							};
							if (text != null)
							{
								EventOf(dictionary, id, today)?.Who.Add((item5, text));
							}
						}
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			Il2CppSystem.Collections.Generic.IReadOnlyList<DataTournament> activeTournaments = DataTournaments.ActiveTournaments;
			int num = activeTournaments?.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataTournament>>().Count ?? 0;
			for (int num2 = 0; num2 < num; num2++)
			{
				DataTournament dataTournament = activeTournaments[num2];
				if (dataTournament == null)
				{
					continue;
				}
				foreach (string item3 in hashSet)
				{
					try
					{
						if (dataTournament.IsActiveParticipant(item3))
						{
							Upcoming upcoming = EventOf(dictionary, dataTournament.Id, today);
							if (upcoming != null && !upcoming.Who.Any(((string Team, string Status) w) => w.Team == item3))
							{
								upcoming.Who.Add((item3, "plays"));
							}
						}
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		System.Collections.Generic.List<Upcoming> list = dictionary.Values.Where((Upcoming u) => u != null && u.Who.Count > 0).ToList();
		list.Sort((Upcoming a, Upcoming b) => (!(a.Start == b.Start)) ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Name, b.Name));
		return list;
	}

	private static Upcoming EventOf(System.Collections.Generic.Dictionary<string, Upcoming> seen, string id, DateTime today)
	{
		if (seen.TryGetValue(id, out var value))
		{
			return value;
		}
		seen[id] = null;
		try
		{
			DataTournament dataTournament = ChunkedStorage<DataTournaments, DataTournament>.Get(id);
			if (dataTournament == null || dataTournament.State == TournamentState.Finished)
			{
				return null;
			}
			DateTime date = new DateTime(dataTournament.DateEnd.Ticks).Date;
			if (date < today)
			{
				return null;
			}
			DateTime date2 = new DateTime(dataTournament.DateStart.Ticks).Date;
			return seen[id] = new Upcoming
			{
				Id = id,
				Name = (dataTournament.Name ?? id),
				Tier = TierName((int)dataTournament.Tier),
				Start = date2,
				End = date,
				Lan = dataTournament.IsLan,
				Running = (dataTournament.State == TournamentState.InProgress || date2 <= today),
				Prize = dataTournament.PrizeFund
			};
		}
		catch
		{
			return null;
		}
	}

	internal static string TierName(int tier)
	{
		return tier switch
		{
			0 => "Tier 1", 
			1 => "Tier 2", 
			2 => "Major", 
			3 => "Tier 3", 
			4 => "Tier 4", 
			_ => "", 
		};
	}

	internal static System.Collections.Generic.List<Move> Moves(System.Collections.Generic.List<Club> clubs, DateTime since, int max)
	{
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
		foreach (Club club in clubs)
		{
			dictionary[club.TeamId] = club.Main;
			if (!string.IsNullOrEmpty(club.AcademyId))
			{
				dictionary[club.AcademyId] = club.Main;
			}
		}
		DateTime today = Today;
		System.Collections.Generic.List<Move> list = new System.Collections.Generic.List<Move>();
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
		try
		{
			Il2CppSystem.Collections.Generic.IReadOnlyList<DataPlayer> list2 = DataBase<DataPlayers, DataPlayer>.List;
			int num = list2?.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataPlayer>>().Count ?? 0;
			for (int i = 0; i < num; i++)
			{
				DataPlayer dataPlayer = list2[i];
				Il2CppSystem.Collections.Generic.List<ContractOffer> list3 = dataPlayer?.Contract?.History;
				if (list3 == null)
				{
					continue;
				}
				for (int j = 0; j < list3.Count; j++)
				{
					ContractOffer contractOffer = list3[j];
					if (contractOffer == null)
					{
						continue;
					}
					string text = contractOffer.TeamOutput ?? "";
					string text2 = contractOffer.TeamInput ?? "";
					if (!(text == text2) && (dictionary.ContainsKey(text) || dictionary.ContainsKey(text2)) && (!dictionary.TryGetValue(text, out var value) || !dictionary.TryGetValue(text2, out var value2) || !(value == value2)))
					{
						DateTime date = new DateTime(contractOffer.TransferDate.Ticks).Date;
						if (!(date < since) && !(date > today) && hashSet.Add(dataPlayer.Id + "|" + date.Ticks + "|" + text2))
						{
							list.Add(new Move
							{
								Date = date,
								Nick = dataPlayer.Nick,
								From = text,
								To = text2,
								Price = contractOffer.TransferPrice,
								Loan = (contractOffer.TypeContract == TypeContract.LOAN)
							});
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Info("Player area: moves - " + ex.GetBaseException().Message);
		}
		list.Sort((Move a, Move b) => b.Date.CompareTo(a.Date));
		if (list.Count > max)
		{
			list.RemoveRange(max, list.Count - max);
		}
		System.Collections.Generic.List<Move> list4 = new System.Collections.Generic.List<Move>();
		try
		{
			if (Iamgri.CoreType("PreContracts")?.GetField("_recs", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary2)
			{
				foreach (object value3 in dictionary2.Values)
				{
					string text3 = VrsCore.Get<string>(value3, "Buyer") ?? "";
					string text4 = VrsCore.Get<string>(value3, "Seller") ?? "";
					DateTime date2 = VrsCore.Get<DateTime>(value3, "Date").Date;
					if ((dictionary.ContainsKey(text3) || dictionary.ContainsKey(text4)) && !(date2 < today))
					{
						list4.Add(new Move
						{
							Date = date2,
							Nick = VrsCore.Nick(VrsCore.Get<string>(value3, "Player")),
							From = text4,
							To = text3,
							Agreed = true
						});
					}
				}
			}
		}
		catch
		{
		}
		list4.Sort((Move a, Move b) => a.Date.CompareTo(b.Date));
		list4.AddRange(list);
		return list4;
	}

	internal static System.Collections.Generic.List<PlayerRow> Players(System.Collections.Generic.List<Club> clubs, DateTime since)
	{
		System.Collections.Generic.List<PlayerRow> list = new System.Collections.Generic.List<PlayerRow>();
		System.Collections.Generic.Dictionary<string, PlayerRow> dictionary = new System.Collections.Generic.Dictionary<string, PlayerRow>(StringComparer.Ordinal);
		_ = Today;
		foreach (Club club2 in clubs)
		{
			Club club = club2;
			Add(club.TeamId, club.IsAcademy);
			void Add(string teamId, bool academy)
			{
				try
				{
					DataTeam dt = DataBase<DataTeams, DataTeam>.Get(teamId);
					Il2CppSystem.Collections.Generic.List<DataPlayer> list3 = dt?.GetAllPlayers();
					int num2 = 0;
					while (list3 != null && num2 < list3.Count)
					{
						DataPlayer dataPlayer = list3[num2];
						if (dataPlayer != null && !dataPlayer.Retired && !string.IsNullOrEmpty(dataPlayer.Id) && !dictionary.ContainsKey(dataPlayer.Id))
						{
							PlayerRow playerRow = new PlayerRow
							{
								Id = dataPlayer.Id,
								Nick = dataPlayer.Nick,
								Club = teamId,
								ClubName = (club.Name ?? VrsCore.TeamName(teamId)),
								Academy = academy
							};
							try
							{
								playerRow.Role = Role(dataPlayer);
								playerRow.Age = dataPlayer.Age;
								playerRow.Stars = dataPlayer.Rating / 4f;
								playerRow.PotentialStars = dataPlayer.Potential / 4f;
								playerRow.Form = dataPlayer.Form;
								playerRow.IsMain = dt?.MainSquad != null && dt.MainSquad.Contains(dataPlayer.Id);
								MemberContract contract = dataPlayer.Contract;
								if (contract != null)
								{
									playerRow.Salary = contract.Salary;
									playerRow.ContractEnd = new DateTime(contract.EndDate.Ticks).Date;
								}
							}
							catch
							{
							}
							dictionary[dataPlayer.Id] = playerRow;
							list.Add(playerRow);
						}
						num2++;
					}
				}
				catch
				{
				}
			}
		}
		try
		{
			if (Iamgri.CoreType("PlayerStatsData")?.GetField("_players", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary2)
			{
				foreach (PlayerRow item in list)
				{
					if (!dictionary2.Contains(item.Id))
					{
						continue;
					}
					IList list2 = VrsCore.Get<IList>(dictionary2[item.Id], "Evs");
					if (list2 == null)
					{
						continue;
					}
					foreach (object item2 in list2)
					{
						int num = VrsCore.Get<int>(item2, "Maps");
						if (num > 0 && !(VrsCore.Get<DateTime>(item2, "End") < since))
						{
							item.Maps += num;
							item.RatingSum += VrsCore.Get<float>(item2, "RatingSum");
							item.Kills += VrsCore.Get<int>(item2, "Kills");
							item.Deaths += VrsCore.Get<int>(item2, "Deaths");
							item.Rounds += VrsCore.Get<int>(item2, "Rounds");
							item.Damage += VrsCore.Get<int>(item2, "Damage");
							item.Kast += VrsCore.Get<int>(item2, "Kast");
							item.Hs += VrsCore.Get<int>(item2, "Hs");
							item.Mvp += VrsCore.Get<int>(item2, "Mvp");
						}
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	internal static bool StatsReady()
	{
		try
		{
			object obj = Iamgri.CoreType("PlayerStatsData")?.GetField("Ready", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
			bool flag = default(bool);
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		}
		catch
		{
			return false;
		}
	}

	internal sealed class TransferBalance
	{
		public string TeamId;
		public long Spent;
		public long Earned;
		public long Net => Earned - Spent;
	}

	internal sealed class YearChampion
	{
		public int Year;
		public string TeamId;
		public int Titles;
		public long Prize;
	}

	internal static System.Collections.Generic.Dictionary<string, TransferBalance> TransferBalances(System.Collections.Generic.List<Club> clubs)
	{
		System.Collections.Generic.Dictionary<string, TransferBalance> map = new System.Collections.Generic.Dictionary<string, TransferBalance>(StringComparer.Ordinal);
		System.Collections.Generic.Dictionary<string, string> ownerMain = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
		foreach (Club c in clubs)
		{
			if (!c.IsAcademy)
			{
				map[c.TeamId] = new TransferBalance { TeamId = c.TeamId };
			}
			ownerMain[c.TeamId] = c.Main;
			if (!string.IsNullOrEmpty(c.AcademyId))
			{
				ownerMain[c.AcademyId] = c.Main;
			}
		}
		try
		{
			System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
			Il2CppSystem.Collections.Generic.IReadOnlyList<DataPlayer> players = DataBase<DataPlayers, DataPlayer>.List;
			int count = players?.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataPlayer>>().Count ?? 0;
			for (int i = 0; i < count; i++)
			{
				DataPlayer p = players[i];
				Il2CppSystem.Collections.Generic.List<ContractOffer> hist = p?.Contract?.History;
				if (hist == null) continue;
				for (int j = 0; j < hist.Count; j++)
				{
					ContractOffer o = hist[j];
					if (o == null || o.TransferPrice <= 0) continue;
					string from = o.TeamOutput ?? "";
					string to = o.TeamInput ?? "";
					if (from == to) continue;
					bool fromHuman = ownerMain.TryGetValue(from, out string fromMain);
					bool toHuman = ownerMain.TryGetValue(to, out string toMain);
					if (!fromHuman && !toHuman) continue;
					if (fromHuman && toHuman && fromMain == toMain) continue;
					if (!seen.Add($"{p.Id}|{o.TransferDate.Ticks}|{from}|{to}|{o.TransferPrice}")) continue;
					if (toHuman && map.TryGetValue(toMain, out TransferBalance tbIn))
					{
						tbIn.Spent += o.TransferPrice;
					}
					if (fromHuman && map.TryGetValue(fromMain, out TransferBalance tbOut))
					{
						tbOut.Earned += o.TransferPrice;
					}
				}
			}
		}
		catch
		{
		}
		return map;
	}

	internal static System.Collections.Generic.List<YearChampion> YearlyChampions(System.Collections.Generic.List<Club> mains)
	{
		System.Collections.Generic.List<YearChampion> result = new System.Collections.Generic.List<YearChampion>();
		System.Collections.Generic.HashSet<string> teamSet = new System.Collections.Generic.HashSet<string>(mains.Select((Club c) => c.TeamId), StringComparer.Ordinal);
		if (teamSet.Count == 0)
		{
			return result;
		}
		try
		{
			if (!(Iamgri.CoreType("PlayerStatsData")?.GetField("_info", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dict))
			{
				return result;
			}
			System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, (int Titles, long Prize)>> byYear =
				new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, (int, long)>>();
			foreach (object ev in dict.Values)
			{
				if (ev == null || !VrsCore.Get<bool>(ev, "Done")) continue;
				DateTime end = VrsCore.Get<DateTime>(ev, "End");
				if (end.Year < 2026) continue;
				IDictionary places = VrsCore.Get<IDictionary>(ev, "Places");
				if (places == null) continue;
				long fund = 0;
				try
				{
					string evId = VrsCore.Get<string>(ev, "Id");
					DataTournament t = string.IsNullOrEmpty(evId) ? null : ChunkedStorage<DataTournaments, DataTournament>.Get(evId);
					if (t != null) fund = t.PrizeFund;
				}
				catch
				{
				}
				foreach (DictionaryEntry de in places)
				{
					if (!(de.Key is string tid) || !teamSet.Contains(tid) || !(de.Value is int place)) continue;
					if (!byYear.TryGetValue(end.Year, out var teams))
					{
						teams = (byYear[end.Year] = new System.Collections.Generic.Dictionary<string, (int, long)>(StringComparer.Ordinal));
					}
					teams.TryGetValue(tid, out var cur);
					int addTitle = (place == 1) ? 1 : 0;
					long addPrize = (place == 1) ? (fund / 2) : ((place == 2) ? (fund / 5) : 0);
					teams[tid] = (cur.Titles + addTitle, cur.Prize + addPrize);
				}
			}
			foreach (var kv in byYear.OrderByDescending((System.Collections.Generic.KeyValuePair<int, System.Collections.Generic.Dictionary<string, (int Titles, long Prize)>> x) => x.Key))
			{
				var best = kv.Value
					.OrderByDescending((System.Collections.Generic.KeyValuePair<string, (int Titles, long Prize)> x) => x.Value.Titles)
					.ThenByDescending((System.Collections.Generic.KeyValuePair<string, (int Titles, long Prize)> x) => x.Value.Prize)
					.FirstOrDefault();
				if (!string.IsNullOrEmpty(best.Key))
				{
					result.Add(new YearChampion
					{
						Year = kv.Key,
						TeamId = best.Key,
						Titles = best.Value.Titles,
						Prize = best.Value.Prize
					});
				}
			}
		}
		catch
		{
		}
		return result;
	}

	internal static (int Count, string Nearest) EventsInNextDays(System.Collections.Generic.List<Upcoming> events, string teamId, int days)
	{
		if (events == null || string.IsNullOrEmpty(teamId)) return (0, null);
		DateTime today = Today;
		DateTime limit = today.AddDays(days);
		int count = 0;
		string nearest = null;
		foreach (Upcoming e in events)
		{
			if (e == null || e.Start > limit || e.End < today) continue;
			if (e.Who.Any(((string Team, string Status) w) => w.Team == teamId))
			{
				count++;
				if (nearest == null) nearest = e.Name;
			}
		}
		return (count, nearest);
	}

	internal static float AverageAge(string teamId)
	{
		try
		{
			DataTeam team = DataBase<DataTeams, DataTeam>.Get(teamId);
			Il2CppSystem.Collections.Generic.List<DataPlayer> squad = team?.GetMainSquadPlayers();
			if (squad == null || squad.Count == 0) return 0f;
			int sum = 0;
			int n = 0;
			for (int i = 0; i < squad.Count; i++)
			{
				DataPlayer p = squad[i];
				if (p != null && p.Age > 0)
				{
					sum += p.Age;
					n++;
				}
			}
			return (n > 0) ? ((float)sum / (float)n) : 0f;
		}
		catch
		{
			return 0f;
		}
	}

	private static string Role(DataPlayer p)
	{
		string text = p.MainRole switch
		{
			PlayerMainRole.AWPer => "AWPer", 
			PlayerMainRole.Rifler => "Rifler", 
			_ => "", 
		};
		if (p.IsIGL)
		{
			text = ((text.Length > 0) ? (text + " • IGL") : "IGL");
		}
		return text;
	}
}
