using System;
using System.Collections.Generic;
using System.Linq;

namespace EM2026.Multiplayer.Net;

public sealed class NetSession
{
	public const string ProtocolVersion = "em2026-mp-1";

	public static string Build = "em2026-mp-1";

	private readonly ITransport _net;

	private readonly ILockstepGame _game;

	private readonly string _saveId;

	private readonly List<string> _humans;

	private string[] _names;

	private string[] _ids;

	private readonly Dictionary<int, int> _slotOfPeer = new Dictionary<int, int>();

	private bool[] _ready;

	private bool[] _loop;

	private string[] _activity;

	private readonly List<(string Team, string Name, string Id, int Peer)> _lobby = new List<(string, string, string, int)>();

	private readonly Dictionary<string, string> _known = new Dictionary<string, string>();

	private readonly Dictionary<string, string> _knownNames = new Dictionary<string, string>();

	private string _myName;

	private string _myId;

	private string _myTeam;

	private List<Seat> _seats = new List<Seat>();

	private readonly Dictionary<int, string> _hostHashes = new Dictionary<int, string>();

	private readonly HashSet<long> _pendingLocal = new HashSet<long>();

	private long _nextSeq;

	private bool _desynced;

	private readonly HashSet<int> _differed = new HashSet<int>();

	private int _stateSentFor = -1;

	private bool _unreadyPending;

	private readonly List<Command> _dayLog = new List<Command>();

	private readonly List<Command> _early = new List<Command>();

	private readonly HashSet<string> _tookBackFor = new HashSet<string>();

	public string LastSavedId;

	private readonly HashSet<int> _backFromLastSave = new HashSet<int>();

	private readonly Dictionary<int, CareerSender> _sending = new Dictionary<int, CareerSender>();

	private readonly Dictionary<int, byte[]> _offered = new Dictionary<int, byte[]>();

	public IReadOnlyCollection<int> Differed => _differed;

	public bool IsHost => _net.IsHost;

	public int LocalSlot { get; private set; } = -1;

	public int Day { get; private set; }

	public long LastSeq { get; private set; }

	public bool Started { get; private set; }

	public IReadOnlyList<string> Humans => _humans;

	public string MyTeam => _myTeam;

	public bool Lobby { get; private set; }

	public IReadOnlyList<Seat> Seats => _seats;

	public bool CanStart
	{
		get
		{
			if (IsHost && Lobby)
			{
				return !Started;
			}
			return false;
		}
	}

