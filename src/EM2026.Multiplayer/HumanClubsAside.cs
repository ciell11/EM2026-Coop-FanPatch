using System;
using System.Collections.Generic;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

internal static class HumanClubsAside
{
	private static Il2CppSystem.Collections.Generic.List<DataTeam> _teams;

	private static Il2CppSystem.Collections.Generic.List<DataPlayer> _players;

	private static readonly System.Collections.Generic.List<(int Index, DataTeam Team)> _hiddenTeams = new System.Collections.Generic.List<(int, DataTeam)>();

	private static readonly System.Collections.Generic.List<(int Index, DataPlayer Player)> _hiddenPlayers = new System.Collections.Generic.List<(int, DataPlayer)>();

	private static int _teamCount = -1;

	private static int _playerCount = -1;

	private static Human _kept;

	public static bool Active { get; private set; }

	public static int Times { get; private set; }

	public static void NewDay()
	{
		_teamCount = (_playerCount = -1);
		Times = 0;
	}

	public static void Forget()
	{
		_teamCount = (_playerCount = -1);
	}

	public static void Set(bool aside)
	{
		if (aside != Active)
		{
			if (aside)
			{
				Hide();
			}
			else
			{
				Restore();
			}
		}
	}

	public static void Keep(Human h)
	{
		if (Active)
		{
			Restore();
		}
		_kept = h;
		_teamCount = (_playerCount = -1);
		Hide();
	}

	private static void Hide()
	{
		if (!Session.Active || (Session.Humans.Count < 2 && !AbsentClubs.Any))
		{
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.List<DataTeam> list = DataBase<DataTeams, DataTeam>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataTeam>>();
			Il2CppSystem.Collections.Generic.List<DataPlayer> list2 = DataBase<DataPlayers, DataPlayer>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataPlayer>>();
			if (list != null && list2 != null)
			{
				if (_teams == null || _players == null || !(list.Pointer == _teams.Pointer) || !(list2.Pointer == _players.Pointer) || list.Count != _teamCount || list2.Count != _playerCount)
				{
					Find(list, list2);
				}
				for (int num = _hiddenTeams.Count - 1; num >= 0; num--)
				{
					list.RemoveAt(_hiddenTeams[num].Index);
				}
				for (int num2 = _hiddenPlayers.Count - 1; num2 >= 0; num2--)
				{
					list2.RemoveAt(_hiddenPlayers[num2].Index);
				}
				Active = true;
				Times++;
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Setting the humans' clubs aside", ex);
		}
	}

	private static void Find(Il2CppSystem.Collections.Generic.List<DataTeam> teams, Il2CppSystem.Collections.Generic.List<DataPlayer> players)
	{
		_teams = teams;
		_players = players;
		_teamCount = teams.Count;
		_playerCount = players.Count;
		_hiddenTeams.Clear();
		_hiddenPlayers.Clear();
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
		foreach (Human human in Session.Humans)
		{
			if (!((_kept != null) ? (human == _kept) : human.IsAnchor))
			{
				if (!string.IsNullOrEmpty(human.TeamId))
				{
					hashSet.Add(human.TeamId);
				}
				if (!string.IsNullOrEmpty(human.AcademyId))
				{
					hashSet.Add(human.AcademyId);
				}
			}
		}
		foreach (string allTeam in AbsentClubs.AllTeams)
		{
			hashSet.Add(allTeam);
		}
		System.Collections.Generic.HashSet<IntPtr> hashSet2 = new System.Collections.Generic.HashSet<IntPtr>();
		for (int i = 0; i < teams.Count; i++)
		{
			DataTeam dataTeam = teams[i];
			if (dataTeam == null || !hashSet.Contains(dataTeam.Id))
			{
				continue;
			}
			_hiddenTeams.Add((i, dataTeam));
			Il2CppSystem.Collections.Generic.List<DataPlayer> allPlayers = dataTeam.GetAllPlayers();
			int num = 0;
			while (allPlayers != null && num < allPlayers.Count)
			{
				if (allPlayers[num] != null)
				{
					hashSet2.Add(allPlayers[num].Pointer);
				}
				num++;
			}
		}
		for (int j = 0; j < players.Count; j++)
		{
			if (hashSet2.Count <= 0)
			{
				break;
			}
			DataPlayer dataPlayer = players[j];
			if (dataPlayer != null && hashSet2.Contains(dataPlayer.Pointer))
			{
				_hiddenPlayers.Add((j, dataPlayer));
			}
		}
	}

	private static void Restore()
	{
		Active = false;
		try
		{
			Il2CppSystem.Collections.Generic.List<DataTeam> teams = DataBase<DataTeams, DataTeam>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataTeam>>();
			if (teams != null && _hiddenTeams.Count > 0 && !Back(teams, _teams, _teamCount - _hiddenTeams.Count, _hiddenTeams[0].Team.Pointer, (int i) => teams[i]?.Pointer ?? IntPtr.Zero))
			{
				foreach (var (val, item) in _hiddenTeams)
				{
					teams.Insert(Math.Min(val, teams.Count), item);
				}
			}
			Il2CppSystem.Collections.Generic.List<DataPlayer> players = DataBase<DataPlayers, DataPlayer>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataPlayer>>();
			if (players == null || _hiddenPlayers.Count <= 0 || Back(players, _players, _playerCount - _hiddenPlayers.Count, _hiddenPlayers[0].Player.Pointer, (int i) => players[i]?.Pointer ?? IntPtr.Zero))
			{
				return;
			}
			foreach (var (val2, item2) in _hiddenPlayers)
			{
				players.Insert(Math.Min(val2, players.Count), item2);
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Putting the humans' clubs back", ex);
		}
	}

	private static bool Back<T>(Il2CppSystem.Collections.Generic.List<T> now, Il2CppSystem.Collections.Generic.List<T> then, int expected, IntPtr first, Func<int, IntPtr> at)
	{
		if (then != null && now.Pointer == then.Pointer && now.Count == expected)
		{
			return false;
		}
		_teamCount = (_playerCount = -1);
		for (int i = 0; i < now.Count; i++)
		{
			if (at(i) == first)
			{
				MpLog.Event("iamgri", "a list was rebuilt while the humans' clubs were set aside");
				return true;
			}
		}
		return false;
	}
}
