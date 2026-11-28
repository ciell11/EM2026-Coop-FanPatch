using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace EM2026.Multiplayer;

public static class LedgerWatch
{
	private static Human _who;

	private static int[] _baseline;

	private static int[] _wanted;

	private static int[] _wantedFrom;

	private static int[] _debounced;

	private static float _debounceAt = -1f;

	private const float DebounceSeconds = 0.22f;

	private static bool _tookBack;

	private static bool _raising;

	internal static bool BudgetListenerAllowed
	{
		get
		{
			if (Session.Active && !_raising && !Lockstep.Simulating && !CommandBus.Applying)
			{
				return ActionCapture.InAction;
			}
			return true;
		}
	}

	public static void Check()
	{
		if (!Session.Active || Lockstep.Simulating || CommandBus.Applying)
		{
			return;
		}
		Human current = Context.Current;
		if (current == null)
		{
			return;
		}
		int[] array = Read(current);
		if (_who != current || _baseline == null)
		{
			_who = current;
			_baseline = array;
			_wanted = null;
			_tookBack = false;
			return;
		}
		bool flag = !((ReadOnlySpan<int>)array).SequenceEqual((ReadOnlySpan<int>)_baseline);
		if (!CommandBus.ActingAllowed())
		{
			if (flag)
			{
				_wanted = array;
				_wantedFrom = _baseline;
				WriteBoth(current, _baseline);
				if (!_tookBack)
				{
					_tookBack = true;
					MpLog.Event("held", "budget split");
					CommandBus.Held?.Invoke("budget split");
				}
			}
			return;
		}
		if (MatchCommands.AnyPending)
		{
			if (flag)
			{
				_wanted = array;
				_wantedFrom = _baseline;
				WriteBoth(current, _baseline);
				MpLog.Event("held-for-match", "budget split");
			}
			return;
		}
		_tookBack = false;
		if (_wanted != null)
		{
			if (!flag && _wantedFrom != null && ((ReadOnlySpan<int>)_baseline).SequenceEqual((ReadOnlySpan<int>)_wantedFrom))
			{
				WriteBoth(current, _wanted);
				array = _wanted;
			}
			else if (!flag)
			{
				MpLog.Event("held-dropped", "budget split: the ledger changed while waiting");
			}
			_wanted = null;
			_wantedFrom = null;
			if (((ReadOnlySpan<int>)array).SequenceEqual((ReadOnlySpan<int>)_baseline))
			{
				return;
			}
		}
		else if (!flag)
		{
			_debounced = null;
			_debounceAt = -1f;
			return;
		}
		// Debounce continuous slider drags so we don't flood Steam P2P & disk I/O with 45+ ledger commands per second.
		if (Input.GetMouseButton(0))
		{
			if (_debounced == null || !((ReadOnlySpan<int>)array).SequenceEqual((ReadOnlySpan<int>)_debounced))
			{
				_debounced = array;
				_debounceAt = Time.unscaledTime + DebounceSeconds;
			}
			return;
		}
		if (_debounceAt > 0f && Time.unscaledTime < _debounceAt)
		{
			if (_debounced == null || !((ReadOnlySpan<int>)array).SequenceEqual((ReadOnlySpan<int>)_debounced))
			{
				_debounced = array;
				_debounceAt = Time.unscaledTime + DebounceSeconds;
			}
			return;
		}
		_debounced = null;
		_debounceAt = -1f;
		EmitLedger(current, array);
	}

	public static void FlushNow()
	{
		if (!Session.Active || Lockstep.Simulating || CommandBus.Applying)
		{
			return;
		}
		Human current = Context.Current;
		if (current == null || _who != current || _baseline == null || !CommandBus.ActingAllowed() || MatchCommands.AnyPending)
		{
			return;
		}
		int[] array = Read(current);
		_debounced = null;
		_debounceAt = -1f;
		if (!((ReadOnlySpan<int>)array).SequenceEqual((ReadOnlySpan<int>)_baseline))
		{
			EmitLedger(current, array);
		}
	}

	private static void EmitLedger(Human current, int[] array)
	{
		_baseline = array;
		Command c = new Command
		{
			Day = MpLog.Day,
			Slot = current.Slot,
			Op = "ledger",
			Data = string.Join(",", array.Select((int v) => v.ToString(CultureInfo.InvariantCulture)))
		};
		CommandBus.Issue(c);
		BudgetChanged(c, current);
	}

	internal static void BudgetChanged(Command c, Human h)
	{
		try
		{
			using (Lockstep.Simulation())
			{
				using (Context.Enter(h))
				{
					CommandBus.SeedFor(c);
					_raising = true;
					try
					{
						DataFinances.OnChangeBudget?.Invoke();
					}
					finally
					{
						_raising = false;
					}
					Iamgri.BudgetSplitSet(h);
				}
			}
			MpLog.Event("budget-event", h.TeamId);
		}
		catch (Exception ex)
		{
			MpLog.Error("Budget-changed event for " + h.TeamId, ex);
		}
		finally
		{
			if (!CommandBus.Applying)
			{
				Iamgri.EndShared();
			}
		}
	}

	public static void Rebase()
	{
		Human current = Context.Current;
		if (Session.Active && current != null)
		{
			if (_who != current)
			{
				_wanted = null;
				_tookBack = false;
			}
			_who = current;
			_baseline = Read(current);
		}
	}

	public static void Forget()
	{
		_who = null;
		_baseline = null;
		_wanted = null;
		_wantedFrom = null;
		_tookBack = false;
	}

	internal static void ApplyLedger(Command c, Human h)
	{
		int[] v = (from s in c.Data.Split(',')
			select int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
		WriteBoth(h, v);
		BudgetChanged(c, h);
	}

	private static int[] Read(Human h)
	{
		int[] array = new int[10];
		Fill(Context.Club(h), array, 0);
		Fill(Context.Academy(h), array, 5);
		return array;
	}

	private static void Fill(BudgetLedger l, int[] into, int at)
	{
		if (l != null)
		{
			into[at] = l.WageBudget;
			into[at + 1] = l.MarketingBudget;
			into[at + 2] = l.OperationalBudget;
			into[at + 3] = l.TransferBudget;
			into[at + 4] = l.UnlocatedBudget;
		}
	}

	private static void WriteBoth(Human h, int[] v)
	{
		BudgetLedger budgetLedger = Context.Club(h);
		BudgetLedger budgetLedger2 = Context.Academy(h);
		Write(budgetLedger, v, 0);
		if (budgetLedger2 != null && (budgetLedger == null || budgetLedger2.Pointer != budgetLedger.Pointer))
		{
			Write(budgetLedger2, v, 5);
		}
	}

	private static void Write(BudgetLedger l, int[] v, int at)
	{
		if (l != null)
		{
			l.WageBudget = v[at];
			l.MarketingBudget = v[at + 1];
			l.OperationalBudget = v[at + 2];
			l.TransferBudget = v[at + 3];
			l.UnlocatedBudget = v[at + 4];
		}
	}
}
