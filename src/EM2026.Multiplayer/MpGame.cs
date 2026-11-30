using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BepInEx;
using EM2026.Multiplayer.Net;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace EM2026.Multiplayer;

public class MpGame : MonoBehaviour
{
	internal sealed class MpPlan
	{
		public string Role;

		public string Slot;

		public ulong HostId;

		public string HostName;

		public string Address;

		public int Port;

		public string Name;
	}

	private sealed class Adapter : ILockstepGame
	{
		private readonly MpGame _g;

		public bool RejoinReloadsEveryone => Iamgri.Installed;

		public Adapter(MpGame g)
		{
			_g = g;
		}

		public void Apply(Command c)
		{
			_g.Apply(c);
		}

		public AdvanceResult Advance(int day)
		{
			return _g.Advance(day);
		}

		public void OnStarted(System.Collections.Generic.IReadOnlyList<string> humans, int localSlot)
		{
			_g.OnStarted(humans, localSlot);
		}

		public void OnDesync(int day, string detail)
		{
			_g.OnDesync(day, detail);
		}

		public void OnStatus(string text)
		{
			_g.OnStatus(text);
		}

		public string CurrentSaveId()
		{
			return SaveId();
		}

		public void FlushLocal()
		{
			FlushScreens();
		}

		public string StateDump(int day)
		{
			return DesyncReport.Packed(day);
		}

		public void OnPeerState(int slot, int day, string packed)
		{
			_g.OnPeerState(slot, day, packed);
		}

		public string CareerManifest()
		{
			return CareerFiles.HostManifest();
		}

		public byte[] CareerArchive()
		{
			return CareerFiles.HostArchive();
		}

		public void OnResync()
		{
			_g.OnResync();
		}

		public void OnRejoined(int slot)
		{
			_g.OnRejoined(slot);
		}

		public void OnLobby()
		{
			_g.OnLobby();
		}

		public void OnStarting()
		{
			WaitingRoom.Starting();
		}

		public void OnPickTeam(System.Collections.Generic.IReadOnlyList<string> taken, string note)
		{
			WaitingRoom.ShowPicker(taken, note);
		}

		public System.Collections.Generic.IReadOnlyList<(int Slot, string Match)> MatchesToPlay()
		{
			System.Collections.Generic.List<(int, string)> list = new System.Collections.Generic.List<(int, string)>();
			foreach (Human human in Session.Humans)
			{
				DataMatch dataMatch = HumanMatches.OwnMatchToPlay(human);
				if (dataMatch != null && !MatchCommands.Sent(dataMatch.Id))
				{
					list.Add((human.Slot, dataMatch.Id));
				}
			}
			return list;
		}

		public void OnNewMatch()
		{
			_g.OnNewMatch();
		}

		public string DayPlan()
		{
			return MpSave.PlanText();
		}

		public void OnDayPlan(string plan)
		{
			MpSave.FollowHost(plan);
		}

		public void OnScrim3D(int slot, string payload)
		{
			CoopScrim3D.OnNetworkPacket(slot, payload);
		}
	}

	private static class Hooks
	{
		public static void LogHotseatAction(Command c)
		{
			MpLog.Event("hotseat-action", c.ToString());
		}

		public static void Wire(NetSession net, Action<string> say)
		{
			CommandBus.Sent = net.SendCommand;
			CommandBus.CanAct = () => net.CanAct;
			CommandBus.HostOrders = () => !net.IsHost;
			CommandBus.Refused = delegate(string what)
			{
				MpLog.Event("refused", what);
				say($"Вы уже нажали «Продолжить», действие не выполнено. Нажмите {MpConfig.UnreadyKey.Value}, чтобы отменить готовность.");
			};
			CommandBus.Held = delegate(string what)
			{
				if (!net.CanAct)
				{
					net.SetReady(ready: false, loop: false);
					say("Готовность снята, чтобы прошло действие (" + WhatWasDone(what) + "). Нажмите «Продолжить» снова.");
				}
			};
		}

		private static string WhatWasDone(string what)
		{
			if (string.IsNullOrEmpty(what))
			{
				return "that";
			}
			if (what == "budget split")
			{
				return "your budget change";
			}
			if (what == "play match")
			{
				return "your match";
			}
			if (what.StartsWith("TalkEventEngine.CreateMessage"))
			{
				return "your reply";
			}
			if (what.StartsWith("DataEmails."))
			{
				return "your email";
			}
			if (what.StartsWith("ContractEngine."))
			{
				return "your offer";
			}
			if (what.StartsWith("TrainingEventEngine.") || what.StartsWith("MapTrainingEngine."))
			{
				return "your training change";
			}
			if (what.StartsWith("ScoutKnow."))
			{
				return "your scouting change";
			}
			return "that";
		}

		public static System.Collections.Generic.List<string> NotReady(NetSession net)
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			for (int i = 0; i < net.Humans.Count; i++)
			{
				if (!net.IsReady(i))
				{
					list.Add(NewTeam.Shown(net.Humans[i]));
				}
			}
			return list;
		}

