using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace EM2026.Multiplayer;

public static class MatchCommands
{
	private static readonly HashSet<string> _sent = new HashSet<string>();

	private static string _playWhenAllowed;

	public static bool AnyPending
	{
		get
		{
			if (_sent.Count <= 0 && CommandBus.OrderedPending <= 0)
			{
				return _playWhenAllowed != null;
			}
			return true;
		}
	}

	public static void Play(DataMatch match)
	{
		if (match == null || match.IsMatchOver)
		{
			return;
		}
		Human current = Context.Current;
		if (current == null)
		{
			return;
		}
		if (!CommandBus.ActingAllowed())
		{
			if (!(_playWhenAllowed == match.Id))
			{
				_playWhenAllowed = match.Id;
				MpLog.Event("held", "play match " + match.Id);
				CommandBus.Held?.Invoke("play match");
			}
		}
		else if (!_sent.Contains(match.Id))
		{
			Command c = new Command
			{
				Day = MpLog.Day,
				Slot = current.Slot,
				Op = "playmatch",
				Data = match.Id
			};
			CommandBus.Issue(c);
			if (CommandBus.HostOrders != null && CommandBus.HostOrders())
			{
				_sent.Add(match.Id);
				MpLog.Message("[MP] Your match is being played...");
			}
			else
			{
				CommandBus.Apply(c);
			}
			CloseMatchWindows();
		}
	}

	internal static void PlayWaiting()
	{
		if (_playWhenAllowed == null || !CommandBus.ActingAllowed())
		{
			return;
		}
		string playWhenAllowed = _playWhenAllowed;
		_playWhenAllowed = null;
		try
		{
			DataMatch dataMatch = ChunkedStorage<MatchStorage, DataMatch>.Get(playWhenAllowed);
			if (dataMatch != null && !dataMatch.IsMatchOver)
			{
				Play(dataMatch);
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Playing the match asked for while waiting", ex);
		}
	}

	internal static void ResetSession()
	{
		_sent.Clear();
		_playWhenAllowed = null;
		CommandBus.OrderedPending = 0;
	}

	internal static void Played(string matchId)
	{
		_sent.Remove(matchId);
	}

	internal static bool Sent(string matchId)
	{
		return _sent.Contains(matchId);
	}

	internal static void CloseMatchWindows()
	{
		try
		{
			Il2CppReferenceArray<UnityEngine.Object> il2CppReferenceArray = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<PopupStartDebugMatch>(), FindObjectsInactive.Exclude, FindObjectsSortMode.None);
			int num = 0;
			while (il2CppReferenceArray != null && num < il2CppReferenceArray.Length)
			{
				il2CppReferenceArray[num].Cast<PopupStartDebugMatch>().Close();
				num++;
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Closing match windows", ex);
		}
	}

	internal static void Apply(Command c)
	{
		DataMatch dataMatch = ChunkedStorage<MatchStorage, DataMatch>.Get(c.Data) ?? throw new InvalidOperationException("Not found on this PC: match " + c.Data);
		Played(c.Data);
		if (dataMatch.IsMatchOver)
		{
			MpLog.Event("match-already-played", c.Data);
			return;
		}
		Iamgri.ForgetQuickMatchMark();
		Iamgri.PrepareForMatch();
		BetterCoopGuard.ClearBetterCaches();
		CommandBus.SeedFor(c);
		Human human = (HumanMatches.Involves(dataMatch, Context.Current) ? Context.Current : (HumanMatches.Resolver(dataMatch) ?? Context.Current));
		using (Context.Enter(human))
		{
			MatchesEngine.PrepareSquadsForMatch(dataMatch);
			SeriesResult series = MatchesEngine.ResolveSeries(dataMatch);
			MatchesEngine.Instance.EndMatch(dataMatch, series);
		}
		Human human2 = HumanMatches.Opponent(dataMatch, human);
		if (human2 != null)
		{
			using (Context.Enter(human2))
			{
				MatchesEngine.Instance.ApplyMapTrainingProgress(dataMatch);
			}
		}
		MpLog.Event("human-match", $"{dataMatch.Id} {dataMatch.Team1Id} {dataMatch.Team1Score}-{dataMatch.Team2Score} {dataMatch.Team2Id}");
		if (human == Session.Local || human2 == Session.Local)
		{
			CloseMatchWindows();
		}
		if (human2 != null && human2 == Session.Local)
		{
			MpGame.Notice($"{NewTeam.Shown(human.TeamId)} played your match: {NewTeam.Shown(dataMatch.Team1Id)} {dataMatch.Team1Score}-{dataMatch.Team2Score} {NewTeam.Shown(dataMatch.Team2Id)}.");
		}
	}
}
