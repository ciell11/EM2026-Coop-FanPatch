using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace EM2026.Multiplayer;

internal static class ModCheck
{
	private const string IamgriGuid = "com.gri.emskin";

	private const string IamgriMark = " iamgri ";

	private const string FilesMark = " files ";

	private const string RulesMark = " rules ";

	internal static readonly string[] IamgriTested = new string[1] { "4.1.1" };

	internal static readonly string[] IamgriRuleNames = new string[22]
	{
		"Mod.GameplayChanges", "Calendar.Tier1", "Calendar.Tiers2to4", "Calendar.Tier3PerYear", "Calendar.Tier4PerYear", "Calendar.Invites", "Calendar.RealFormats", "Calendar.OnlineDoubleRounds", "Game.TournamentGuard", "Game.FastOffersMode",
		"Game.FastActiveOfferMode", "Game.FastTeamOffersMode", "Game.FastAgreedDealMode", "Game.FastPendingTransfersMode", "Game.FastPendingMode", "Finances.AutoAllocate", "Loans.NoLoanLimitForYourClub", "Mail.AnalystOneAtATime", "Match.MapPools", "Match.RealVeto",
		"VRS.RealStandings", "VRS.StartPointsAsRating"
	};

	private static readonly string[] IamgriRuleDefaults = new string[22]
	{
		"true", "true", "true", "185", "550", "true", "true", "true", "true", "fast",
		"fast", "fast", "fast", "fast", "fast:9", "true", "true", "true", "true", "true",
		"true", "true"
	};

	private static readonly string[] IamgriDataFolders = new string[3] { "world", "teams", "calendar" };

	public static System.Collections.Generic.List<string> OtherMods()
	{
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mp-allowmods") >= 0)
		{
			return list;
		}
		foreach (System.Collections.Generic.KeyValuePair<string, PluginInfo> plugin in IL2CPPChainloader.Instance.Plugins)
		{
			PluginInfo value = plugin.Value;
			string text = value?.Metadata?.GUID ?? plugin.Key;
			if (text == "local.em2026.multiplayer" || text == "local.em2026.determinismtest" || text == "local.iamgri.better")
			{
				continue;
			}
			string fileName = Path.GetFileName(value?.Location ?? "");
			if (IsIamgri(text, fileName))
			{
				string text2 = IamgriVersion();
				if (!IamgriSupported(text2))
				{
					list.Add($"EMSkin.dll (iamgri {((text2.Length > 0) ? text2 : "неизвестной версии: нет BepInEx/emskin/version.txt")}; совместная игра работает с iamgri {string.Join(" или ", IamgriTested)})");
				}
			}
			else if (!fileName.StartsWith("EM2026.ModKit.", StringComparison.OrdinalIgnoreCase) && !string.Equals(fileName, "IamgriBetter.dll", StringComparison.OrdinalIgnoreCase))
			{
				list.Add((!string.IsNullOrEmpty(fileName)) ? fileName : (value?.Metadata?.Name ?? text));
			}
		}
		return list;
	}

	public static string TeamId(string typed)
	{
		typed = (typed ?? "").Trim();
		if (typed.Length == 0)
		{
			return typed;
		}
		Il2CppSystem.Collections.Generic.IReadOnlyList<DataTeam> list = DataBase<DataTeams, DataTeam>.List;
		int count = list.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataTeam>>().Count;
		string text = null;
		for (int i = 0; i < count; i++)
		{
			DataTeam dataTeam = list[i];
			if (dataTeam != null)
			{
				if (string.Equals(dataTeam.Id, typed, StringComparison.Ordinal))
				{
					return dataTeam.Id;
				}
				if (text == null && (string.Equals(dataTeam.Id, typed, StringComparison.OrdinalIgnoreCase) || string.Equals(dataTeam.Name, typed, StringComparison.OrdinalIgnoreCase)))
				{
					text = dataTeam.Id;
				}
			}
		}
		return text ?? typed;
	}