		public static System.Collections.Generic.List<string> PendingMatches()
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (Human human in Session.Humans)
			{
				if (human != Session.Local)
				{
					DataMatch dataMatch = HumanMatches.TodayMatch(human);
					if (dataMatch != null && HumanMatches.Resolver(dataMatch) == human)
					{
						list.Add(human.TeamId);
					}
				}
			}
			return list;
		}
	}

	public static MpGame Instance;

	private NetSession _net;

	private ITransport _transport;

	private string _mode = "off";

	private bool _gaveUp;

	private bool _started;

	private bool _showOverlay = true;

	private float _nextCareerCheck;

	private float _nextBoxUpdate;

	private float _careerSeenAt = -1f;

	private readonly System.Collections.Generic.List<string> _status = new System.Collections.Generic.List<string>();

	private readonly System.Collections.Generic.List<float> _statusAt = new System.Collections.Generic.List<float>();

	private string _desync;

	private System.Collections.Generic.List<Stop> _lastStops = new System.Collections.Generic.List<Stop>();

	private int _localDay;

	private int _warnedDay = -1;

	private CareerFetch _fetch;

	private bool _fetchDone;

	private string _progress;

	private float _menuSeenAt = -1f;

	private float _resyncAt = -1f;

	private readonly System.Collections.Generic.HashSet<int> _statesIn = new System.Collections.Generic.HashSet<int>();

	private float _resyncCap = -1f;

	private float _leaveAt = -1f;

	private float _startAt = -1f;

	private string _failedWhy;

	private string _reloadSlot;

	private System.Collections.Generic.List<string> _resumeHumans;

	private static MpPlan _plan;

	private static bool _careerOpenedAlone;

	internal const string RestartFirst = "Карьера уже открывалась в этом запуске игры. Закройте игру, запустите её заново и сразу откройте «Мультиплеер» из главного меню, иначе возможен рассинхрон.";

	public static Action<int> BeforeDay;

	private readonly System.Collections.Generic.HashSet<string> _tookBackLocally = new System.Collections.Generic.HashSet<string>();

	private float _nextOwnMatchCheck;

	private float _nextActivitySend;

	private string _lastActivitySent;

	private bool _fetchWaitNoted;

	private int _readyWhenClear;

	private readonly System.Collections.Generic.HashSet<string> _offeredMatch = new System.Collections.Generic.HashSet<string>();

	internal static bool RefreshingScreens;

	internal static MpPlan Plan => _plan;

	internal static string ProgressText => Instance?._progress;

	public static string ActiveMode => MpConfig.ArgMode ?? _plan?.Role ?? "off";

	internal static bool CareerOpenedAlone => _careerOpenedAlone;

	public static NetSession Net => Instance?._net;

	public static bool WaitingForTeamPick => WaitingRoom.Picking;

	public static bool Running
	{
		get
		{
			if (Instance != null)
			{
				return Instance._started;
			}
			return false;
		}
	}

	public static int DaysRun => Instance?._localDay ?? 0;

	public static bool LocalCanAct
	{
		get
		{
			if (Instance?._net != null)
			{
				return Instance._net.CanAct;
			}
			return true;
		}
	}

	public static bool LocalReady
	{
		get
		{
			if (Instance?._net != null)
			{
				return Instance._net.IsReady(Instance._net.LocalSlot);
			}
			return false;
		}
	}

	public static string LastHash { get; private set; }

	internal static bool HostsHere => (Instance?._net)?.IsHost ?? true;

	private static bool RefusedAfterAlone()
	{
		if (!_careerOpenedAlone)
		{
			return false;
		}
		MpLog.Event("refused-start", "a career was already opened alone in this game run");
		MpLog.Message("[MP] A career was already opened in this game run. Close the game, start it again and host or join straight from the main menu: a second career in one run doesn't load quite the same as on your friend's PC, and the session would go out of sync.");
		MultiplayerMenu.ShowMessage("A career was already opened in this game run. Close the game, start it again and host or join straight from the main menu: a second career in one run doesn't load quite the same as on your friend's PC, and the session would go out of sync.");
		return true;
	}

	public static void HostCareer(string slot, int tcpPort = 0)
	{
		if (!RefusedAfterAlone())
		{
			_plan = new MpPlan
			{
				Role = "host",
				Slot = slot,
				Port = tcpPort,
				Address = ((tcpPort > 0) ? "tcp" : null),
				Name = ((tcpPort > 0) ? MpConfig.PlayerName.Value : null)
			};
			Activate();
			MpLog.Event("plan", "host " + slot);
			Instance?.Say("Opening the career to host it...");
			if (!CareerFiles.Load(slot))
			{
				Instance?.Say("Couldn't open that career.");
			}
		}
	}

	public static void JoinFriend(ulong hostId, string hostName)
	{
		if (!RefusedAfterAlone())
		{
			_plan = new MpPlan
			{
				Role = "join",
				HostId = hostId,
				HostName = hostName
			};
			Activate();
			MpLog.Event("plan", $"join {hostId}");
			if (Instance != null)
			{
				Instance._fetchDone = false;
				Instance._gaveUp = false;
				Instance.Say("Joining " + hostName + "...");
			}
		}
	}

	public static void JoinTcp(string address, int port, string name)
	{
		if (!RefusedAfterAlone())
		{
			_plan = new MpPlan
			{
				Role = "join",
				Address = address,
				Port = port,
				Name = name,
				HostName = address
			};
			Activate();
			MpLog.Event("plan", $"join tcp {address}:{port}");
			if (Instance != null)
			{
				Instance._fetchDone = false;
				Instance._gaveUp = false;
			}
		}
	}

	public static void CancelPlan(string why)
	{
		if (_plan != null)
		{
			MpLog.Event("plan", "cancelled: " + why);
			if (_plan.Role == "host" && _plan.Address == null)
			{
				SteamPresence.Clear();
			}
			_plan = null;
			Determinism.SeedLoads = (Determinism.FreezeClock = MpConfig.ArgMode != null && MpConfig.ArgMode != "off");
			if (Instance != null)
			{
				Instance._fetch?.Dispose();
				Instance._fetch = null;
				Instance._progress = null;
			}
		}
	}

	private static void Activate()
	{
		Determinism.SeedLoads = true;
		Determinism.FreezeClock = true;
		MpLog.OpenSessionFile(Paths.BepInExRootPath);
		if (Instance != null)
		{
			Instance._failedWhy = null;
		}
	}

	internal static void DismissFailure()
	{
		if (Instance != null)
		{
			Instance._failedWhy = null;
		}
	}

	private void FailPlan(string why, string logged)
	{
		Say(why);
		CancelPlan(logged);
		_gaveUp = true;
		_failedWhy = why + "\n\nThe career is open on this PC on its own now, so to play together, close the game and start it again.";
	}

	public static bool StartWaitingRoom()
	{
		MpGame instance = Instance;
		if (instance?._net == null)
		{
			return false;
		}
		if (instance._startAt > 0f)
		{
			return true;
		}
		if (!instance._net.AnnounceStart())
		{
			return false;
		}
		instance._startAt = Time.unscaledTime + 0.35f;
		MpLog.Event("lobby-start", "announced; starting in a moment");
		return true;
	}

	private string GettingReady()
	{
		if (_started || _net != null || _plan == null || _gaveUp || _careerSeenAt < 0f)
		{
			return null;
		}
		int num = Math.Max(1, (int)Math.Ceiling(_careerSeenAt + 8f - Time.unscaledTime));
		if (!(_plan.Role == "host"))
		{
			return "The career is open. Connecting to " + (_plan.HostName ?? "the host") + " in " + num + " s...";
		}
		return "The career is open. The waiting room opens in " + num + " s...";
	}

	private void StartWhenDue()
	{
		if (!(_startAt < 0f) && !(Time.unscaledTime < _startAt))
		{
			_startAt = -1f;
			if (_net == null || !_net.StartLobby())
			{
				WaitingRoom.NotStarting();
				Say("The session couldn't start; press Start again.");
			}
		}
	}

	public static void ChooseTeam(string team)
	{
		WaitingRoom.Picked(team);
		Instance?._net?.ChooseTeam(team);
	}

	public static void TestOpenMenu(string view)
	{
		MultiplayerMenu.OpenView(view);
	}

	public static bool TestClickIamgriMenu()
	{
		return Iamgri.TestClickMenuEntry();
	}

	internal static void OnSteamJoin(ulong hostId, string hostName)
	{
		if (!(Instance == null))
		{
			if (Instance._started || Instance._net != null || CareerLoaded())
			{
				Instance.Say("To join " + hostName + ", go back to the main menu first (close the game and start it again if you're in a shared career).");
			}
			else
			{
				JoinFriend(hostId, hostName);
			}
		}
	}

	public MpGame(IntPtr pointer)
		: base(pointer)
	{
	}

	private void Awake()
	{
		Instance = this;
	}

	public static void Notice(string text)
	{
		Instance?.Say(text);
	}

	internal static void TellOthers(string text)
	{
		try
		{
			Instance?._net?.Chat(text);
		}
		catch (Exception ex)
		{
			MpLog.Error("Telling the others", ex);
		}
	}

	public static void EndSession(string reason)
	{
		Instance?.EndSessionNow(reason);
	}

	private void EndSessionNow(string reason, bool restartable = false)
	{
		DayProgress.Hide();
		CoopScrim3D.ResetSession();
		if (_started || _net != null)
		{
			try
			{
				_transport?.Dispose();
			}
			catch (Exception ex)
			{
				MpLog.Error("Closing the connection", ex);
			}
			_transport = null;
			_net = null;
			try
			{
				MpCore.Stop();
			}
			catch (Exception ex2)
			{
				MpLog.Error("Ending the session", ex2);
			}
			CommandBus.ResetSession();
			MatchCommands.ResetSession();
			ManagerTrades.Reset();
			CoopRivalry.Reset();
			HumanTransferBudget.Reset();
			try
			{
				WindowHost.Hide();
			}
			catch
			{
			}
			CoopPerfBoost.OnSceneLeaving();
			MpSave.ForgetHost();
			LedgerWatch.Forget();
			DayChecksum.Forget();
			_started = false;
			_localDay = 0;
			MpLog.NewDay(0);
			_desync = null;
			_lastStops = new System.Collections.Generic.List<Stop>();
			_warnedDay = -1;
			_careerSeenAt = -1f;
			_resyncAt = -1f;
			_resyncCap = -1f;
			_gaveUp = !restartable;
			WaitingRoom.Hide();
			if (!restartable)
			{
				CancelPlan("the session ended");
			}
			Say(reason);
		}
	}

	private void Update()
	{
		try
		{
			_mode = ActiveMode;
			Iamgri.CheckCore();
			CoopPerfBoost.Tick();
			if (Iamgri.Installed)
			{
				CoopPerfBoost.AttachToCore(Iamgri.Harmony);
				HumanManager.AttachToCore(Iamgri.Harmony);
			}
			if (Time.unscaledTime >= _nextBoxUpdate)
			{
				_nextBoxUpdate = Time.unscaledTime + 0.25f;
				StatusBox.Show(StatusLines());
			}
			bool flag = CareerLoaded();
			if (flag && _plan == null && MpConfig.ArgMode == null && !_careerOpenedAlone)
			{
				_careerOpenedAlone = true;
				MpLog.Info("A career is open without a shared session: hosting or joining now needs the game started again.");
			}
			if (MpConfig.ArgMode == null && !_started && _net == null && !flag)
			{
				MultiplayerMenu.Step(_plan != null);
			}
			else
			{
				MultiplayerMenu.Hide();
			}
			if (_failedWhy != null && !_started && _net == null)
			{
				WaitingRoom.Failed(_failedWhy);
			}
			else
			{
				_failedWhy = null;
				if (_mode == "off")
				{
					WaitingRoom.Hide();
				}
			}
			if (_mode == "off")
			{
				return;
			}
			if (_failedWhy == null)
			{
				WaitingRoom.Step(_net, _started, GettingReady());
			}
			_net?.Pump();
			CoopScrim3D.Tick();
			if (CoopScrim3D.Active)
			{
				return;
			}
			StartWhenDue();
			if (CommandBus.OrderedCameBack)
			{
				CommandBus.OrderedCameBack = false;
				if (_started && !CommandBus.Applying)
				{
					RefreshScreens(homePage: false);
				}
			}
			ContinueButton.Step(_net, _started);
			if (_resyncAt > 0f && _resyncCap > 0f && StatesAllIn())
			{
				_resyncAt = Math.Min(_resyncAt, Time.unscaledTime + 2f);
			}
			if (_resyncAt > 0f && Time.unscaledTime >= _resyncAt)
			{
				_resyncAt = -1f;
				_resyncCap = -1f;
				StartResync();
			}
			if (_leaveAt > 0f && Time.unscaledTime >= _leaveAt)
			{
				_leaveAt = -1f;
				LeaveForReload();
			}
			if (!_started && _net == null && !CareerLoaded())
			{
				MenuStep();
			}
			else
			{
				_menuSeenAt = -1f;
				_progress = null;
				if (_fetch != null)
				{
					_fetch.Dispose();
					_fetch = null;
					_fetchDone = true;
				}
			}
			if (!_started && _net == null && !_gaveUp && Time.unscaledTime >= _nextCareerCheck)
			{
				_nextCareerCheck = Time.unscaledTime + 1f;
				if (!CareerLoaded())
				{
					_careerSeenAt = -1f;
				}
				else if (_careerSeenAt < 0f)
				{
					_careerSeenAt = Time.unscaledTime;
				}
				else if (Time.unscaledTime - _careerSeenAt >= 8f)
				{
					Begin();
				}
			}
			if (_started)
			{
				if (LocalCanAct)
				{
					MatchCommands.PlayWaiting();
				}
				if (CommandBus.HasHeld && LocalCanAct)
				{
					CommandBus.RunHeld();
				}
				if (_readyWhenClear > 0 && !CommandBus.HasHeld && !MatchCommands.AnyPending && LocalCanAct)
				{
					bool loop = _readyWhenClear == 2;
					_readyWhenClear = 0;
					LedgerWatch.FlushNow();
					OnContinue(loop);
				}
				LedgerWatch.Check();
				ReadWatch.Check();
				TakeBackForOwnMatch();
				Iamgri.CoreBuyWindowTick();
				BroadcastLocalActivity();
				if (Input.GetKeyDown(MpConfig.SwitchKey.Value) && _mode == "hotseat")
				{
					SwitchHotseat();
				}
				if (Input.GetKeyDown(MpConfig.UnreadyKey.Value) && _net != null)
				{
					_readyWhenClear = 0;
					_net.SetReady(ready: false, loop: false);
					Say("Готовность отменена.");
				}
			}
			WindowHost.Step();
			VrsCorePage.Step();
			PlayerAreaPage.Step();
			HostPanel.Step();
			SidebarSkin.Step();
			HumanManager.Step();
			SaveAndClose.Step();
			if (Input.GetKeyDown(MpConfig.OverlayKey.Value))
			{
				_showOverlay = !_showOverlay;
			}
			if (_started && Input.GetKeyDown(MpConfig.SaveTodayKey.Value) && MpSave.EveryDays > 1 && (_net == null || _net.IsHost))
			{
				MpSave.SaveToday = true;
				Say("Совместная карьера сохранится в конце этого дня.");
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Multiplayer update", ex);
		}
	}

	private static bool CareerLoaded()
	{
		if (SceneController.Instance != null && SceneController.Instance.CurrentState == GameState.Managing && CalendarController.Instance != null && GlobalValues.DataTeam != null && !string.IsNullOrEmpty(GlobalValues.TeamId))
		{
			return !string.IsNullOrEmpty(SlotController.CurrentSlot);
		}
		return false;
	}

	private static string SaveId()
	{
		return $"{GlobalValues.TeamId}'s career on {MpSave.DayText(GlobalValues.CurrentDate.Ticks)} ({DataBase<DataPlayers, DataPlayer>.List.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataPlayer>>().Count} players)";
	}

	private static bool UsesSteam()
	{
		return (MpConfig.Transport.Value ?? "tcp").Trim().ToLowerInvariant() == "steam";
	}

	private void Begin()
	{
		System.Collections.Generic.List<string> list = MpConfig.HumanList().Select(ModCheck.TeamId).ToList();
		string text = ModCheck.TeamId(MpConfig.Team.Value);
		string text2 = MpSave.CheckFiles();
		if (text2 != null)
		{
			Say(text2);
			_gaveUp = true;
			if (_plan != null)
			{
				_failedWhy = text2;
			}
			return;
		}
		if (_mode == "host" || _mode == "join")
		{
			System.Collections.Generic.List<string> list2 = ModCheck.OtherMods();
			if (list2.Count > 0)
			{
				string text3 = "Shared careers don't work with other mods. Move these out of BepInEx/plugins and restart the game: " + string.Join(", ", list2) + ".";
				Say(text3);
				_gaveUp = true;
				if (_plan != null)
				{
					_failedWhy = text3;
				}
				return;
			}
			NetSession.Build = ModCheck.BuildId();
			MpLog.Info("Build: " + NetSession.Build);
		}
		if (_plan != null)
		{
			BeginPlan();
			return;
		}
		switch (_mode)
		{
		case "hotseat":
			StartSession(list, MpConfig.HotseatSlot.Value);
			CommandBus.Sent = Hooks.LogHotseatAction;
			break;
		case "host":
		{
			if (list.Count < 2 || list[0] != GlobalValues.TeamId)
			{
				Say("Set Humans to your own team (" + GlobalValues.TeamId + ") followed by the others.");
				_gaveUp = true;
				break;
			}
			if (UsesSteam() && !SteamTransport.Available(out var why2))
			{
				Say(why2);
				_gaveUp = true;
				break;
			}
			bool flag2 = UsesSteam();
			ITransport transport2 = (flag2 ? ((ITransport)SteamTransport.Host()) : ((ITransport)TcpTransport.Host(MpConfig.Port.Value)));
			_transport = transport2;
			_net = NetSession.Host(_transport, new Adapter(this), list, HumanManager.EffectiveName(MpConfig.PlayerName.Value), SaveId());
			if (flag2)
			{
				try
				{
					GUIUtility.systemCopyBuffer = SteamTransport.LocalId.ToString();
				}
				catch
				{
				}
				MpLog.Info($"Hosting over Steam. SteamID for your friends' Address setting: {SteamTransport.LocalId}");
			}
			Say((flag2 ? $"Hosting over Steam. Your SteamID {SteamTransport.LocalId} is on the clipboard: friends put it in Address." : $"Hosting on port {MpConfig.Port.Value}.") + " Waiting for " + string.Join(", ", list.Skip(1)) + "...");
			break;
		}
		case "join":
		{
			bool flag = UsesSteam();
			if (flag && !SteamTransport.Available(out var why))
			{
				Say(why);
				_gaveUp = true;
				break;
			}
			if (flag && !ulong.TryParse(MpConfig.Address.Value?.Trim(), out var _))
			{
				Say("With Transport = steam, Address must be the host's SteamID (a 17-digit number; the host's status box shows it).");
				_gaveUp = true;
				break;
			}
			try
			{
				ITransport transport = (flag ? ((ITransport)SteamTransport.Join(ulong.Parse(MpConfig.Address.Value.Trim()))) : ((ITransport)TcpTransport.Join(MpConfig.Address.Value, MpConfig.Port.Value)));
				_transport = transport;
			}
			catch (Exception ex)
			{
				_transport = null;
				_nextCareerCheck = Time.unscaledTime + 5f;
				Say($"Can't reach the host at {MpConfig.Address.Value}:{MpConfig.Port.Value} yet ({ex.GetBaseException().Message}). Trying again...");
				break;
			}
			_net = NetSession.Join(_transport, new Adapter(this), text, HumanManager.EffectiveName(MpConfig.PlayerName.Value), SaveId());
			Say($"Connecting to {MpConfig.Address.Value}{(flag ? " over Steam" : (":" + MpConfig.Port.Value))} as {text}...");
			break;
		}
		default:
			Say("Unknown Mode '" + _mode + "'.");
			_gaveUp = true;
			break;
		}
	}

	private void BeginPlan()
	{
		bool flag = _plan.Address != null;
		if (!flag && !SteamTransport.Available(out var why, fromMenu: true))
		{
			FailPlan(why, "no Steam");
			return;
		}
		string text = HumanManager.EffectiveName(flag ? (_plan.Name ?? "Player") : SteamPresence.MyName);
		string text2 = (flag ? ("tcp-" + text) : SteamPresence.MyId.ToString());
		if (_plan.Role == "host")
		{
			try
			{
				ITransport transport = (flag ? ((ITransport)TcpTransport.Host(_plan.Port)) : ((ITransport)SteamTransport.Host()));
				_transport = transport;
			}
			catch (Exception ex)
			{
				FailPlan("Couldn't start hosting: " + ex.GetBaseException().Message, "host failed");
				return;
			}
			System.Collections.Generic.List<(string, string, string)> known = MpSave.KnownPlayers().ConvertAll((MpSave.PlayerEntry p) => (Id: p.Id, Team: p.Team, Name: p.Name));
			_net = NetSession.HostLobby(_transport, new Adapter(this), GlobalValues.TeamId, text, text2, SaveId(), known);
			if (!flag)
			{
				SteamPresence.SetHosting((GlobalValues.DataTeam?.Name ?? GlobalValues.TeamId) + ", " + MpSave.DayText(GlobalValues.CurrentDate.Ticks));
			}
			Say("Hosting. Friends join from Multiplayer > Join a friend, or from your name in their Steam friends list.");
			return;
		}
		try
		{
			ITransport transport2 = (flag ? ((ITransport)TcpTransport.Join(_plan.Address, _plan.Port)) : ((ITransport)SteamTransport.Join(_plan.HostId)));
			_transport = transport2;
		}
		catch (Exception ex2)
		{
			_transport = null;
			_nextCareerCheck = Time.unscaledTime + 5f;
			Say($"Can't reach {_plan.HostName} yet ({ex2.GetBaseException().Message}). Trying again...");
			return;
		}
		_net = NetSession.JoinLobby(_transport, new Adapter(this), text, text2, SaveId());
		Say("Connecting to " + _plan.HostName + "...");
	}

	private void StartSession(System.Collections.Generic.IList<string> humans, int localSlot)
	{
		Determinism.PrepareSession();
		try
		{
			for (int i = 0; i < humans.Count; i++)
			{
				if (NewTeam.IsSpec(humans[i]))
				{
					humans[i] = NewTeam.Create(humans[i], i);
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Making a new team", ex);
			Say("Couldn't make the new team; see the log.");
			_gaveUp = true;
			return;
		}
		if (!MpCore.Start(humans, localSlot))
		{
			Say("Couldn't start the session; see the log.");
			_gaveUp = true;
			return;
		}
		try
		{
			if (MpSave.TryLoadHumans())
			{
				Say("Loaded the other humans from the save.");
			}
		}
		catch (Exception ex2)
		{
			MpLog.Error("Loading the other humans", ex2);
			Say("Couldn't load the other humans' saved state (see the log), so they start fresh here. Don't play on: close the game and load the last shared day's save.");
		}
		try
		{
			Context.GiveMissingStarterGear();
		}
		catch (Exception ex3)
		{
			MpLog.Error("Starter gear", ex3);
		}
		HumanRules.SettleSponsors();
		EntryOrder.Forget();
		TournamentOrder.SortNow();
		EntryOrder.Note();
		OfferOrder.Note();
		try
		{
			using (Lockstep.Simulation())
			{
				MaxForm.SetAll();
			}
		}
		catch (Exception ex4)
		{
			MpLog.Error("Full form for everyone", ex4);
		}
		try
		{
			Iamgri.CheckCore();
			Iamgri.Hook();
			CoopPerfBoost.AttachToCore(Iamgri.Harmony);
			HumanManager.AttachToCore(Iamgri.Harmony);
			Iamgri.FreshFromFiles();
			using (Lockstep.Simulation())
			{
				using (Context.Enter(Session.Anchor))
				{
					Iamgri.CancelAiPreContractsOnManagers();
					Iamgri.RunDay("start");
				}
			}
		}
		catch (Exception ex5)
		{
			MpLog.Error("iamgri daily systems at the start", ex5);
		}
		Iamgri.ReadYearAhead();
		try
		{
			HumanQuests.StartOtherHumans();
		}
		catch (Exception ex6)
		{
			MpLog.Error("Sponsor quests", ex6);
		}
		if (_net != null)
		{
			foreach (Human human in Session.Humans)
			{
				human.PlayerId = _net.IdOf(human.Slot);
				human.PlayerName = _net.NameOf(human.Slot);
			}
		}
		WaitingRoom.Hide();
		Context.SwitchTo(Session.Local);
		LedgerWatch.Rebase();
		ReadWatch.Start();
		_started = true;
		Say($"Совместная карьера: {string.Join(", ", humans)}. Вы играете за {Session.Local.TeamId}.");
		if (HostsHere)
		{
			CareerBackup.TryBackupAsync(SlotController.CurrentSlot);
		}
		RefreshScreens();
		HumanManager.RefreshVisibleCrest();
		RefreshDayTasks();
	}

	private void BroadcastLocalActivity()
	{
		if (_net == null || !_started || Time.unscaledTime < _nextActivitySend)
		{
			return;
		}
		_nextActivitySend = Time.unscaledTime + 1.5f;
		string act = DetectLocalActivity();
		if (act != _lastActivitySent)
		{
			_lastActivitySent = act;
			try
			{
				_net.SendActivity(act);
			}
			catch
			{
			}
		}
	}

	private static string DetectLocalActivity()
	{
		try
		{
			if (PlayerAreaPage.IsOpen) return "в Зоне игроков";
			if (VrsCorePage.IsOpen) return "в рейтинге VRS";
			string iamgriScreen = Iamgri.ActiveScreenLabel();
			if (!string.IsNullOrEmpty(iamgriScreen)) return iamgriScreen;
			MainWindows mw = MainWindows.Instance;
			if (mw != null && mw._currentWindow != null)
			{
				string wl = (mw._currentWindow.name ?? "").ToLowerInvariant();
				if (wl.Contains("home") || wl.Contains("main")) return "на главной";
				if (wl.Contains("email") || wl.Contains("inbox") || wl.Contains("mail") || wl.Contains("talk") || wl.Contains("chat")) return "в почте";
				if (wl.Contains("transfer") || wl.Contains("scout") || wl.Contains("market") || wl.Contains("search")) return "на рынке";
				if (wl.Contains("train")) return "на тренировках";
				if (wl.Contains("squad") || wl.Contains("team") || wl.Contains("roster") || wl.Contains("tactic") || wl.Contains("club")) return "в составе";
				if (wl.Contains("tour") || wl.Contains("calendar") || wl.Contains("event") || wl.Contains("match")) return "в турнирах";
				if (wl.Contains("financ") || wl.Contains("sponsor") || wl.Contains("shop") || wl.Contains("budget")) return "в финансах";
				if (wl.Contains("player")) return "в профиле игрока";
			}
		}
		catch
		{
		}
		return "думает";
	}

	private void TakeBackForOwnMatch()
	{
		if (_net == null || _net.IsHost || _mode == "hotseat" || Time.unscaledTime < _nextOwnMatchCheck)
		{
			return;
		}
		_nextOwnMatchCheck = Time.unscaledTime + 0.5f;
		if (!LocalReady || LocalCanAct)
		{
			return;
		}
		try
		{
			DataMatch dataMatch = HumanMatches.OwnMatchToPlay(Session.Local);
			if (dataMatch != null && !MatchCommands.Sent(dataMatch.Id) && _tookBackLocally.Add(dataMatch.Id))
			{
				_readyWhenClear = 0;
				_net.SetReady(ready: false, loop: false);
				MpLog.Event("vote-taken-back", "own match " + dataMatch.Id + ": taken back on this PC");
				OnNewMatch();
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Own match after Continue", ex);
		}
	}

	private void OnNewMatch()
	{
		_readyWhenClear = 0;
		DataMatch dataMatch = HumanMatches.OwnMatchToPlay(Session.Local);
		string text = ((dataMatch != null) ? ((dataMatch.Team1Id == Session.Local?.TeamId) ? dataMatch.Team2Id : dataMatch.Team1Id) : null);
		string text2 = ((dataMatch == null) ? null : ChunkedStorage<DataTournaments, DataTournament>.Get(dataMatch.TournamentId)?.Name);
		MpLog.Event("new-match", (dataMatch == null) ? "-" : $"{dataMatch.Id} {dataMatch.Team1Id} vs {dataMatch.Team2Id}");
		Say((dataMatch == null) ? "You have another match today. Play it, then press Continue." : ("You have another match today: against " + text + ((text2 == null) ? "" : (" in " + text2)) + ". Play it, then press Continue."));
	}

	public void OnStarted(System.Collections.Generic.IReadOnlyList<string> humans, int localSlot)
	{
		StartSession(humans.ToList(), localSlot);
		Hooks.Wire(_net, Say);
		CoopScrim3D.SendNet = delegate(string payload) { _net?.SendScrim3D(payload); };
		CoopScrim3D.IsHostFunc = () => _net == null || _net.IsHost;
		CoopScrim3D.LocalSlotFunc = () => (_net != null) ? _net.LocalSlot : (Session.Local?.Slot ?? 0);
	}

	public void Apply(Command c)
	{
		CommandBus.Apply(c);
		RefreshScreens(homePage: false);
	}

	public AdvanceResult Advance(int day)
	{
		return RunDay(day);
	}

	public void OnDesync(int day, string detail)
	{
		_desync = detail;
		MpLog.Event("desync", $"day {day}: {detail}");
		DesyncReport.WriteOwn(day);
		MpLog.Flush();
		if (!MpConfig.AutoLoad.Value)
		{
			Say("OUT OF SYNC: " + detail + " To carry on: everyone closes the game, the host shares the career again, friends import it, and everyone loads it.");
			return;
		}
		Say("OUT OF SYNC: " + detail + " Everyone will reload the host's last saved day.");
		if (_net != null && _net.IsHost)
		{
			if (_resyncCap < 0f)
			{
				_statesIn.Clear();
				_resyncCap = Time.unscaledTime + 60f;
			}
			_resyncAt = (StatesAllIn() ? Math.Min(_resyncCap, Time.unscaledTime + 2f) : _resyncCap);
		}
	}

	private bool StatesAllIn()
	{
		if (_net != null)
		{
			return _net.Differed.All((int s) => _statesIn.Contains(s) || !_net.IsConnected(s));
		}
		return false;
	}

	public void OnRejoined(int slot)
	{
		if (Iamgri.Installed && _net != null && _net.IsHost)
		{
			MpLog.Event("rejoin-resync", _net.NameOf(slot));
			Say("In a career with iamgri's mod everyone reloads the last saved day after a rejoin, so every PC starts the same.");
			_resyncAt = Time.unscaledTime + 3f;
		}
	}

	public void OnPeerState(int slot, int day, string packed)
	{
		if (_statesIn.Add(slot))
		{
			Say(DesyncReport.Compare(slot, _net?.NameOf(slot) ?? "", day, packed));
			MpLog.Flush();
			if (_resyncAt > 0f && _resyncCap > 0f && StatesAllIn())
			{
				_resyncAt = Math.Min(_resyncAt, Time.unscaledTime + 2f);
			}
		}
	}

	private void StartResync()
	{
		if (_net != null && _net.IsHost)
		{
			DayProgress.Hide();
			CoopScrim3D.ResetSession();
			try { WindowHost.Hide(); } catch { }
			MpLog.Event("resync", "host");
			_net.Resync();
			_reloadSlot = SlotController.CurrentSlot;
			if (_net.Lobby)
			{
				_resumeHumans = _net.Humans.ToList();
			}
			Say("Перезагрузка всех игроков с последнего сохранённого дня...");
			_leaveAt = Time.unscaledTime + 2f;
		}
	}

	public void OnLobby()
	{
		WaitingRoom.Refresh();
		if (_resumeHumans != null && _net != null && _net.IsHost && !_net.Started)
		{
			System.Collections.Generic.HashSet<string> hashSet = (from x in _net.Seats
				where x.Here
				select x.Team).ToHashSet();
			if (_resumeHumans.All(hashSet.Contains))
			{
				_resumeHumans = null;
				Say("Everyone is back. Carrying on.");
				StartWaitingRoom();
			}
		}
	}

	public void OnResync()
	{
		DayProgress.Hide();
		try { WindowHost.Hide(); } catch { }
		MpLog.Event("resync", "from the host");
		Say("Хост перезагружает всех с последнего сохранённого дня...");
		_reloadSlot = null;
		_fetchDone = false;
		_leaveAt = Time.unscaledTime + 0.5f;
	}

	private void LeaveForReload()
	{
		EndSessionNow("Leaving the career to reload it...", restartable: true);
		try
		{
			SceneController.Instance.LoadScene(GameState.MainMenu);
		}
		catch (Exception ex)
		{
			MpLog.Error("Going back to the main menu", ex);
			Say("Couldn't go back to the main menu. Close the game, start it again and load the shared career.");
		}
	}

	private void MenuStep()
	{
		if (!CareerFiles.MenuReady())
		{
			if (_fetch != null && !_fetchWaitNoted)
			{
				_fetchWaitNoted = true;
				MpLog.Event("career-fetch-status", "paused: the main menu isn't ready");
			}
			_menuSeenAt = -1f;
			return;
		}
		_fetchWaitNoted = false;
		if (_menuSeenAt < 0f)
		{
			_menuSeenAt = Time.unscaledTime;
		}
		else
		{
			if (Time.unscaledTime - _menuSeenAt < 3f)
			{
				return;
			}
			if (_reloadSlot != null)
			{
				string reloadSlot = _reloadSlot;
				_reloadSlot = null;
				_gaveUp = false;
				Say("Opening the shared career again...");
				if (!CareerFiles.Load(reloadSlot))
				{
					Say("Couldn't open the career. Load it from the Load menu.");
				}
			}
			else
			{
				if (_mode != "join" || _fetchDone || (_plan == null && !MpConfig.AutoLoad.Value))
				{
					return;
				}
				if (_fetch == null && _plan != null)
				{
					NetSession.Build = ModCheck.BuildId();
					MpPlan plan = _plan;
					if (plan.Address == null && !SteamTransport.Available(out var why, fromMenu: true))
					{
						Say(why);
						CancelPlan("no Steam");
						MultiplayerMenu.ShowMessage(why);
						return;
					}
					_fetch = new CareerFetch(() => (plan.Address == null) ? ((ITransport)SteamTransport.Join(plan.HostId)) : ((ITransport)TcpTransport.Join(plan.Address, plan.Port)), NetSession.Build, "", CareerFiles.SameAsLocal, CareerFiles.Install);
					MpLog.Event("career-fetch", plan.Address ?? plan.HostId.ToString());
				}
				if (_fetch == null)
				{
					bool overSteam = UsesSteam();
					if (overSteam && !SteamTransport.Available(out var why2))
					{
						Say(why2);
						_fetchDone = true;
						return;
					}
					if (overSteam && !ulong.TryParse(MpConfig.Address.Value?.Trim(), out var _))
					{
						Say("With Transport = steam, Address must be the host's SteamID (a 17-digit number; the host's status box shows it).");
						_fetchDone = true;
						return;
					}
					NetSession.Build = ModCheck.BuildId();
					string address = MpConfig.Address.Value?.Trim();
					int port = MpConfig.Port.Value;
					_fetch = new CareerFetch(() => overSteam ? ((ITransport)SteamTransport.Join(ulong.Parse(address))) : ((ITransport)TcpTransport.Join(address, port)), NetSession.Build, MpConfig.Team.Value, CareerFiles.SameAsLocal, CareerFiles.Install);
					MpLog.Event("career-fetch", address);
				}
				_fetch.Pump();
				if (_fetch.Text != _progress)
				{
					MpLog.Event("career-fetch-status", _fetch.Text);
				}
				_progress = _fetch.Text;
				if (_fetch.Status == CareerFetch.State.Done)
				{
					string text = CareerFiles.SlotOf(_fetch.Manifest);
					MpLog.Event("career-fetched", $"{text} downloaded={_fetch.Downloaded}");
					Say(_fetch.Text);
					_fetch.Dispose();
					_fetch = null;
					_fetchDone = true;
					_progress = null;
					_gaveUp = false;
					if (!CareerFiles.Load(text))
					{
						Say("Couldn't open the career. Load it from the Load menu.");
					}
				}
				else if (_fetch.Status == CareerFetch.State.Failed)
				{
					string text2 = _fetch.Text + " You can still load a career from the Load menu.";
					Say(text2);
					_fetch.Dispose();
					_fetch = null;
					_fetchDone = true;
					_progress = null;
					bool num = _plan != null;
					CancelPlan("couldn't get the career");
					if (num)
					{
						MultiplayerMenu.ShowMessage(text2);
					}
				}
			}
		}
	}

	public void OnStatus(string text)
	{
		Say(text);
	}

	internal bool OnContinue(bool loop)
	{
		if (!_started)
		{
			if (_mode == "host" || _mode == "join")
			{
				Say(_gaveUp ? "The shared career couldn't start (see above). To play single-player, close the game and set Mode = off." : "Wait for the shared session to start before pressing Continue.");
				return false;
			}
			return true;
		}
		if (OpenOwnMatch())
		{
			return false;
		}
		if (_mode == "hotseat")
		{
			System.Collections.Generic.List<string> list = Hooks.PendingMatches();
			if (list.Count > 0 && _warnedDay != _localDay)
			{
				_warnedDay = _localDay;
				Say($"{string.Join(", ", list)} still has a match today ({MpConfig.SwitchKey.Value} to switch). Press Continue again to have it played automatically.");
				return false;
			}
			RunDay();
			return false;
		}
		if (_net != null && (CommandBus.HasHeld || MatchCommands.AnyPending))
		{
			_readyWhenClear = ((!loop) ? 1 : 2);
			Say("Your last actions are still going through; Continue follows in a moment.");
			return false;
		}
		if (_net != null)
		{
			_readyWhenClear = 0;
			FlushScreens();
			_net.SetReady(ready: true, loop);
			System.Collections.Generic.List<string> list2 = Hooks.NotReady(_net);
			if (list2.Count > 0)
			{
				Say("Ready. Waiting for " + string.Join(", ", list2) + ".");
			}
		}
		return false;
	}

	private AdvanceResult RunDay(int sessionDay = -1)
	{
		AdvanceResult result = new AdvanceResult
		{
			Blocked = new System.Collections.Generic.List<int>()
		};
		try
		{
			BeforeDay?.Invoke(_localDay);
			_localDay++;
			MpLog.NewDay(_localDay);
			FlushScreens();
			ReadWatch.SortTalks();
			ReadWatch.UseShared();
			Stopwatch stopwatch = Stopwatch.StartNew();
			DayProgress.Show();
			try
			{
				DayRunner.SimulateDay();
				CoopRivalry.TickDay();
			}
			finally
			{
				DayProgress.Hide();
			}
			long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
			_lastStops = DayStop.CheckAll();
			long elapsedMilliseconds2 = stopwatch.ElapsedMilliseconds;
			foreach (Stop lastStop in _lastStops)
			{
				if (lastStop.Blocks)
				{
					result.Blocked.Add(lastStop.Human.Slot);
				}
			}
			result.Hash = DayChecksum.Compute(sessionDay);
			LastHash = result.Hash;
			long elapsedMilliseconds3 = stopwatch.ElapsedMilliseconds;
			if (MpSave.AfterDay() && _net != null)
			{
				_net.LastSavedId = SaveId();
			}
			long elapsedMilliseconds4 = stopwatch.ElapsedMilliseconds;
			MpLog.Event("day-timing", $"{GlobalValues.CurrentDate.Year:D4}-{GlobalValues.CurrentDate.Month:D2}-{GlobalValues.CurrentDate.Day:D2} day {elapsedMilliseconds} ms, stops {elapsedMilliseconds2 - elapsedMilliseconds} ms, checksum {elapsedMilliseconds3 - elapsedMilliseconds2} ms, save {elapsedMilliseconds4 - elapsedMilliseconds3} ms");
			if (elapsedMilliseconds4 > 8000)
			{
				MpLog.Info($"Slow shared day: {elapsedMilliseconds4} ms (day {elapsedMilliseconds}, stops {elapsedMilliseconds2 - elapsedMilliseconds}, checksum {elapsedMilliseconds3 - elapsedMilliseconds2}, save {elapsedMilliseconds4 - elapsedMilliseconds3}).");
			}
			ReadWatch.AfterShared();
			LedgerWatch.Rebase();
			ShowLocalOutcome();
			RefreshScreens();
			RefreshDayTasks();
			MpLog.Event("day", $"{GlobalValues.CurrentDate.Year:D4}-{GlobalValues.CurrentDate.Month:D2}-{GlobalValues.CurrentDate.Day:D2} hash {result.Hash} stops {string.Join(" ", _lastStops)}");
			MpLog.Flush();
		}
		catch (Exception ex)
		{
			MpLog.Error("Shared day", ex);
			Say("The day failed: " + ex.GetBaseException().Message);
			result.Hash = "error";
		}
		return result;
	}

	private bool OpenOwnMatch()
	{
		try
		{
			Human local = Session.Local;
			DataMatch dataMatch = ((local == null) ? null : HumanMatches.TodayMatch(local));
			if (dataMatch == null || dataMatch.IsMatchOver || Context.Current != local)
			{
				return false;
			}
			if (MatchCommands.Sent(dataMatch.Id))
			{
				Say("Your match is being played; a moment.");
				return true;
			}
			if (HumanMatches.Resolver(dataMatch) != local && !_offeredMatch.Add(dataMatch.Id))
			{
				return false;
			}
			GlobalValues.CurrentMatch = dataMatch;
			PopupCreator instance = PopupCreator.Instance;
			if (instance == null)
			{
				return false;
			}
			instance.CreateDebugPopup();
			return true;
		}
		catch (Exception ex)
		{
			MpLog.Error("Opening the match", ex);
			return false;
		}
	}

	private void ShowLocalOutcome()
	{
		Stop stop = _lastStops.FirstOrDefault((Stop s) => s.Human == Session.Local);
		if (stop?.Outcome == null)
		{
			return;
		}
		DataMatch dataMatch = (stop.Match ? HumanMatches.TodayMatch(Session.Local) : null);
		if (dataMatch != null && HumanMatches.Resolver(dataMatch) != Session.Local)
		{
			Say("Your match today is against " + NewTeam.Shown(HumanMatches.Resolver(dataMatch).TeamId) + ": either of you can play it (PLAY MATCH opens it).");
		}
		try
		{
			CalendarController instance = CalendarController.Instance;
			instance._outcome = stop.Outcome;
			instance.AnnounceOutcome();
		}
		catch (Exception ex)
		{
			MpLog.Error("Show outcome", ex);
		}
	}

	private static void FlushScreens()
	{
		LedgerWatch.FlushNow();
		ReadWatch.Check();
	}

	private void SwitchHotseat()
	{
		FlushScreens();
		Human human = (Session.Local = Session.BySlot((Session.Local.Slot + 1) % Session.Humans.Count));
		Context.SwitchTo(human);
		LedgerWatch.Rebase();
		Say(human.TeamId + " (" + human.Name + ") is at the keyboard.");
		RefreshScreens();
	}

	internal static void RefreshDayTasks()
	{
		bool refreshingScreens = RefreshingScreens;
		RefreshingScreens = true;
		try
		{
			if (Context.Current == Session.Local)
			{
				UnityEngine.Object.FindAnyObjectByType(Il2CppType.Of<DayTaskVC>(), FindObjectsInactive.Include)?.TryCast<DayTaskVC>()?.OnNewDay();
			}
		}
		catch (Exception ex)
		{
			MpLog.Info("Day tasks refresh: " + ex.GetBaseException().Message);
		}
		finally
		{
			RefreshingScreens = refreshingScreens;
		}
	}

	internal static void RefreshScreens(bool homePage = true)
	{
		RefreshingScreens = true;
		try
		{
			CalendarController.OnDayAdvanced?.Invoke();
			if (homePage)
			{
				Iamgri.RefreshPages();
			}
			MainWindows instance = MainWindows.Instance;
			if (instance != null)
			{
				instance.RenewCurrentWindow();
			}
			UnityEngine.Object.FindAnyObjectByType(Il2CppType.Of<TopMenuLogoAndName>(), FindObjectsInactive.Include)?.TryCast<TopMenuLogoAndName>()?.Init();
			UnityEngine.Object.FindAnyObjectByType(Il2CppType.Of<TalkTopMenu>(), FindObjectsInactive.Include)?.TryCast<TalkTopMenu>()?.CheckUnreadMessage();
			if (Context.Current != Session.Local || ScreenGuard.NoIndicatorGuard)
			{
				return;
			}
			Il2CppReferenceArray<UnityEngine.Object> il2CppReferenceArray = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Indicator>(), FindObjectsInactive.Include, FindObjectsSortMode.None);
			int num = 0;
			while (il2CppReferenceArray != null && num < il2CppReferenceArray.Length)
			{
				try
				{
					il2CppReferenceArray[num]?.TryCast<Indicator>()?.Renew();
				}
				catch (Exception ex)
				{
					MpLog.Info("Menu indicator refresh: " + ex.GetBaseException().Message);
				}
				num++;
			}
		}
		catch (Exception ex2)
		{
			MpLog.Info("Screen refresh: " + ex2.GetBaseException().Message);
		}
		finally
		{
			RefreshingScreens = false;
		}
	}

	private void Say(string text)
	{
		if (_status.Count <= 0 || !(_status[_status.Count - 1] == text) || !(Time.unscaledTime - _statusAt[_statusAt.Count - 1] < 20f))
		{
			MpLog.Message("[MP] " + text);
			_status.Add(text);
			_statusAt.Add(Time.unscaledTime);
			if (_status.Count > 6)
			{
				_status.RemoveAt(0);
				_statusAt.RemoveAt(0);
			}
		}
	}

	private void OnGUI()
	{
		CoopScrim3D.DrawOverlay();
	}

	private System.Collections.Generic.List<string> StatusLines()
	{
		if (!_showOverlay || _mode == "off" || CoopScrim3D.Active)
		{
			return null;
		}
		string value = ((_mode == "hotseat") ? $"{MpConfig.SwitchKey.Value}: сменить игрока" : $"{MpConfig.UnreadyKey.Value}: отменить готовность");
		string modeRu = _mode == "host" ? "хост" : (_mode == "join" ? "клиент" : _mode);
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string> { $"Совместная карьера ({modeRu})   {value}   {MpConfig.OverlayKey.Value}: скрыть" };
		if (_started)
		{
			foreach (Human h in Session.Humans)
			{
				string text = ((h == Session.Local) ? " (вы)" : "");
				string busyAct = (_net != null) ? _net.ActivityOf(h.Slot) : null;
				if (string.IsNullOrEmpty(busyAct)) busyAct = "думает";
				string text2 = ((_net != null) ? ((!_net.IsReady(h.Slot)) ? (_net.IsConnected(h.Slot) ? ("  " + busyAct) : "  отключён") : "  готов") : "");
				Stop stop = _lastStops.FirstOrDefault((Stop s) => s.Human == h);
				list.Add(h.TeamId + text + text2 + ((h == Session.Local && stop != null && stop.Blocks) ? ("  [" + stop.Reason + "]") : ""));
			}
		}
		if (_started && MpSave.EveryDays > 1)
		{
			list.Add($"Сохранено: {MpSave.LastSavedText()} (раз в {MpSave.EveryDays} дн.){(MpSave.SaveToday ? "; сохранится в конце дня" : ((_net == null || _net.IsHost) ? $"   {MpConfig.SaveTodayKey.Value}: сохранить сегодня" : ""))}");
		}
		if (_desync != null)
		{
			list.Add("РАССИНХРОНИЗАЦИЯ");
		}
		if (_progress != null)
		{
			list.Add(_progress);
		}
		System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
		for (int num = 0; num < _status.Count; num++)
		{
			if (Time.unscaledTime - _statusAt[num] < 20f)
			{
				list2.Add(_status[num]);
			}
		}
		list.AddRange(list2.Skip(Math.Max(0, list2.Count - 3)));
		return list;
	}
}
