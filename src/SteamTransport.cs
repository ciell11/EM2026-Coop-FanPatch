using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Steamworks;

namespace EM2026.Multiplayer.Net;

public sealed class SteamTransport : ITransport, IDisposable
{
	public const int GameChannel = 0;

	private const int MaxPieceBytes = 204800;

	private const double KeepAliveSeconds = 3.0;

	private const double ResendSeconds = 4.0;

	private const double SilenceSeconds = 120.0;

	private const int MaxPacketsPerPoll = 64;

	private readonly int _channel;

	private readonly ConcurrentQueue<NetEvent> _inbox = new ConcurrentQueue<NetEvent>();

	private readonly ConcurrentQueue<(ulong Id, string Why)> _failures = new ConcurrentQueue<(ulong, string)>();

	private readonly Dictionary<ulong, int> _peerOf = new Dictionary<ulong, int>();

	private readonly Dictionary<int, ulong> _idOf = new Dictionary<int, ulong>();

	private readonly Dictionary<int, MemoryStream> _partial = new Dictionary<int, MemoryStream>();

	private readonly Dictionary<int, double> _lastHeard = new Dictionary<int, double>();

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private double _lastKeepAlive;

	private int _nextPeer = 1;

	private volatile bool _closed;

	private readonly ulong _hostId;

	private bool _contact;

	private readonly List<string> _unanswered = new List<string>();

	private double _lastResend;

	private bool _toldWaiting;

	public bool IsHost { get; }

	public IReadOnlyCollection<int> Peers => new List<int>(_idOf.Keys);

	public static ulong LocalId => SteamClient.SteamId;

	private double Now => _clock.Elapsed.TotalSeconds;

	private SteamTransport(bool host, ulong hostId, int channel)
	{
		IsHost = host;
		_hostId = hostId;
		_channel = channel;
	}

	public static bool Available(out string why, bool fromMenu = false)
	{
		string text = " Закройте игру, полностью выйдите из Steam (Steam → Выход), откройте Steam снова и запустите игру из Steam.";
		try
		{
			if (!SteamClient.IsValid)
			{
				why = (fromMenu ? ("Steam не подключился к игре в этом запуске." + text) : "Steam недоступен в этой сессии. Запустите игру из Steam или укажите Transport = tcp.");
				return false;
			}
			if (!SteamClient.IsLoggedOn)
			{
				why = (fromMenu ? "Steam не в сети. Перейдите в онлайн в Steam и попробуйте снова." : "Steam не в сети. Перейдите в онлайн или укажите Transport = tcp.");
				return false;
			}
			if (SteamNetworking.Internal == null)
			{
				why = "Сетевой модуль Steam не запущен." + (fromMenu ? text : " Укажите Transport = tcp.");
				return false;
			}
		}
		catch (Exception ex)
		{
			why = "Steam недоступен (" + ex.GetBaseException().Message + ")." + (fromMenu ? text : " Укажите Transport = tcp.");
			return false;
		}
		why = null;
		return true;
	}

	public static SteamTransport Host()
	{
		SteamTransport steamTransport = new SteamTransport(host: true, 0uL, 0);
		steamTransport.Hook((ulong _) => true);
		return steamTransport;
	}

	public static SteamTransport Join(ulong hostId, int channel = 0)
	{
		SteamTransport steamTransport = new SteamTransport(host: false, hostId, channel);
		steamTransport.Hook((ulong id) => id == hostId);
		steamTransport._peerOf[hostId] = 0;
		steamTransport._idOf[0] = hostId;
		steamTransport._inbox.Enqueue(new NetEvent
		{
			Kind = NetEventKind.Connected,
			Peer = 0
		});
		return steamTransport;
	}

	private void Hook(Func<ulong, bool> accept)
	{
		SteamNetworking.AllowP2PPacketRelay(allow: true);
		SteamNetworking.OnP2PSessionRequest = (Action<SteamId>)delegate(SteamId id)
		{
			if (!_closed && accept(id))
			{
				SteamNetworking.AcceptP2PSessionWithUser(id);
			}
		};
		SteamNetworking.OnP2PConnectionFailed = (Action<SteamId, P2PSessionError>)delegate(SteamId id, P2PSessionError error)
		{
			if (!_closed)
			{
				_failures.Enqueue((id, error.ToString()));
			}
		};
	}

	public void Send(int peer, string message)
	{
		if (!IsHost)
		{
			peer = 0;
		}
		if (_idOf.TryGetValue(peer, out var value))
		{
			if (!IsHost && !_contact)
			{
				_unanswered.Add(message);
			}
			SendTo(value, message);
		}
	}

	public void Broadcast(string message)
	{
		foreach (ulong item in new List<ulong>(_idOf.Values))
		{
			SendTo(item, message);
		}
	}

