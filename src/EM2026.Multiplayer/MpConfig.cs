using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace EM2026.Multiplayer;

public static class MpConfig
{
	public static ConfigEntry<string> Mode;

	public static ConfigEntry<string> Humans;

	public static ConfigEntry<string> Team;

	public static ConfigEntry<string> Transport;

	public static ConfigEntry<string> Address;

	public static ConfigEntry<int> Port;

	public static ConfigEntry<string> PlayerName;

	public static ConfigEntry<string> ManagerName;

	public static ConfigEntry<int> HotseatSlot;

	public static ConfigEntry<KeyCode> SwitchKey;

	public static ConfigEntry<KeyCode> OverlayKey;

	public static ConfigEntry<KeyCode> UnreadyKey;

	public static ConfigEntry<bool> AutoLoad;

	public static ConfigEntry<int> SaveEveryDays;

	public static ConfigEntry<KeyCode> SaveTodayKey;

	public static ConfigEntry<KeyCode> HostPanelKey;

	public static ConfigEntry<bool> PerfFpsUnlock;

	public static ConfigEntry<int> PerfTargetFps;

	public static ConfigEntry<bool> PerfSmoothGc;

	public static ConfigEntry<bool> PerfMemoryGuard;

	public static ConfigEntry<bool> PerfMatchThreadSafety;

	public static ConfigEntry<bool> PerfStripStackTraces;

	public static ConfigEntry<bool> PerfQuietConsole;

	public static ConfigEntry<bool> PerfDisableHiddenRaycasters;

	public static string ArgMode;

	private static ConfigFile _cfg;

	public static void Save()
	{
		try
		{
			_cfg?.Save();
		}
		catch
		{
		}
	}

	public static void Bind(ConfigFile cfg)
	{
		_cfg = cfg;
		Mode = cfg.Bind("Session", "Mode", "off", "Only for tests, given on the command line (-mp-mode). Players use the Multiplayer button on the main menu; this file's value is ignored.");
		Humans = cfg.Bind("Session", "Humans", "", "Host and hotseat: the human teams, comma-separated, by name as the game shows them (or by id). The first must be the save's own team.");
		Team = cfg.Bind("Session", "Team", "", "Join: the team you play, by name as the game shows it (or by id); one of the host's Humans.");
		Transport = cfg.Bind("Session", "Transport", "tcp", "tcp (address and port; LAN, VPN or a forwarded port) or steam (the host's SteamID, no ports to open).");
		Address = cfg.Bind("Session", "Address", "127.0.0.1", "Join: the host's SteamID (steam: 17 digits; the host's game shows it and copies it to their clipboard) or IP address (tcp).");
		Port = cfg.Bind("Session", "Port", 27315, "Host and join: TCP port.");
		PlayerName = cfg.Bind("Session", "PlayerName", "Player", "Your name as the others see it.");
		ManagerName = cfg.Bind("Session", "ManagerName", "", "Имя/ник вашего менеджера в совместной карьере (если пусто — используется ник Steam).");
		HotseatSlot = cfg.Bind("Session", "HotseatSlot", 0, "Hotseat: which human (0 = first) is at the keyboard when the career loads.");
		SwitchKey = cfg.Bind("Keys", "SwitchHuman", KeyCode.F8, "Hotseat: hand the keyboard to the next human.");
		OverlayKey = cfg.Bind("Keys", "ToggleOverlay", KeyCode.F9, "Show or hide the multiplayer status box.");
		UnreadyKey = cfg.Bind("Keys", "Unready", KeyCode.F7, "Online: take back your Continue so you can act again.");
		SaveEveryDays = cfg.Bind("Session", "SaveEveryDays", 1, "Host, careers with iamgri's mod: save the shared career every this many game days (1 = every day). Saving takes a second or two of every day change; with 7, six days in seven move on that much faster. The price: quitting, or reloading after an out-of-sync or a rejoin, takes everyone back to the last saved day (up to that many days). The host can press SaveToday before quitting to save at the end of the current day.");
		SaveTodayKey = cfg.Bind("Keys", "SaveToday", KeyCode.F6, "Host, when SaveEveryDays is more than 1: save at the end of the current day (press it before the last day you play).");
		HostPanelKey = cfg.Bind("Keys", "HostPanel", KeyCode.F10, "Host: open the host panel (club money, player ratings, contracts, moves, VRS points). Every edit is written to every PC's event log.");
		AutoLoad = cfg.Bind("Session", "AutoLoad", defaultValue: true, "After an out-of-sync, every PC reloads the host's last saved day by itself. Set to false to do that by hand instead.");
		PerfFpsUnlock = cfg.Bind("Performance", "EnableFpsUnlock", defaultValue: true, "Разблокировка FPS в меню/интерфейсе (не влияет на 3D-матч и синхронизацию).");
		PerfTargetFps = cfg.Bind("Performance", "TargetFps", 165, "Лимит FPS в меню/интерфейсе (0 = как в игре, -1 = без лимита).");
		PerfSmoothGc = cfg.Bind("Performance", "SmoothIncrementalGC", defaultValue: true, "Ограничение кванта сборщика мусора (4 мс) в UI для плавного интерфейса.");
		PerfMemoryGuard = cfg.Bind("Performance", "EnableMemoryGuard", defaultValue: true, "Мягкая очистка памяти в меню при росте кучи > 512 МБ (защита от крашей/фризов в долгих карьерах).");
		PerfMatchThreadSafety = cfg.Bind("Performance", "ThreadSafeAIMatches", defaultValue: true, "Снимок списка ИИ-матчей в MatchesEngine.ProcessAIMatches (защита от краша Collection was modified).");
		PerfStripStackTraces = cfg.Bind("Performance", "StripUnityLogStackTraces", defaultValue: true, "Отключить сбор стектрейсов для обычных Unity Debug.Log/Warning (ускоряет игру, ошибки сохраняются).");
		PerfQuietConsole = cfg.Bind("Performance", "QuietConsoleInfo", defaultValue: true, "Скрыть лишний Info-спам iamgri mod в окне консоли (предупреждения и ошибки видны).");
		PerfDisableHiddenRaycasters = cfg.Bind("Performance", "DisableHiddenRaycasters", defaultValue: true, "Отключить GraphicRaycaster у скрытых ванильных окон под скином iamgri.");
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		bool saveOnConfigSet = cfg.SaveOnConfigSet;
		cfg.SaveOnConfigSet = false;
		for (int i = 0; i + 1 < commandLineArgs.Length; i++)
		{
			string text = commandLineArgs[i + 1];
			switch (commandLineArgs[i].ToLowerInvariant())
			{
			case "-mp-mode":
				Mode.Value = text;
				ArgMode = text.Trim().ToLowerInvariant();
				break;
			case "-mp-humans":
				Humans.Value = text;
				break;
			case "-mp-team":
				Team.Value = text;
				break;
			case "-mp-transport":
				Transport.Value = text;
				break;
			case "-mp-address":
				Address.Value = text;
				break;
			case "-mp-port":
			{
				if (int.TryParse(text, out var result))
				{
					Port.Value = result;
				}
				break;
			}
			case "-mp-name":
				PlayerName.Value = text;
				break;
			case "-mp-autoload":
				AutoLoad.Value = text != "0" && !text.Equals("false", StringComparison.OrdinalIgnoreCase);
				break;
			}
		}
		cfg.SaveOnConfigSet = saveOnConfigSet;
	}

	public static List<string> HumanList()
	{
		return (from s in (Humans.Value ?? "").Split(',')
			select s.Trim() into s
			where s.Length > 0
			select s).ToList();
	}
}