	public bool CanAct
	{
		get
		{
			if (Started && !IsHost && LocalSlot >= 0)
			{
				if (!_ready[LocalSlot])
				{
					return !_unreadyPending;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsReady(int slot)
	{
		if (slot >= 0 && slot < _ready.Length)
		{
			return _ready[slot];
		}
		return false;
	}

	public bool IsConnected(int slot)
	{
		if (IsHost && slot != 0)
		{
			return _slotOfPeer.ContainsValue(slot);
		}
		return true;
	}

	public string NameOf(int slot)
	{
		if (slot < 0 || slot >= _names.Length)
		{
			return "";
		}
		return _names[slot];
	}

	public string IdOf(int slot)
	{
		if (_ids == null || slot < 0 || slot >= _ids.Length)
		{
			return null;
		}
		return _ids[slot];
	}

	public string ActivityOf(int slot)
	{
		if (_activity == null || slot < 0 || slot >= _activity.Length)
		{
			return null;
		}
		return _activity[slot];
	}

	public void SendScrim3D(string payload)
	{
		if (!Started || LocalSlot < 0 || string.IsNullOrEmpty(payload))
		{
			return;
		}
		string msg = new Msg
		{
			T = "scrim3d",
			Slot = LocalSlot,
			Text = payload
		}.ToJson();
		if (IsHost)
		{
			_net.Broadcast(msg);
			_game.OnScrim3D(LocalSlot, payload);
		}
		else
		{
			_net.Send(0, msg);
		}
	}

	public void SendActivity(string text)
	{
		if (!Started || LocalSlot < 0)
		{
			return;
		}
		string clean = (text ?? "").Trim();
		if (_activity != null && LocalSlot < _activity.Length)
		{
			_activity[LocalSlot] = clean;
		}
		string msg = new Msg
		{
			T = "activity",
			Slot = LocalSlot,
			Text = clean
		}.ToJson();
		if (IsHost)
		{
			_net.Broadcast(msg);
		}
		else
		{
			_net.Send(0, msg);
		}
	}

	public static NetSession Host(ITransport net, ILockstepGame game, IList<string> humans, string hostName, string saveId)
	{
		NetSession obj = new NetSession(net, game, humans, saveId)
		{
			LocalSlot = 0
		};
		obj._names[0] = hostName;
		return obj;
	}

	public static NetSession HostLobby(ITransport net, ILockstepGame game, string hostTeam, string hostName, string hostId, string saveId, IEnumerable<(string Id, string Team, string Name)> known)
	{
		NetSession netSession = new NetSession(net, game, new string[1] { hostTeam }, saveId)
		{
			LocalSlot = 0,
			Lobby = true
		};
		netSession._names[0] = hostName;
		netSession._ids[0] = hostId;
		netSession._myTeam = hostTeam;
		foreach (var item in known ?? Enumerable.Empty<(string, string, string)>())
		{
			if (!string.IsNullOrEmpty(item.Id) && !string.IsNullOrEmpty(item.Team) && item.Team != hostTeam)
			{
				netSession._known[item.Id] = item.Team;
				netSession._knownNames[item.Id] = item.Name;
			}
		}
		netSession.UpdateSeats();
		return netSession;
	}

	public static NetSession JoinLobby(ITransport net, ILockstepGame game, string name, string id, string saveId, int maxHumans = 4)
	{
		NetSession result = new NetSession(net, game, new string[maxHumans], saveId)
		{
			Lobby = true,
			_myName = name,
			_myId = id
		};
		net.Send(0, new Msg
		{
			T = "hello",
			Version = Build,
			Text = "",
			Names = new List<string> { name },
			Save = saveId,
			Id = id
		}.ToJson());
		return result;
	}

	public void ChooseTeam(string team)
	{
		if (!IsHost && !Started)
		{
			_net.Send(0, new Msg
			{
				T = "hello",
				Version = Build,
				Text = team,
				Names = new List<string> { _myName },
				Save = _saveId,
				Id = _myId
			}.ToJson());
		}
	}

	public bool AnnounceStart()
	{
		if (!CanStart)
		{
			return false;
		}
		_net.Broadcast(new Msg
		{
			T = "starting"
		}.ToJson());
		_game.OnStarting();
		return true;
	}

	public bool StartLobby()
	{
		if (!CanStart)
		{
			return false;
		}
		List<(string, string, string, int)> list = _lobby.Where(((string Team, string Name, string Id, int Peer) p) => p.Peer >= 0).ToList();
		_humans.Clear();
		_humans.Add(_myTeam);
		_humans.AddRange(list.Select<(string, string, string, int), string>(((string Team, string Name, string Id, int Peer) p) => p.Team));
		string text = _names[0];
		string text2 = _ids[0];
		Resize(_humans.Count);
		_names[0] = text;
		_ids[0] = text2;
		_slotOfPeer.Clear();
		for (int num = 0; num < list.Count; num++)
		{
			_names[num + 1] = list[num].Item2;
			_ids[num + 1] = list[num].Item3;
			_slotOfPeer[list[num].Item4] = num + 1;
		}
		_net.Broadcast(new Msg
		{
			T = "start",
			Humans = _humans.ToList(),
			Names = _names.ToList(),
			Ids = _ids.ToList()
		}.ToJson());
		Start();
		return true;
	}

	private void Resize(int n)
	{
		_names = new string[n];
		_ids = new string[n];
		_ready = new bool[n];
		_loop = new bool[n];
		_activity = new string[n];
		_unreadyPending = false;
	}

	public static NetSession Join(ITransport net, ILockstepGame game, string wantTeam, string name, string saveId, int maxHumans = 4)
	{
		NetSession result = new NetSession(net, game, new string[maxHumans], saveId);
		net.Send(0, new Msg
		{
			T = "hello",
			Version = Build,
			Text = wantTeam,
			Names = new List<string> { name },
			Save = saveId
		}.ToJson());
		return result;
	}

	private NetSession(ITransport net, ILockstepGame game, IList<string> humans, string saveId)
	{
		_net = net;
		_game = game;
		_saveId = saveId;
		LastSavedId = saveId;
		_humans = humans.ToList();
		_names = new string[_humans.Count];
		_ids = new string[_humans.Count];
		_ready = new bool[_humans.Count];
		_loop = new bool[_humans.Count];
		_activity = new string[_humans.Count];
	}

	public void Pump()
	{
		NetEvent ev;
		while (_net.TryReceive(out ev))
		{
			try
			{
				switch (ev.Kind)
				{
				case NetEventKind.Connected:
					if (IsHost)
					{
						_game.OnStatus($"Player connecting (connection {ev.Peer})...");
					}
					break;
				case NetEventKind.Disconnected:
					OnDisconnected(ev.Peer);
					break;
				case NetEventKind.Message:
					Handle(ev.Peer, Msg.FromJson(ev.Message));
					break;
				}
			}
			catch (Exception ex)
			{
				MpLog.Error("Network message", ex);
			}
		}
	}

	public void SendCommand(Command c)
	{
		if (!Started)
		{
			return;
		}
		if (IsHost)
		{
			c.Seq = ++_nextSeq;
			LastSeq = c.Seq;
			_dayLog.Add(c);
			_net.Broadcast(new Msg
			{
				T = "cmd",
				Cmd = c
			}.ToJson());
		}
		else
		{
			if (!IsHostOrderedOp(c.Op))
			{
				_pendingLocal.Add(c.Local);
			}
			_net.Send(0, new Msg
			{
				T = "cmd",
				Cmd = c
			}.ToJson());
		}
	}

	internal static bool IsHostOrderedOp(string op)
	{
		if (string.IsNullOrEmpty(op))
		{
			return false;
		}
		return op == "playmatch"
			|| op == "ocall"
			|| op.StartsWith("trade-", StringComparison.Ordinal)
			|| op.StartsWith("bet-", StringComparison.Ordinal)
			|| op.StartsWith("scrim-", StringComparison.Ordinal)
			|| op.StartsWith("scrim3d-", StringComparison.Ordinal)
			|| op.StartsWith("pact-", StringComparison.Ordinal);
	}

	public void SetReady(bool ready, bool loop)
	{
		if (!Started || LocalSlot < 0)
		{
			return;
		}
		if (IsHost)
		{
			MarkReady(0, ready, loop);
		}
		else if (ready == _ready[LocalSlot] && !_unreadyPending)
		{
			if (ready)
			{
				_loop[LocalSlot] = loop;
			}
		}
		else if (!_unreadyPending)
		{
			if (ready)
			{
				_ready[LocalSlot] = true;
				_loop[LocalSlot] = loop;
				_net.Send(0, new Msg
				{
					T = "ready",
					Day = Day,
					Loop = loop
				}.ToJson());
			}
			else
			{
				_unreadyPending = true;
				_net.Send(0, new Msg
				{
					T = "unready",
					Day = Day
				}.ToJson());
			}
		}
	}

	public void Chat(string text)
	{
		if (Started)
		{
			string message = new Msg
			{
				T = "chat",
				Slot = LocalSlot,
				Text = text
			}.ToJson();
			if (IsHost)
			{
				_net.Broadcast(message);
			}
			else
			{
				_net.Send(0, message);
			}
		}
	}

	private void Handle(int peer, Msg m)
	{
		string t = m.T;
		if (t == null)
		{
			return;
		}
		if (t == "starting")
		{
			if (!IsHost && Lobby && !Started)
			{
				_game.OnStarting();
			}
			return;
		}
		switch (t.Length)
		{
		case 5:
			switch (t[0])
			{
			case 'h':
				if (t == "hello" && IsHost)
				{
					OnHello(peer, m);
				}
				break;
			case 's':
				if (t == "start" && !IsHost)
				{
					OnStart(m);
				}
				break;
			case 'l':
				if (t == "lobby" && !IsHost)
				{
					OnLobbyState(m);
				}
				break;
			case 'r':
			{
				if (t == "ready" && IsHost && _slotOfPeer.TryGetValue(peer, out var value2))
				{
					MarkReady(value2, ready: true, m.Loop == true);
				}
				break;
			}
			case 'c':
				if (t == "check" && IsHost)
				{
					OnCheck(peer, m);
				}
				break;
			case 'f':
				if (t == "fetch" && IsHost)
				{
					OnFetch(peer, m);
				}
				break;
			}
			break;
		case 7:
			switch (t[0])
			{
			case 'w':
				if (t == "welcome" && !IsHost)
				{
					OnWelcome(m);
				}
				break;
			case 'u':
			{
				if (t == "unready" && IsHost && _slotOfPeer.TryGetValue(peer, out var value4))
				{
					MarkReady(value4, ready: false, loop: false);
					_net.Send(peer, new Msg
					{
						T = "unready-ack",
						Day = Day
					}.ToJson());
				}
				break;
			}
			case 'a':
				if (t == "advance" && !IsHost)
				{
					OnAdvance(m.Day.GetValueOrDefault(), m.Seq.GetValueOrDefault(), m.Plan);
				}
				break;
			}
			break;
		case 6:
			switch (t[0])
			{
			case 'r':
				if (!(t == "reject"))
				{
					if (t == "resync" && !IsHost)
					{
						_game.OnResync();
					}
				}
				else if (!IsHost)
				{
					_game.OnStatus("The host refused: " + m.Text);
				}
				break;
			case 'd':
				if (!(t == "desync"))
				{
					break;
				}
				_desynced = true;
				_game.OnDesync(m.Day.GetValueOrDefault(), m.Text);
				if (!IsHost && _stateSentFor != m.Day.GetValueOrDefault())
				{
					_stateSentFor = m.Day.GetValueOrDefault();
					string text = _game.StateDump(m.Day.GetValueOrDefault());
					if (text != null)
					{
						_net.Send(0, new Msg
						{
							T = "statedump",
							Slot = LocalSlot,
							Day = m.Day,
							Text = text
						}.ToJson());
					}
				}
				break;
			}
			break;
		case 4:
			switch (t[0])
			{
			case 'p':
				if (t == "pick" && !IsHost)
				{
					_game.OnPickTeam(m.Humans ?? new List<string>(), m.Text);
				}
				break;
			case 'c':
				if (t == "chat")
				{
					if (IsHost)
					{
						_net.Broadcast(m.ToJson());
					}
					_game.OnStatus(NameOf(m.Slot ?? (-1)) + ": " + m.Text);
				}
				break;
			}
			break;
		case 3:
			switch (t[1])
			{
			case 'm':
				if (t == "cmd")
				{
					OnCommand(peer, m.Cmd);
				}
				break;
			case 'e':
				if (t == "get" && IsHost)
				{
					OnGet(peer, m.Part.GetValueOrDefault());
				}
				break;
			case 'o':
			{
				if (t == "got" && IsHost && _sending.TryGetValue(peer, out var value3))
				{
					value3.Acked(m.Part ?? (-1));
					if (value3.Finished)
					{
						_sending.Remove(peer);
					}
				}
				break;
			}
			}
			break;
		case 11:
			if (t == "unready-ack" && !IsHost)
			{
				_unreadyPending = false;
				_ready[LocalSlot] = false;
				_loop[LocalSlot] = false;
			}
			break;
		case 8:
			if (t == "newmatch" && !IsHost)
			{
				_ready[LocalSlot] = false;
				_loop[LocalSlot] = false;
				_unreadyPending = false;
				_game.OnNewMatch();
			}
			else if (t == "scrim3d")
			{
				int slotIdx = m.Slot ?? (-1);
				if (IsHost && _slotOfPeer.TryGetValue(peer, out int mappedSlot))
				{
					slotIdx = mappedSlot;
					m.Slot = mappedSlot;
					_net.Broadcast(m.ToJson());
				}
				_game.OnScrim3D(slotIdx, m.Text ?? "");
			}
			else if (t == "activity")
			{
				int slotIdx = m.Slot ?? (-1);
				if (IsHost && _slotOfPeer.TryGetValue(peer, out int mappedSlot))
				{
					slotIdx = mappedSlot;
					m.Slot = mappedSlot;
					_net.Broadcast(m.ToJson());
				}
				if (_activity != null && slotIdx >= 0 && slotIdx < _activity.Length)
				{
					_activity[slotIdx] = m.Text ?? "";
				}
			}
			break;
		case 10:
		{
			if (!(t == "readystate") || IsHost)
			{
				break;
			}
			int? slot = m.Slot;
			if (slot.HasValue)
			{
				int valueOrDefault = slot.GetValueOrDefault();
				if (valueOrDefault >= 0 && valueOrDefault < _ready.Length && valueOrDefault != LocalSlot)
				{
					_ready[valueOrDefault] = m.Loop == true;
				}
			}
			break;
		}
		case 9:
		{
			if (t == "statedump" && IsHost && _slotOfPeer.TryGetValue(peer, out var value))
			{
				_game.OnPeerState(value, m.Day.GetValueOrDefault(), m.Text);
			}
			break;
		}
		}
	}

	private void OnHello(int peer, Msg m)
	{
		if (Started)
		{
			OnRejoin(peer, m);
			return;
		}
		if (Lobby)
		{
			OnLobbyHello(peer, m);
			return;
		}
		if (m.Version != Build)
		{
			Reject(peer, ModCheck.Mismatch(m.Version, Build));
			return;
		}
		if (m.Save != _saveId)
		{
			Reject(peer, $"a different save. You loaded {m.Save}; the host has {_saveId}. Load the host's career (from the same day)");
			return;
		}
		int num = _humans.IndexOf(m.Text);
		if (num <= 0)
		{
			Reject(peer, $"team '{m.Text}' isn't one of this session's other humans ({string.Join(", ", _humans.Skip(1))})");
			return;
		}
		if (_slotOfPeer.TryGetValue(peer, out var value) && value == num)
		{
			MpLog.Info("Ignored a repeated hello from " + m.Text + ".");
			return;
		}
		if (_slotOfPeer.ContainsValue(num))
		{
			Reject(peer, "team '" + m.Text + "' is already taken");
			return;
		}
		_slotOfPeer[peer] = num;
		_names[num] = m.Names?.FirstOrDefault() ?? m.Text;
		_net.Send(peer, new Msg
		{
			T = "welcome",
			Slot = num,
			Humans = _humans,
			Names = _names.ToList(),
			Day = Day
		}.ToJson());
		_game.OnStatus(_names[num] + " joined as " + NewTeam.Shown(m.Text) + ".");
		if (_slotOfPeer.Count == _humans.Count - 1)
		{
			_net.Broadcast(new Msg
			{
				T = "start",
				Names = _names.ToList()
			}.ToJson());
			Start();
		}
	}

	private void OnLobbyHello(int peer, Msg m)
	{
		if (m.Version != Build)
		{
			Reject(peer, ModCheck.Mismatch(m.Version, Build));
			return;
		}
		if (m.Save != _saveId)
		{
			Reject(peer, $"a different save. You loaded {m.Save}; the host has {_saveId}. Load the host's career (from the same day)");
			return;
		}
		string team = m.Text;
		if (string.IsNullOrEmpty(team) && m.Id != null && _known.TryGetValue(m.Id, out var value))
		{
			team = value;
		}
		if (string.IsNullOrEmpty(team))
		{
			SendPick(peer, m.Id, null);
			return;
		}
		if (TakenFor(m.Id, peer).Contains(team))
		{
			SendPick(peer, m.Id, team + " is taken. Pick another team.");
			return;
		}
		string text = m.Names?.FirstOrDefault() ?? team;
		int num = _lobby.FindIndex(((string Team, string Name, string Id, int Peer) p) => p.Peer == peer);
		if (num >= 0)
		{
			_lobby[num] = (team, text, m.Id, peer);
		}
		else
		{
			_lobby.Add((team, text, m.Id, peer));
		}
		UpdateSeats();
		List<Seat> list = _seats.Where((Seat x) => x.Here).ToList();
		_net.Send(peer, new Msg
		{
			T = "welcome",
			Slot = list.FindIndex((Seat x) => x.Team == team),
			Humans = list.Select((Seat x) => x.Team).ToList(),
			Names = list.Select((Seat x) => x.Name).ToList(),
			Day = Day
		}.ToJson());
		BroadcastLobby();
		_game.OnStatus(text + " joined as " + NewTeam.Shown(team) + ".");
	}

	private HashSet<string> TakenFor(string id, int peer)
	{
		HashSet<string> hashSet = new HashSet<string> { _myTeam };
		foreach (var item in _lobby)
		{
			if (item.Peer != peer)
			{
				hashSet.Add(item.Team);
			}
		}
		foreach (KeyValuePair<string, string> item2 in _known)
		{
			if (item2.Key != id)
			{
				hashSet.Add(item2.Value);
			}
		}
		return hashSet;
	}

	private void SendPick(int peer, string id, string note)
	{
		_net.Send(peer, new Msg
		{
			T = "pick",
			Humans = TakenFor(id, peer).ToList(),
			Text = note
		}.ToJson());
	}

	private void UpdateSeats()
	{
		List<Seat> list = new List<Seat>
		{
			new Seat
			{
				Team = _myTeam,
				Name = _names[0],
				Id = _ids[0],
				Here = true
			}
		};
		foreach (var item in _lobby)
		{
			list.Add(new Seat
			{
				Team = item.Team,
				Name = item.Name,
				Id = item.Id,
				Here = (item.Peer >= 0)
			});
		}
		foreach (KeyValuePair<string, string> k in _known)
		{
			if (!_lobby.Any(((string Team, string Name, string Id, int Peer) p) => p.Id == k.Key))
			{
				list.Add(new Seat
				{
					Team = k.Value,
					Name = (_knownNames.TryGetValue(k.Key, out var value) ? value : ""),
					Id = k.Key,
					Here = false
				});
			}
		}
		_seats = list;
		_game.OnLobby();
	}

	private void BroadcastLobby()
	{
		_net.Broadcast(new Msg
		{
			T = "lobby",
			Humans = _seats.Select((Seat x) => x.Team).ToList(),
			Names = _seats.Select((Seat x) => x.Name).ToList(),
			Here = _seats.Select((Seat x) => x.Here).ToList()
		}.ToJson());
	}

	private void OnLobbyState(Msg m)
	{
		List<Seat> list = new List<Seat>();
		int num = 0;
		while (m.Humans != null && num < m.Humans.Count)
		{
			list.Add(new Seat
			{
				Team = m.Humans[num],
				Name = ((m.Names != null && num < m.Names.Count) ? m.Names[num] : ""),
				Here = (m.Here == null || num >= m.Here.Count || m.Here[num])
			});
			num++;
		}
		_seats = list;
		_game.OnLobby();
	}

	private void OnStart(Msg m)
	{
		if (m.Humans != null)
		{
			_humans.Clear();
			_humans.AddRange(m.Humans);
			Resize(_humans.Count);
			for (int i = 0; i < _humans.Count; i++)
			{
				_names[i] = ((m.Names != null && i < m.Names.Count) ? m.Names[i] : "");
				_ids[i] = ((m.Ids != null && i < m.Ids.Count) ? m.Ids[i] : null);
			}
			LocalSlot = _humans.IndexOf(_myTeam);
			if (LocalSlot < 0)
			{
				_game.OnStatus("The host started before this PC had its seat. Asking for it again...");
				_net.Send(0, new Msg
				{
					T = "hello",
					Version = Build,
					Text = "",
					Names = new List<string> { _myName },
					Save = _saveId,
					Id = _myId
				}.ToJson());
				return;
			}
		}
		else if (m.Names != null)
		{
			for (int j = 0; j < m.Names.Count && j < _names.Length; j++)
			{
				_names[j] = m.Names[j];
			}
		}
		Start();
	}

	private void OnRejoin(int peer, Msg m)
	{
		if (m.Version != Build)
		{
			Reject(peer, ModCheck.Mismatch(m.Version, Build));
			return;
		}
		if (string.IsNullOrEmpty(m.Text) && m.Id != null && _ids != null)
		{
			for (int i = 1; i < _ids.Length; i++)
			{
				if (_ids[i] == m.Id)
				{
					m.Text = _humans[i];
				}
			}
		}
		int slot = _humans.IndexOf(m.Text);
		if (slot <= 0)
		{
			Reject(peer, Lobby ? "the host has already started this session without your team. Join the next session they host; your club waits for you (the AI runs it meanwhile)" : ("team '" + m.Text + "' isn't one of this session's humans"));
		}
		else
		{
			if (_backFromLastSave.Contains(peer))
			{
				return;
			}
			if (_slotOfPeer.TryGetValue(peer, out var value) && value == slot)
			{
				_net.Send(peer, new Msg
				{
					T = "welcome",
					Slot = slot,
					Humans = _humans,
					Names = _names.ToList(),
					Day = Day
				}.ToJson());
				foreach (Command item in _dayLog)
				{
					_net.Send(peer, new Msg
					{
						T = "cmd",
						Cmd = item
					}.ToJson());
				}
				_net.Send(peer, new Msg
				{
					T = "start",
					Humans = (Lobby ? _humans.ToList() : null),
					Names = _names.ToList(),
					Ids = _ids.ToList()
				}.ToJson());
				MpLog.Event("seat-resent", m.Text);
				return;
			}
			foreach (int item2 in _slotOfPeer.Where(delegate(KeyValuePair<int, int> kv)
			{
				KeyValuePair<int, int> keyValuePair = kv;
				return keyValuePair.Value == slot;
			}).Select(delegate(KeyValuePair<int, int> kv)
			{
				KeyValuePair<int, int> keyValuePair = kv;
				return keyValuePair.Key;
			}).ToList())
			{
				_slotOfPeer.Remove(item2);
			}
			string text = _game.CurrentSaveId();
			if (m.Save != text && _game.RejoinReloadsEveryone && m.Save == LastSavedId)
			{
				_slotOfPeer[peer] = slot;
				_backFromLastSave.Add(peer);
				_names[slot] = m.Names?.FirstOrDefault() ?? m.Text;
				_ready[slot] = false;
				_loop[slot] = false;
				_net.Send(peer, new Msg
				{
					T = "chat",
					Slot = 0,
					Text = "You're back with the last saved day; everyone reloads it now."
				}.ToJson());
				MpLog.Event("rejoin-from-last-save", m.Text + ": " + m.Save);
				_game.OnStatus(_names[slot] + " is back with the last saved day (" + m.Save + ").");
				_game.OnRejoined(slot);
				return;
			}
			if (m.Save != text)
			{
				string text2 = ((_game.RejoinReloadsEveryone && LastSavedId != text) ? ("load the host's last saved day (" + LastSavedId + ")") : ("load your save from the end of the last shared day (" + text + ")"));
				Reject(peer, "to rejoin, " + text2 + "; you loaded " + m.Save);
				return;
			}
			_slotOfPeer[peer] = slot;
			_names[slot] = m.Names?.FirstOrDefault() ?? m.Text;
			_ready[slot] = false;
			_loop[slot] = false;
			_net.Send(peer, new Msg
			{
				T = "welcome",
				Slot = slot,
				Humans = _humans,
				Names = _names.ToList(),
				Day = Day
			}.ToJson());
			foreach (Command item3 in _dayLog)
			{
				_net.Send(peer, new Msg
				{
					T = "cmd",
					Cmd = item3
				}.ToJson());
			}
			_net.Send(peer, new Msg
			{
				T = "start",
				Humans = (Lobby ? _humans.ToList() : null),
				Names = _names.ToList(),
				Ids = _ids.ToList()
			}.ToJson());
			_net.Broadcast(new Msg
			{
				T = "chat",
				Slot = slot,
				Text = "rejoined"
			}.ToJson());
			_game.OnStatus($"{_names[slot]} rejoined as {NewTeam.Shown(m.Text)} ({_dayLog.Count} actions of today resent).");
			_game.OnRejoined(slot);
		}
	}

	private void Reject(int peer, string reason)
	{
		_net.Send(peer, new Msg
		{
			T = "reject",
			Text = reason
		}.ToJson());
		_game.OnStatus("Refused a player: " + reason);
	}

	private void OnWelcome(Msg m)
	{
		LocalSlot = m.Slot ?? (-1);
		if (m.Humans != null && LocalSlot >= 0 && LocalSlot < m.Humans.Count)
		{
			_myTeam = m.Humans[LocalSlot];
		}
		if (Lobby && !Started)
		{
			OnLobbyState(m);
			_game.OnStatus("Joined as " + _myTeam + "; waiting for the host to start...");
			return;
		}
		for (int i = 0; i < _humans.Count && i < m.Humans.Count; i++)
		{
			_humans[i] = m.Humans[i];
		}
		_humans.RemoveRange(m.Humans.Count, _humans.Count - m.Humans.Count);
		for (int j = 0; j < m.Names.Count && j < _names.Length; j++)
		{
			_names[j] = m.Names[j];
		}
		Day = m.Day.GetValueOrDefault();
		_game.OnStatus("Joined as " + _humans[LocalSlot] + "; waiting for the session to start...");
	}

	private void Start()
	{
		if (Started)
		{
			return;
		}
		Started = true;
		_game.OnStarted(_humans, LocalSlot);
		foreach (Command item in _early)
		{
			_game.Apply(item);
		}
		_early.Clear();
	}

	private void OnCommand(int peer, Command c)
	{
		if (c == null)
		{
			return;
		}
		if (IsHost)
		{
			if (!_slotOfPeer.TryGetValue(peer, out var value) || value != c.Slot)
			{
				MpLog.Warn($"Command from connection {peer} claims slot {c.Slot}; ignored.");
			}
			else
			{
				c.Seq = ++_nextSeq;
				LastSeq = c.Seq;
				_dayLog.Add(c);
				_net.Broadcast(new Msg
				{
					T = "cmd",
					Cmd = c
				}.ToJson());
				_game.Apply(c);
			}
		}
		else if (c.Seq > 0 && c.Seq <= LastSeq)
		{
			MpLog.Event("cmd-repeat", $"#{c.Seq} {c.Op} (this PC is at #{LastSeq}): skipped");
		}
		else
		{
			LastSeq = c.Seq;
			if (!Started)
			{
				_early.Add(c);
			}
			else if (c.Slot != LocalSlot || !_pendingLocal.Remove(c.Local))
			{
				_game.Apply(c);
			}
		}
	}

	private void MarkReady(int slot, bool ready, bool loop)
	{
		_ready[slot] = ready;
		_loop[slot] = loop && ready;
		_net.Broadcast(new Msg
		{
			T = "readystate",
			Slot = slot,
			Loop = ready
		}.ToJson());
		TryAdvance();
	}

	private void TryAdvance()
	{
		if (!IsHost || !Started || _desynced)
		{
			return;
		}
		for (int i = 0; i < _ready.Length; i++)
		{
			if (!_ready[i] || !IsConnected(i))
			{
				return;
			}
		}
		if (!TookBackForNewMatches())
		{
			_game.FlushLocal();
			Day++;
			_dayLog.Clear();
			_tookBackFor.Clear();
			_net.Broadcast(new Msg
			{
				T = "advance",
				Day = Day,
				Seq = _nextSeq,
				Plan = _game.DayPlan()
			}.ToJson());
			AdvanceResult result = _game.Advance(Day);
			_hostHashes[Day] = result.Hash;
			AfterAdvance(result);
		}
	}

	private bool TookBackForNewMatches()
	{
		IReadOnlyList<(int, string)> readOnlyList;
		try
		{
			readOnlyList = _game.MatchesToPlay();
		}
		catch (Exception ex)
		{
			MpLog.Error("Matches still to play", ex);
			return false;
		}
		List<int> list = new List<int>();
		foreach (var (num, text) in readOnlyList)
		{
			if (num >= 0 && num < _ready.Length && text != null && _tookBackFor.Add(text) && !list.Contains(num))
			{
				list.Add(num);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		foreach (int item in list)
		{
			_ready[item] = false;
			_loop[item] = false;
			_net.Broadcast(new Msg
			{
				T = "readystate",
				Slot = item,
				Loop = false
			}.ToJson());
			if (item == LocalSlot)
			{
				_game.OnNewMatch();
				continue;
			}
			foreach (KeyValuePair<int, int> item2 in _slotOfPeer)
			{
				if (item2.Value == item)
				{
					_net.Send(item2.Key, new Msg
					{
						T = "newmatch",
						Day = Day
					}.ToJson());
				}
			}
		}
		MpLog.Event("vote-taken-back", $"day {Day}: a match to play first for {string.Join(", ", list.Select(NameOf))}");
		return true;
	}

	private void OnAdvance(int day, long seq, string plan)
	{
		if (seq != LastSeq)
		{
			MpLog.Warn($"Day {day}: host had sent up to action {seq}, this PC has {LastSeq}.");
		}
		Day = day;
		if (plan != null)
		{
			_game.OnDayPlan(plan);
		}
		AdvanceResult result = _game.Advance(day);
		_net.Send(0, new Msg
		{
			T = "check",
			Day = day,
			Hash = result.Hash
		}.ToJson());
		AfterAdvance(result);
	}

	private void AfterAdvance(AdvanceResult result)
	{
		for (int i = 0; i < _ready.Length; i++)
		{
			bool flag = result.Blocked != null && result.Blocked.Contains(i);
			_ready[i] = _loop[i] && !flag;
			if (!_ready[i])
			{
				_loop[i] = false;
			}
		}
		if (IsHost)
		{
			TryAdvance();
		}
	}

	private void OnCheck(int peer, Msg m)
	{
		if (!_slotOfPeer.TryGetValue(peer, out var value))
		{
			return;
		}
		int valueOrDefault = m.Day.GetValueOrDefault();
		if (_hostHashes.TryGetValue(valueOrDefault, out var value2))
		{
			if (value2 == m.Hash)
			{
				MpLog.Event("checksum-ok", $"day {valueOrDefault} slot {value}");
				return;
			}
			_desynced = true;
			_differed.Add(value);
			string text = $"{NameOf(value)} ({NewTeam.Shown(_humans[value])}) differs from the host on day {valueOrDefault}: {m.Hash} vs {value2}";
			_net.Broadcast(new Msg
			{
				T = "desync",
				Day = valueOrDefault,
				Text = text
			}.ToJson());
			_game.OnDesync(valueOrDefault, text);
		}
	}

	public void Resync()
	{
		_net.Broadcast(new Msg
		{
			T = "resync"
		}.ToJson());
	}

	private void OnFetch(int peer, Msg m)
	{
		if (m.Version != Build)
		{
			_net.Send(peer, new Msg
			{
				T = "career-refused",
				Text = ModCheck.Mismatch(m.Version, Build)
			}.ToJson());
			return;
		}
		string text = null;
		try
		{
			for (int i = 0; i < 3; i++)
			{
				text = _game.CareerManifest();
				if (text != null)
				{
					byte[] value = _game.CareerArchive();
					if (_game.CareerManifest() == text)
					{
						_offered[peer] = value;
						break;
					}
					continue;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Listing the career for a friend", ex);
		}
		_net.Send(peer, (text == null) ? new Msg
		{
			T = "career-wait",
			Text = "The host hasn't loaded the shared career yet."
		}.ToJson() : new Msg
		{
			T = "career",
			Text = text
		}.ToJson());
	}

	private void OnGet(int peer, int fromPart)
	{
		byte[] array;
		try
		{
			array = (_offered.TryGetValue(peer, out var value) ? value : _game.CareerArchive());
		}
		catch (Exception ex)
		{
			MpLog.Error("Packing the career for a friend", ex);
			_net.Send(peer, new Msg
			{
				T = "career-refused",
				Text = "the host couldn't pack the career: " + ex.GetBaseException().Message
			}.ToJson());
			return;
		}
		if (array == null)
		{
			_net.Send(peer, new Msg
			{
				T = "career-wait",
				Text = "The host hasn't loaded the shared career yet."
			}.ToJson());
			return;
		}
		CareerSender careerSender = new CareerSender(array, delegate(string json)
		{
			_net.Send(peer, json);
		}, fromPart);
		_sending[peer] = careerSender;
		MpLog.Event("career-send", $"connection {peer}: {array.Length} bytes in {careerSender.Parts} parts from part {fromPart}");
		careerSender.SendMore();
	}

	private void OnDisconnected(int peer)
	{
		_sending.Remove(peer);
		_offered.Remove(peer);
		if (IsHost && Lobby && !Started)
		{
			int num = _lobby.FindIndex(((string Team, string Name, string Id, int Peer) p) => p.Peer == peer);
			if (num >= 0)
			{
				(string, string, string, int) tuple = _lobby[num];
				_lobby.RemoveAt(num);
				UpdateSeats();
				BroadcastLobby();
				_game.OnStatus(tuple.Item2 + " (" + tuple.Item1 + ") left the waiting room.");
			}
		}
		else if (IsHost)
		{
			if (_slotOfPeer.TryGetValue(peer, out var value))
			{
				_slotOfPeer.Remove(peer);
				_ready[value] = false;
				_game.OnStatus(NameOf(value) + " (" + _humans[value] + ") disconnected. The day can't move on until they rejoin.");
			}
		}
		else
		{
			_game.OnStatus("Lost the connection to the host.");
		}
	}
}
