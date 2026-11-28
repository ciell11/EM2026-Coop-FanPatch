using System;
using System.Collections.Generic;
using System.Reflection;
using EM2026.Multiplayer.Net;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EM2026.Multiplayer;

internal static class HumanManager
{
	public sealed class SavedManager
	{
		public string Id;
		public string Nick;
		public string FullName;
		public string Label;
	}

	private static Assembly _attachedCore;
	private static FieldInfo _sidebarCrestManagerField;

	public static string EffectiveName(string fallback)
	{
		string chosen = MpConfig.ManagerName?.Value?.Trim();
		if (!string.IsNullOrEmpty(chosen))
		{
			return chosen;
		}
		string fb = fallback?.Trim();
		return string.IsNullOrEmpty(fb) ? "Player" : fb;
	}

	public static string CurrentLocalDisplayName()
	{
		string chosen = MpConfig.ManagerName?.Value?.Trim();
		if (!string.IsNullOrEmpty(chosen))
		{
			return chosen;
		}
		if (Session.Local != null && !string.IsNullOrWhiteSpace(Session.Local.PlayerName))
		{
			return Session.Local.PlayerName.Trim();
		}
		try
		{
			string steam = SteamPresence.MyName?.Trim();
			if (!string.IsNullOrEmpty(steam))
			{
				return steam;
			}
		}
		catch
		{
		}
		return EffectiveName(MpConfig.PlayerName?.Value);
	}

	public static string ButtonCaption()
	{
		string chosen = MpConfig.ManagerName?.Value?.Trim();
		if (!string.IsNullOrEmpty(chosen))
		{
			return "Менеджер: " + chosen;
		}
		return "Менеджер: " + CurrentLocalDisplayName() + " (авто)";
	}

	public static void SetManagerName(string raw)
	{
		string clean = (raw ?? "").Trim();
		if (clean.Length > 28)
		{
			clean = clean.Substring(0, 28).Trim();
		}
		if (MpConfig.ManagerName != null)
		{
			MpConfig.ManagerName.Value = clean;
		}
		if (Session.Local != null)
		{
			Session.Local.PlayerName = CurrentLocalDisplayName();
		}
		RefreshVisibleCrest();
	}

	public static System.Collections.Generic.List<SavedManager> LoadSavedManagers()
	{
		System.Collections.Generic.List<SavedManager> result = new System.Collections.Generic.List<SavedManager>();
		System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			ManagerCollection mc = new ManagerCollection();
			mc.Initialize();
			Il2CppSystem.Collections.Generic.List<Manager> list = mc._managers;
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					Manager m = list[i];
					if (m == null)
					{
						continue;
					}
					string nick = (m.Nick ?? "").Trim();
					string first = (m.Name ?? "").Trim();
					string last = (m.Surname ?? "").Trim();
					string full = (first + " " + last).Trim();
					string primary = !string.IsNullOrEmpty(nick) ? nick : full;
					if (string.IsNullOrEmpty(primary) || !seen.Add(primary))
					{
						continue;
					}
					string label = (!string.IsNullOrEmpty(nick) && !string.IsNullOrEmpty(full) && !string.Equals(nick, full, StringComparison.OrdinalIgnoreCase))
						? $"{nick}   ({full})"
						: primary;
					result.Add(new SavedManager
					{
						Id = m.Id ?? "",
						Nick = primary,
						FullName = full,
						Label = label
					});
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Info("HumanManager.LoadSavedManagers: " + ex.GetBaseException().Message);
		}
		return result;
	}

	public static void Apply(Harmony harmony)
	{
		try
		{
			MethodInfo init = AccessTools.Method(typeof(TopMenuLogoAndName), "Init");
			if (init != null)
			{
				harmony.Patch(init, null, new HarmonyMethod(typeof(HumanManager), "AfterTopMenuInit"));
				MpLog.Info("HumanManager: patched TopMenuLogoAndName.Init.");
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("HumanManager.Apply", ex);
		}
	}

	public static void AttachToCore(Harmony harmony)
	{
		if (harmony == null)
		{
			return;
		}
		try
		{
			Type sidebarType = Iamgri.CoreType("Sidebar");
			if (sidebarType == null || sidebarType.Assembly == _attachedCore)
			{
				return;
			}
			_attachedCore = sidebarType.Assembly;
			_sidebarCrestManagerField = sidebarType.GetField("_crestManager", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo crest = sidebarType.GetMethod("Crest", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (crest != null)
			{
				harmony.Patch(crest, null, new HarmonyMethod(typeof(HumanManager), "AfterSidebarCrest"));
				MpLog.Info("HumanManager: attached to EMSkinCore Sidebar.Crest.");
			}
		}
		catch (Exception ex)
		{
			MpLog.Warn("HumanManager.AttachToCore: " + ex.Message);
		}
	}

	private static bool ShouldOverrideManagerLabel()
	{
		if (!Session.Active || Session.Local == null)
		{
			return false;
		}
		if (!Session.Local.IsAnchor)
		{
			return true;
		}
		return !string.IsNullOrWhiteSpace(MpConfig.ManagerName?.Value);
	}

	private static void AfterTopMenuInit(TopMenuLogoAndName __instance)
	{
		if (!ShouldOverrideManagerLabel() || __instance == null)
		{
			return;
		}
		try
		{
			TMP_Text mgr = __instance._manager;
			if (mgr != null)
			{
				mgr.text = CurrentLocalDisplayName();
			}
		}
		catch
		{
		}
	}

	private static void AfterSidebarCrest()
	{
		if (!ShouldOverrideManagerLabel() || _sidebarCrestManagerField == null)
		{
			return;
		}
		try
		{
			TMP_Text mgr = _sidebarCrestManagerField.GetValue(null) as TMP_Text;
			if (mgr != null)
			{
				mgr.text = CurrentLocalDisplayName();
			}
		}
		catch
		{
		}
	}

	public static void RefreshVisibleCrest()
	{
		if (!ShouldOverrideManagerLabel())
		{
			return;
		}
		try
		{
			string name = CurrentLocalDisplayName();
			TopMenuLogoAndName top = UnityEngine.Object.FindAnyObjectByType(Il2CppType.Of<TopMenuLogoAndName>(), FindObjectsInactive.Include)?.TryCast<TopMenuLogoAndName>();
			if (top?._manager != null)
			{
				top._manager.text = name;
			}
			if (_sidebarCrestManagerField?.GetValue(null) is TMP_Text crestMgr && crestMgr != null)
			{
				crestMgr.text = name;
			}
		}
		catch
		{
		}
	}
}