	private void SendTo(ulong id, string message)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(message);
		int num = 0;
		do
		{
			int num2 = Math.Min(204800, bytes.Length - num);
			bool flag = num + num2 >= bytes.Length;
			byte[] managed = new byte[num2 + 1];
			managed[0] = (byte)(flag ? 77u : 67u);
			if (num2 > 0)
			{
				Buffer.BlockCopy(bytes, num, managed, 1, num2);
			}
			Il2CppStructArray<byte> il2CppStructArray = new Il2CppStructArray<byte>(managed);
			if (!SteamNetworking.SendP2PPacket(id, il2CppStructArray, num2 + 1, _channel))
			{
				MpLog.Info($"Steam: sending to {id} failed.");
			}
			num += num2;
		}
		while (num < bytes.Length);
	}

	private void SendKeepAlive(ulong id)
	{
		Il2CppStructArray<byte> il2CppStructArray = new Il2CppStructArray<byte>(1L);
		il2CppStructArray[0] = 75;
		SteamNetworking.SendP2PPacket(id, il2CppStructArray, 1, _channel);
	}

	public bool TryReceive(out NetEvent ev)
	{
		if (_inbox.IsEmpty && !_closed)
		{
			Poll();
		}
		return _inbox.TryDequeue(out ev);
	}

	private void Poll()
	{
		double now = Now;
		uint msgSize;
		int packetsRead = 0;
		while (packetsRead < MaxPacketsPerPoll && SteamNetworking.IsP2PPacketAvailable(out msgSize, _channel))
		{
			packetsRead++;
			Il2CppStructArray<byte> il2CppStructArray = new Il2CppStructArray<byte>(Math.Max(1, (int)msgSize));
			SteamId steamid = 0uL;
			if (!SteamNetworking.ReadP2PPacket(il2CppStructArray, ref msgSize, ref steamid, _channel))
			{
				break;
			}
			ulong num = steamid;
			if (!_peerOf.TryGetValue(num, out var value))
			{
				if (!IsHost)
				{
					continue;
				}
				value = _nextPeer++;
				_peerOf[num] = value;
				_idOf[value] = num;
				_inbox.Enqueue(new NetEvent
				{
					Kind = NetEventKind.Connected,
					Peer = value
				});
			}
			_lastHeard[value] = now;
			if (!IsHost && !_contact)
			{
				_contact = true;
				_unanswered.Clear();
				MpLog.Info("Steam: the host answered.");
			}
			if (msgSize == 0)
			{
				continue;
			}
			byte[] managed = il2CppStructArray;
			char c = (char)managed[0];
			if (c != 'K')
			{
				if (!_partial.TryGetValue(value, out var value2))
				{
					MemoryStream memoryStream = (_partial[value] = new MemoryStream());
					value2 = memoryStream;
				}
				if (msgSize > 1)
				{
					value2.Write(managed, 1, (int)msgSize - 1);
				}
				if (c == 'M')
				{
					_inbox.Enqueue(new NetEvent
					{
						Kind = NetEventKind.Message,
						Peer = value,
						Message = Encoding.UTF8.GetString(value2.GetBuffer(), 0, (int)value2.Length)
					});
					value2.SetLength(0L);
				}
			}
		}
		(ulong, string) result;
		while (_failures.TryDequeue(out result))
		{
			Lost(result.Item1, result.Item2);
		}
		if (!IsHost && !_contact)
		{
			if (!(now - _lastResend >= 4.0))
			{
				return;
			}
			_lastResend = now;
			if (!_toldWaiting)
			{
				_toldWaiting = true;
				MpLog.Info($"Steam: waiting for the host ({_hostId}) to answer...");
			}
			{
				foreach (string item in _unanswered)
				{
					SendTo(_hostId, item);
				}
				return;
			}
		}
		if (now - _lastKeepAlive >= 3.0)
		{
			_lastKeepAlive = now;
			foreach (ulong item2 in new List<ulong>(_idOf.Values))
			{
				SendKeepAlive(item2);
			}
		}
		foreach (int item3 in new List<int>(_idOf.Keys))
		{
			if (_lastHeard.TryGetValue(item3, out var value3) && now - value3 > 45.0)
			{
				Lost(_idOf[item3], $"nothing heard for {45.0:0} seconds");
			}
		}
	}

	private void Lost(ulong id, string why)
	{
		int value;
		if (!IsHost && !_contact)
		{
			MpLog.Info("Steam: no route to the host yet (" + why + "); still trying.");
		}
		else if (_peerOf.TryGetValue(id, out value))
		{
			_peerOf.Remove(id);
			_idOf.Remove(value);
			_partial.Remove(value);
			_lastHeard.Remove(value);
			SteamNetworking.CloseP2PSessionWithUser(id);
			MpLog.Info($"Steam: connection to {id} lost: {why}");
			_inbox.Enqueue(new NetEvent
			{
				Kind = NetEventKind.Disconnected,
				Peer = value
			});
		}
	}

	public void Dispose()
	{
		_closed = true;
		foreach (ulong value in _idOf.Values)
		{
			SteamNetworking.CloseP2PSessionWithUser(value);
		}
		_idOf.Clear();
		_peerOf.Clear();
		SteamNetworking.OnP2PSessionRequest = null;
		SteamNetworking.OnP2PConnectionFailed = null;
	}
}
