using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

public static class CommandBus
{
	public static System.Action<Command> Sent;

	public static System.Func<bool> CanAct;

	public static System.Action<string> Refused;

	public static System.Func<bool> HostOrders;

	private static readonly System.Collections.Generic.List<(MethodBase Method, object Instance, object[] Args, int Day)> _held = new System.Collections.Generic.List<(MethodBase, object, object[], int)>();

	public static System.Action<string> Held;

	private static long _localCounter;

	internal static readonly System.Collections.Generic.Dictionary<string, MethodBase> Methods = new System.Collections.Generic.Dictionary<string, MethodBase>();

	public const int Stream = 14;

	private static readonly bool KeepArrivalIndexes = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-test-reset-arrival-indexes") < 0;

	private static readonly bool KeepBusyIndex = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-test-keep-busy-index") >= 0;

	internal static int OrderedPending;

	internal static bool OrderedCameBack;

	public static bool HasHeld => _held.Count > 0;

	public static bool Applying { get; private set; }

	public static string ApplyingMethod { get; private set; }

	internal static bool ActingAllowed()
	{
		if (CanAct != null)
		{
			return CanAct();
		}
		return true;
	}

	internal static void Hold(MethodBase method, object instance, object[] args, bool quiet = false)
	{
		foreach (var item in _held)
		{
			if (item.Method == method && SameValue(item.Instance, instance) && SameArgs(item.Args, args))
			{
				return;
			}
		}
		_held.Add((method, instance, (args == null) ? null : ((object[])args.Clone()), MpLog.Day));
		MpLog.Event(quiet ? "held-for-match" : "held", Key(method));
		if (!quiet)
		{
			Held?.Invoke(Key(method));
		}
	}