	public static string BuildId()
	{
		Assembly assembly = typeof(MpPlugin).Assembly;
		string text = $"{"em2026-mp-1"} game {Application.version} mod {assembly.GetName().Version} build {assembly.ManifestModule.ModuleVersionId.ToString("N").Substring(0, 8)}";
		string betterHash = IamgriBetterHash();
		if (!string.IsNullOrEmpty(betterHash))
		{
			text = text + " better " + betterHash;
		}
		if (IamgriLoaded())
		{
			text = text + " iamgri " + IamgriVersion() + " files " + IamgriFiles() + " rules " + IamgriRules();
		}
		return text;
	}

	private static string IamgriBetterHash()
	{
		try
		{
			foreach (System.Collections.Generic.KeyValuePair<string, PluginInfo> plugin in IL2CPPChainloader.Instance.Plugins)
			{
				PluginInfo value = plugin.Value;
				string guid = value?.Metadata?.GUID ?? plugin.Key;
				string loc = value?.Location ?? "";
				if (guid == "local.iamgri.better" || string.Equals(Path.GetFileName(loc), "IamgriBetter.dll", StringComparison.OrdinalIgnoreCase))
				{
					if (File.Exists(loc))
					{
						using SHA256 sha = SHA256.Create();
						return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(loc)), 0, 4).Replace("-", "");
					}
					return "present";
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static string Mismatch(string theirs, string host)
	{
		if (theirs == null)
		{
			theirs = "";
		}
		if (host == null)
		{
			host = "";
		}
		Split(theirs, out var baseId, out var version, out var files, out var rules);
		Split(host, out var baseId2, out var version2, out var files2, out var rules2);
		if (baseId != baseId2)
		{
			return $"разная версия игры, фанатского патча или IamgriBetter (у вас: {baseId}; у хоста: {baseId2}). У обоих должен стоять одинаковый архив патча";
		}
		if (version == null != (version2 == null))
		{
			return ((version == null) ? "хост играет с iamgri mod, а у вас его нет" : "у вас стоит iamgri mod, а у хоста его нет") + ". У обоих должны стоять одинаковые моды";
		}
		if (version != version2)
		{
			return $"разная версия iamgri mod (у вас: {version}; у хоста: {version2}). Установите одинаковый архив iamgri mod";
		}
		if (files != files2)
		{
			string obj = (files ?? "").Split('/')[0];
			string text = (files2 ?? "").Split('/')[0];
			if (obj != text)
			{
				return "отличаются файлы iamgri mod (версия " + version2 + ", но EMSkin.dll или EMSkinCore.dll разные). Переустановите iamgri из одного архива с хостом";
			}
			return "отличаются файлы данных iamgri (в BepInEx\\emskin: world, teams, calendar или база). Переустановите iamgri из одного архива с хостом";
		}
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		string[] array = (rules ?? "").Split(',');
		string[] array2 = (rules2 ?? "").Split(',');
		for (int i = 0; i < IamgriRuleNames.Length; i++)
		{
			string text2 = ((i < array.Length) ? array[i] : "?");
			string text3 = ((i < array2.Length) ? array2[i] : "?");
			if (text2 != text3)
			{
				list.Add($"{IamgriRuleNames[i]} (yours {text2}, host {text3})");
			}
		}
		if (list.Count > 0)
		{
			return "different iamgri gameplay settings: " + string.Join(", ", list) + ". Set them as the host has them (iamgri's settings, or BepInEx/config/com.gri.emskin.cfg) and restart the game";
		}
		return $"a different setup (yours: {theirs}; host: {host})";
	}

	private static bool IsIamgri(string guid, string file)
	{
		if (guid == null || !guid.StartsWith("com.gri.emskin", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(file, "EMSkin.dll", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IamgriLoaded()
	{
		try
		{
			foreach (System.Collections.Generic.KeyValuePair<string, PluginInfo> plugin in IL2CPPChainloader.Instance.Plugins)
			{
				if (IsIamgri(plugin.Value?.Metadata?.GUID ?? plugin.Key, Path.GetFileName(plugin.Value?.Location ?? "")))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	internal static bool IamgriSupported(string version)
	{
		string value = (version ?? "").Split(' ')[0];
		return Array.IndexOf(IamgriTested, value) >= 0;
	}

	internal static string IamgriVersion()
	{
		try
		{
			using StreamReader streamReader = new StreamReader(Path.Combine(Paths.BepInExRootPath, "emskin", "version.txt"));
			return (streamReader.ReadLine() ?? "").Trim();
		}
		catch
		{
			return "";
		}
	}

	private static string IamgriFiles()
	{
		try
		{
			using SHA256 sHA = SHA256.Create();
			string[] obj = new string[2]
			{
				Path.Combine(Paths.PluginPath, "EMSkin.dll"),
				Path.Combine(Paths.BepInExRootPath, "emskin", "EMSkinCore.dll")
			};
			System.Collections.Generic.List<byte> list = new System.Collections.Generic.List<byte>();
			string[] array = obj;
			foreach (string path in array)
			{
				list.AddRange(File.Exists(path) ? ((System.Collections.Generic.IEnumerable<byte>)sHA.ComputeHash(File.ReadAllBytes(path))) : ((System.Collections.Generic.IEnumerable<byte>)new byte[32]));
			}
			return BitConverter.ToString(sHA.ComputeHash(list.ToArray()), 0, 4).Replace("-", "") + "/" + IamgriData(sHA);
		}
		catch
		{
			return "unread";
		}
	}

	private static string IamgriData(SHA256 sha)
	{
		string path = Path.Combine(Paths.BepInExRootPath, "emskin");
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		string[] iamgriDataFolders = IamgriDataFolders;
		foreach (string text in iamgriDataFolders)
		{
			string text2 = Path.Combine(path, text);
			if (!Directory.Exists(text2))
			{
				list.Add(text + "/ (none)");
				continue;
			}
			string[] files = Directory.GetFiles(text2, "*", SearchOption.AllDirectories);
			foreach (string text3 in files)
			{
				string text4 = text + "/" + text3.Substring(text2.Length + 1).Replace('\\', '/').ToLowerInvariant();
				list.Add(text4 + " " + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(text3))).Replace("-", ""));
			}
		}
		string text5 = IamgriSetting("Database.KeepDatabase");
		string text6 = ((!string.IsNullOrEmpty(text5)) ? (File.Exists(text5) ? BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(text5))).Replace("-", "") : "missing") : "none");
		list.Add("database " + text6);
		list.Sort(StringComparer.Ordinal);
		return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", list))), 0, 4).Replace("-", "");
	}

	private static string IamgriSetting(string sectionAndKey)
	{
		IamgriSettings().TryGetValue(sectionAndKey, out var value);
		return value;
	}

	private static System.Collections.Generic.Dictionary<string, string> IamgriSettings()
	{
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			string text = "";
			string[] array = File.ReadAllLines(Path.Combine(Paths.ConfigPath, "com.gri.emskin.cfg"));
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = array[i].Trim();
				if (text2.Length == 0 || text2[0] == '#')
				{
					continue;
				}
				if (text2[0] == '[' && text2.EndsWith("]"))
				{
					text = text2.Substring(1, text2.Length - 2).Trim();
					continue;
				}
				int num = text2.IndexOf('=');
				if (num > 0)
				{
					dictionary[text + "." + text2.Substring(0, num).Trim()] = text2.Substring(num + 1).Trim();
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static string IamgriRules()
	{
		System.Collections.Generic.Dictionary<string, string> dictionary = IamgriSettings();
		string[] array = new string[IamgriRuleNames.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (dictionary.TryGetValue(IamgriRuleNames[i], out var value) ? value : IamgriRuleDefaults[i]).Replace(",", ";").Replace(" ", "").ToLowerInvariant();
		}
		return string.Join(",", array) + (Iamgri.BudgetPerPlayer ? "" : ",budgetsplit:off");
	}

	private static void Split(string id, out string baseId, out string version, out string files, out string rules)
	{
		version = (files = (rules = null));
		int num = id.IndexOf(" iamgri ", StringComparison.Ordinal);
		if (num < 0)
		{
			baseId = id;
			return;
		}
		baseId = id.Substring(0, num);
		string text = id.Substring(num + " iamgri ".Length);
		int num2 = text.LastIndexOf(" rules ", StringComparison.Ordinal);
		if (num2 >= 0)
		{
			rules = text.Substring(num2 + " rules ".Length);
			text = text.Substring(0, num2);
		}
		int num3 = text.LastIndexOf(" files ", StringComparison.Ordinal);
		if (num3 >= 0)
		{
			files = text.Substring(num3 + " files ".Length);
			text = text.Substring(0, num3);
		}
		version = text;
	}
}
