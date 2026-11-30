using System;
using System.Collections.Generic;

namespace EM2026.Multiplayer.Net;

public interface ILockstepGame
{
	bool RejoinReloadsEveryone => false;

	void Apply(Command c);

	AdvanceResult Advance(int day);

	void OnStarted(IReadOnlyList<string> humans, int localSlot);

	void OnDesync(int day, string detail);

	void OnStatus(string text);

	string CurrentSaveId();

	void FlushLocal();

	string StateDump(int day);

	void OnPeerState(int slot, int day, string packed);

	string CareerManifest();

	byte[] CareerArchive();

	void OnResync();

	void OnRejoined(int slot);

	void OnLobby()
	{
	}

	void OnStarting()
	{
	}

	void OnPickTeam(IReadOnlyList<string> taken, string note)
	{
	}

	IReadOnlyList<(int Slot, string Match)> MatchesToPlay()
	{
		return Array.Empty<(int, string)>();
	}

	void OnNewMatch()
	{
	}

	string DayPlan()
	{
		return null;
	}

	void OnDayPlan(string plan)
	{
	}

	void OnScrim3D(int slot, string payload)
	{
	}
}