	private static bool SameArgs(object[] a, object[] b)
	{
		if (a == null || b == null)
		{
			return a == b;
		}
		if (a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (!SameValue(a[i], b[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool SameValue(object x, object y)
	{
		if (x is Il2CppObjectBase il2CppObjectBase && y is Il2CppObjectBase il2CppObjectBase2)
		{
			return il2CppObjectBase.Pointer == il2CppObjectBase2.Pointer;
		}
		return object.Equals(x, y);
	}

	public static void ResetSession()
	{
		_held.Clear();
	}

	public static void RunHeld()
	{
		if (_held.Count == 0 || !ActingAllowed() || MatchCommands.AnyPending)
		{
			return;
		}
		System.Collections.Generic.List<(MethodBase, object, object[], int)> list = new System.Collections.Generic.List<(MethodBase, object, object[], int)>(_held);
		_held.Clear();
		foreach (var item in list)
		{
			if (item.Item4 != MpLog.Day)
			{
				MpLog.Event("held-dropped", Key(item.Item1) + " (the day moved on)");
				continue;
			}
			if (AlreadyInTheTalk(item.Item1, item.Item3))
			{
				MpLog.Event("held-dropped", Key(item.Item1) + " (that line is already in the talk)");
				continue;
			}
			try
			{
				item.Item1.Invoke(item.Item2, item.Item3);
				MpLog.Event("held-done", Key(item.Item1));
			}
			catch (System.Exception ex)
			{
				MpLog.Error("Held action " + Key(item.Item1), ex.GetBaseException());
			}
		}
	}

	private static bool AlreadyInTheTalk(MethodBase method, object[] args)
	{
		try
		{
			if (method.DeclaringType != typeof(TalkEventEngine) || method.Name != "CreateMessage" || args == null || args.Length < 3)
			{
				return false;
			}
			if (!(args[0] is DataTalk dataTalk) || !(args[1] is int num) || !(args[2] is string text))
			{
				return false;
			}
			Il2CppSystem.Collections.Generic.List<TalkMessage> messages = dataTalk.Messages;
			int num2 = ((messages == null) ? (-1) : (messages.Count - 1));
			while (num2 >= 0 && num2 >= messages.Count - 4)
			{
				TalkMessage talkMessage = messages[num2];
				if (talkMessage != null && talkMessage.IdDialog == num && talkMessage.Message != null && talkMessage.Message.Id == text)
				{
					return true;
				}
				num2--;
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Info("Held talk line check: " + ex.GetBaseException().Message);
		}
		return false;
	}

	public static string Key(MethodBase m)
	{
		return $"{m.DeclaringType?.Name}.{m.Name}({string.Join(",", from p in m.GetParameters()
			select p.ParameterType.Name)})";
	}

	internal static void Register(MethodBase m)
	{
		Methods[Key(m)] = m;
	}

	public static void SeedFor(Command c)
	{
		Il2CppSystem.DateTime currentDate = GlobalValues.CurrentDate;
		int num = MyRandom.DaySeed(GlobalValues.WorldSeed, currentDate, 14) ^ (c.Slot * 625341585) ^ (int)(c.Local * 2654435761u);
		MyRandom.SetSeed(num, MyRandom.DayIdTag(currentDate, 14));
		MatchAIGenerator.SetSeed(num * 1540483477 + 47);
		Iamgri.Seed(num * 214013 + 2531011);
		ForgetOddsCaches();
	}

	internal static void ForgetOddsCaches()
	{
		try
		{
			SlotController.InvalidateMatchOddsDailyCaches();
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Resetting the odds caches", ex);
		}
		try
		{
			DataTeams.InvalidateMaxErsCache();
		}
		catch (System.Exception ex2)
		{
			MpLog.Error("Resetting the ranking cache", ex2);
		}
		try
		{
			Il2CppSystem.Collections.Generic.IReadOnlyList<DataTeam> list = DataBase<DataTeams, DataTeam>.List;
			int count = list.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataTeam>>().Count;
			for (int i = 0; i < count; i++)
			{
				DataTeam dataTeam = list[i];
				if (dataTeam != null)
				{
					dataTeam._isRating3CacheValid = false;
				}
			}
		}
		catch (System.Exception ex3)
		{
			MpLog.Error("Resetting the clubs' squad ratings", ex3);
		}
		try
		{
			PrestigeCalculator.InvalidateLeagueMaxima();
		}
		catch (System.Exception ex4)
		{
			MpLog.Error("Resetting the league maxima", ex4);
		}
		try
		{
			AiMarketTiers.ForgetAiPassCaches();
		}
		catch (System.Exception ex5)
		{
			MpLog.Error("Resetting the AI pass caches", ex5);
		}
		if (!KeepArrivalIndexes)
		{
			try
			{
				AiMarketRules._liveTransfers = null;
				AiMarketRules._returningLoanees = null;
				AiMarketRules.InvalidateFrozenArrivalSellerCache();
			}
			catch (System.Exception ex6)
			{
				MpLog.Error("Resetting the arrival indexes", ex6);
			}
		}
		if (KeepBusyIndex)
		{
			return;
		}
		try
		{
			if (LoanTrace.On)
			{
				NoteStaleBusyIndex();
			}
			DataOffers._busyUsers = null;
		}
		catch (System.Exception ex7)
		{
			MpLog.Error("Resetting the busy-players index", ex7);
		}
	}

	private static void NoteStaleBusyIndex()
	{
		System.Collections.Generic.HashSet<string> old = IdsOf(DataOffers.GetBusyUserIds());
		DataOffers._busyUsers = null;
		System.Collections.Generic.HashSet<string> fresh = IdsOf(DataOffers.GetBusyUserIds());
		if (!old.SetEquals(fresh))
		{
			System.Collections.Generic.List<string> list = fresh.Where((string x) => !old.Contains(x)).ToList();
			System.Collections.Generic.List<string> list2 = old.Where((string x) => !fresh.Contains(x)).ToList();
			MpLog.Event("busy-index-stale", $"day {MpLog.Day}: fresh has +{list.Count} ({string.Join(" ", list.Take(5).Select(PlayerName))}), kept had +{list2.Count} ({string.Join(" ", list2.Take(5).Select(PlayerName))})");
		}
	}

	private static System.Collections.Generic.HashSet<string> IdsOf(Il2CppSystem.Collections.Generic.HashSet<string> set)
	{
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
		if (set == null)
		{
			return hashSet;
		}
		Il2CppSystem.Collections.Generic.HashSet<string>.Enumerator enumerator = set.GetEnumerator();
		while (enumerator.MoveNext())
		{
			string current = enumerator.Current;
			hashSet.Add(current);
		}
		return hashSet;
	}

	private static string PlayerName(string id)
	{
		try
		{
			return DataBase<DataPlayers, DataPlayer>.Get(id)?.Nick ?? id;
		}
		catch
		{
			return id;
		}
	}

	internal static void IssueCall(MethodBase method, object instance, object[] args, bool ordered = false)
	{
		Human issuer = Context.Current;
		if (issuer == null)
		{
			return;
		}
		LedgerWatch.Check();
		ReadWatch.Check();
		Command c;
		try
		{
			c = new Command
			{
				Local = ++_localCounter,
				Day = MpLog.Day,
				Slot = issuer.Slot,
				Op = (ordered ? "ocall" : "call"),
				Method = Key(method),
				This = (method.IsStatic ? null : Refs.Encode(instance, issuer)),
				Args = args.Select((object a) => Refs.Encode(a, issuer)).ToList()
			};
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Couldn't record " + Key(method), ex);
			return;
		}
		Issue(c);
		if (ordered)
		{
			OrderedPending++;
		}
		else
		{
			SeedFor(c);
		}
	}

	internal static void Issue(Command c)
	{
		if (c.Local == 0L)
		{
			c.Local = ++_localCounter;
		}
		MpLog.Event("command-out", c.ToString());
		Sent?.Invoke(c);
	}

	internal static bool IssueOrdered(string op, string data, string blockedNotice = null)
	{
		if (!Session.Active || Session.Local == null)
		{
			return false;
		}
		if (!ActingAllowed())
		{
			if (!string.IsNullOrEmpty(blockedNotice))
			{
				MpGame.Notice(blockedNotice);
			}
			return false;
		}
		Command c = new Command
		{
			Day = MpLog.Day,
			Slot = Session.Local.Slot,
			Op = op,
			Data = data ?? ""
		};
		Issue(c);
		if (HostOrders == null || !HostOrders())
		{
			Apply(c);
		}
		return true;
	}

	public static void Apply(Command c)
	{
		Human human = Session.BySlot(c.Slot) ?? throw new System.InvalidOperationException("No human in slot " + c.Slot);
		LedgerWatch.Check();
		HumanQuests.Invalidate();
		Applying = true;
		ApplyingMethod = c.Method;
		try
		{
			Iamgri.BeginShared();
			ReadWatch.UseShared();
			using (Lockstep.Simulation())
			{
				using (Context.Enter(human))
				{
					if (c.Op == "call" || c.Op == "ocall")
					{
						SeedFor(c);
					}
					switch (c.Op)
					{
					case "call":
						ApplyCall(c, human);
						break;
					case "ocall":
						if (human == Session.Local && OrderedPending > 0)
						{
							OrderedPending--;
						}
						ApplyCall(c, human);
						if (human == Session.Local)
						{
							OrderedCameBack = true;
						}
						break;
					case "ledger":
						LedgerWatch.ApplyLedger(c, human);
						break;
					case "playmatch":
						MatchCommands.Apply(c);
						break;
					case "talkread":
						ReadWatch.Apply(c, human);
						break;
					case "trade-propose":
						ManagerTrades.ApplyPropose(c, human);
						break;
					case "trade-accept":
						ManagerTrades.ApplyAccept(c, human);
						break;
					case "trade-decline":
						ManagerTrades.ApplyDecline(c, human);
						break;
					case "bet-propose":
						CoopRivalry.ApplyBetPropose(c, human);
						break;
					case "bet-accept":
						CoopRivalry.ApplyBetAccept(c, human);
						break;
					case "bet-decline":
						CoopRivalry.ApplyBetDecline(c, human);
						break;
					case "scrim-propose":
						CoopRivalry.ApplyScrimPropose(c, human);
						break;
					case "scrim-accept":
						CoopRivalry.ApplyScrimAccept(c, human);
						break;
					case "scrim-decline":
						CoopRivalry.ApplyScrimDecline(c, human);
						break;
					case "scrim3d-propose":
						CoopRivalry.ApplyScrim3DPropose(c, human);
						break;
					case "scrim3d-accept":
						CoopRivalry.ApplyScrim3DAccept(c, human);
						break;
					case "scrim3d-decline":
						CoopRivalry.ApplyScrimDecline(c, human);
						break;
					case "scrim3d-finish":
						CoopRivalry.ApplyScrim3DFinish(c, human);
						break;
					case "pact-set":
						CoopRivalry.ApplyPactSet(c, human);
						break;
					case "pact-clear":
						CoopRivalry.ApplyPactClear(c, human);
						break;
					default:
						throw new System.NotSupportedException("Unknown command " + c.Op);
					}
				}
			}
			MpLog.Event("command-in", c.ToString());
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Couldn't apply " + c, ex);
			throw;
		}
		finally
		{
			Iamgri.EndShared();
			Applying = false;
			ApplyingMethod = null;
			LedgerWatch.Rebase();
			ReadWatch.AfterShared();
		}
	}

	private static void ApplyCall(Command c, Human issuer)
	{
		if (!Methods.TryGetValue(c.Method, out var value))
		{
			throw new System.InvalidOperationException("Unknown method " + c.Method);
		}
		ParameterInfo[] parameters = value.GetParameters();
		object[] array = new object[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			array[i] = Refs.Decode(c.Args[i], parameters[i].ParameterType, issuer);
		}
		object obj = (value.IsStatic ? null : Refs.Decode(c.This, value.DeclaringType, issuer));
		try
		{
			value.Invoke(obj, array);
			if (c.Method != null && c.Method.StartsWith("RolePrefs.UserEntry", System.StringComparison.Ordinal))
			{
				if (array.Length >= 2 && array[0] is DataPlayer dp && array[1] is bool isEntry && !isEntry)
				{
					Iamgri.ClearRoleEntry(dp);
				}
				Iamgri.MarkSquadTableDirty();
			}
		}
		catch (TargetInvocationException ex)
		{
			throw ex.InnerException ?? ex;
		}
	}
}
