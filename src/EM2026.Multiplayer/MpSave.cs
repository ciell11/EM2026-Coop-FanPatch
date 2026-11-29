using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

public static class MpSave
{
	private sealed class SessionFile
	{
		public System.Collections.Generic.List<string> Humans { get; set; }

		public long Date { get; set; }

		public System.Collections.Generic.List<PlayerEntry> Players { get; set; }
	}

	public sealed class PlayerEntry
	{
		public string Team { get; set; }

		public string Id { get; set; }

		public string Name { get; set; }
	}

	public static System.Func<string> Folder = () => Path.GetDirectoryName(MessagePackStorage.GetMsgPackPath(Path.Combine(SlotController.CurrentSlot, "SlotData")));

	public static bool SaveToday;

	private static int _hostEvery;

	private static System.DateTime _lastSaved;

	internal static bool AllowGameSave;

	private static readonly string[] TimerSlots = new string[11]
	{
		"StaffHiringEventEngine._daysSinceLastReminder", "StaffHiringEventEngine._nextReminderInterval", "StaffHiringEventEngine._lastRemindedRole", "AnalystEventEngine._lastMonthlyReportYear", "AnalystEventEngine._lastMonthlyReportMonth", "UserEventEngine._eventCooldownDays", "UserEventEngine._maxInactiveStatus", "UserEventEngine._lastInactiveStatus", "FinancesEventEngine._isOperationBudgetLowNotified", "TalkEventEngine.TEMPCOUNTDAYS",
		"DataTournaments._majorSquadFreezeWindowUserTeam"
	};

	public static int EveryDays
	{
		get
		{
			if (!Iamgri.Installed)
			{
				return 1;
			}
			if (_hostEvery > 0)
			{
				return _hostEvery;
			}
			string[] commandLineArgs = System.Environment.GetCommandLineArgs();
			int num = System.Array.IndexOf(commandLineArgs, "-mp-save-every");
			if (num >= 0 && num + 1 < commandLineArgs.Length && int.TryParse(commandLineArgs[num + 1], out var result))
			{
				return System.Math.Max(1, result);
			}
			return System.Math.Max(1, MpConfig.SaveEveryDays?.Value ?? 1);
		}
	}

	public static bool AfterDay()
	{
		if (!Session.Active)
		{
			return false;
		}
		if (!SaveDue())
		{
			MpLog.Event("save-skipped", $"every {EveryDays} days; last saved {LastSavedText()}");
			return false;
		}
		return SaveNow();
	}

	public static bool SaveNow()
	{
		if (!Session.Active)
		{
			return false;
		}
		SaveToday = false;
		System.DateTime lastSaved = _lastSaved;
		_lastSaved = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
		try
		{
			string text = SlotDataPath();
			System.DateTime dateTime = WriteTimeOf(text);
			using (Context.Enter(Session.Anchor))
			{
				AllowGameSave = true;
				try
				{
					SlotController.AutoSave();
				}
				finally
				{
					AllowGameSave = false;
				}
			}
			SaveWriter.WaitForPendingSave();
			if (dateTime != System.DateTime.MinValue && WriteTimeOf(text) == dateTime)
			{
				_lastSaved = lastSaved;
				MpLog.Event("save-failed", $"{Ymd()}: the game's save wasn't written ({text}); the other managers' files kept from {LastSavedText()}");
				MpLog.Warn($"The career couldn't be saved on this PC on {Ymd()} (is the disk full?). It's kept as of {LastSavedText()}.");
				MpGame.Notice("The career couldn't be saved on this PC (is the disk full?). It's kept as of " + LastSavedText() + ".");
				return false;
			}
			SaveHumans();
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Saving the shared career", ex);
			return false;
		}
		return true;
	}

	private static string SlotDataPath()
	{
		try
		{
			return MessagePackStorage.GetMsgPackPath(Path.Combine(SlotController.CurrentSlot, "SlotData"));
		}
		catch
		{
			return null;
		}
	}

	private static System.DateTime WriteTimeOf(string path)
	{
		try
		{
			return (path != null && File.Exists(path)) ? File.GetLastWriteTimeUtc(path) : System.DateTime.MinValue;
		}
		catch
		{
			return System.DateTime.MinValue;
		}
	}

	private static string Ymd()
	{
		return new System.DateTime(GlobalValues.CurrentDate.Ticks).ToString("d MMM yyyy", CultureInfo.InvariantCulture);
	}

	public static string PlanText()
	{
		return $"{EveryDays}|{SaveToday}";
	}

	public static void FollowHost(string plan)
	{
		string[] array = (plan ?? "").Split('|');
		if (array.Length >= 2 && int.TryParse(array[0], out var result))
		{
			int hostEvery = _hostEvery;
			_hostEvery = System.Math.Max(1, result);
			SaveToday = array[1] == "1";
			if (hostEvery != _hostEvery)
			{
				MpLog.Event("save-plan", $"the host saves every {_hostEvery} day(s)");
			}
		}
	}

	public static void ForgetHost()
	{
		_hostEvery = 0;
		SaveToday = false;
		_lastSaved = default(System.DateTime);
	}

	private static bool SaveDue()
	{
		int everyDays = EveryDays;
		if (everyDays <= 1 || SaveToday)
		{
			return true;
		}
		return (new System.DateTime(GlobalValues.CurrentDate.Ticks).Date - new System.DateTime(2000, 1, 1)).Days % everyDays == 0;
	}

	public static string LastSavedText()
	{
		if (!(_lastSaved == default(System.DateTime)))
		{
			return _lastSaved.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
		}
		return "when the career was loaded";
	}

	public static void SaveHumans()
	{
		string text = Folder();
		Directory.CreateDirectory(text);
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor)
			{
				using (Context.Enter(human))
				{
					File.WriteAllText(Path.Combine(text, "MP_" + human.TeamId + ".json"), TimersToJson());
				}
			}
			else
			{
				File.WriteAllBytes(Path.Combine(text, "MP_" + human.TeamId + ".msgpack"), SaveHuman(human, out var timers));
				File.WriteAllText(Path.Combine(text, "MP_" + human.TeamId + ".json"), timers);
			}
		}
		File.WriteAllText(Path.Combine(text, "MP_session.json"), JsonSerializer.Serialize(new SessionFile
		{
			Humans = Session.Humans.ConvertAll((Human x) => x.TeamId),
			Date = GlobalValues.CurrentDate.Ticks,
			Players = MergePlayers(text)
		}));
		CoopRivalry.SaveTo(text);
		MpLog.Event("saved-humans", text);
	}

	public static string CheckFiles()
	{
		string path = Path.Combine(Folder(), "MP_session.json");
		if (!File.Exists(path))
		{
			return null;
		}
		SessionFile sessionFile = JsonSerializer.Deserialize<SessionFile>(File.ReadAllText(path));
		if (sessionFile.Date == GlobalValues.CurrentDate.Ticks)
		{
			return null;
		}
		return $"This career is on {DayText(GlobalValues.CurrentDate.Ticks)}, but its shared-career files are from {DayText(sessionFile.Date)} " + "(the game was probably closed while saving). Load a save of the last shared day, or ask the host to share the career again.";
	}

	public static string DayText(long ticks)
	{
		return new System.DateTime(ticks).ToString("d MMM yyyy", CultureInfo.InvariantCulture);
	}

	public static bool TryLoadHumans()
	{
		string text = Folder();
		string path = Path.Combine(text, "MP_session.json");
		if (!File.Exists(path))
		{
			return false;
		}
		SessionFile sessionFile = JsonSerializer.Deserialize<SessionFile>(File.ReadAllText(path));
		if (sessionFile.Date != GlobalValues.CurrentDate.Ticks)
		{
			throw new System.InvalidOperationException(CheckFiles());
		}
		int num = 0;
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor)
			{
				string path2 = Path.Combine(text, "MP_" + human.TeamId + ".json");
				if (File.Exists(path2))
				{
					using (Context.Enter(human))
					{
						TimersFromJson(File.ReadAllText(path2));
					}
				}
				continue;
			}
			string path3 = Path.Combine(text, "MP_" + human.TeamId + ".msgpack");
			if (!File.Exists(path3))
			{
				MpLog.Info(human.TeamId + " is new to this shared career and starts fresh.");
				continue;
			}
			int num2;
			if (sessionFile.Humans != null)
			{
				num2 = ((!sessionFile.Humans.Contains(human.TeamId)) ? 1 : 0);
				if (num2 != 0)
				{
					MpLog.Event("returning-human", $"{human.TeamId}: own files from {File.GetLastWriteTimeUtc(path3):yyyy-MM-dd HH:mm} UTC, not in the last session ({string.Join(", ", sessionFile.Humans)})");
				}
			}
			else
			{
				num2 = 0;
			}
			LoadHuman(human, File.ReadAllBytes(path3), File.ReadAllText(Path.Combine(text, "MP_" + human.TeamId + ".json")));
			if (num2 != 0)
			{
				Returning(human);
			}
			num++;
		}
		CoopRivalry.LoadFrom(text);
		MpLog.Event("loaded-humans", text);
		return num > 0;
	}

	private static void Returning(Human h)
	{
		try
		{
			using (Context.Enter(h))
			{
				if (Engines.ByName.TryGetValue("InactivityEventEngine", out var value) && value is InactivityEventEngine { _isCareerEnded: false, _lastCompetitiveMatchDate: var lastCompetitiveMatchDate } inactivityEventEngine)
				{
					inactivityEventEngine._lastCompetitiveMatchDate = GlobalValues.CurrentDate;
					inactivityEventEngine._stage = 0;
					MpLog.Event("returning-human", h.TeamId + ": inactivity clock from " + DayText(lastCompetitiveMatchDate.Ticks) + " to today");
				}
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Returning player " + h.TeamId, ex);
		}
	}

	public static System.Collections.Generic.List<PlayerEntry> KnownPlayers()
	{
		try
		{
			string path = Path.Combine(Folder(), "MP_session.json");
			if (!File.Exists(path))
			{
				return new System.Collections.Generic.List<PlayerEntry>();
			}
			return JsonSerializer.Deserialize<SessionFile>(File.ReadAllText(path)).Players ?? new System.Collections.Generic.List<PlayerEntry>();
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Reading who played this career", ex);
			return new System.Collections.Generic.List<PlayerEntry>();
		}
	}

	private static System.Collections.Generic.List<PlayerEntry> MergePlayers(string folder)
	{
		System.Collections.Generic.List<PlayerEntry> list = KnownPlayers();
		foreach (Human h in Session.Humans)
		{
			if (!string.IsNullOrEmpty(h.PlayerId))
			{
				list.RemoveAll((PlayerEntry p) => p.Id == h.PlayerId || p.Team == h.TeamId);
				list.Add(new PlayerEntry
				{
					Team = h.TeamId,
					Id = h.PlayerId,
					Name = h.PlayerName
				});
			}
		}
		list.Sort((PlayerEntry a, PlayerEntry b) => string.CompareOrdinal(a.Team, b.Team));
		return list;
	}

	public static byte[] SaveHuman(Human h, out string timers)
	{
		using (Context.Enter(h))
		{
			SlotController.SlotData slotInctance = SlotController.GetSlotInctance();
			SlotController.SlotData data = new SlotController.SlotData
			{
				Emails = slotInctance.Emails,
				Talks = slotInctance.Talks,
				Promises = slotInctance.Promises,
				Pools = slotInctance.Pools,
				Trainings = slotInctance.Trainings,
				FinanceSaveData = slotInctance.FinanceSaveData,
				AcademyFinanceSaveData = slotInctance.AcademyFinanceSaveData,
				BucketItems = slotInctance.BucketItems,
				FavoritesItems = slotInctance.FavoritesItems,
				PurchasedItems = slotInctance.PurchasedItems,
				CurrentItems = slotInctance.CurrentItems,
				SavedUsers = slotInctance.SavedUsers,
				ReleasedByUserBans = slotInctance.ReleasedByUserBans,
				NextUserLoanRequestDate = slotInctance.NextUserLoanRequestDate,
				LawsuitData = slotInctance.LawsuitData,
				ScoutData = slotInctance.ScoutData,
				BankruptcyData = slotInctance.BankruptcyData,
				InactivityData = slotInctance.InactivityData,
				GlobalValuesData = slotInctance.GlobalValuesData,
				WelcomeEmailSent = slotInctance.WelcomeEmailSent
			};
			SaveWriter.PendingFile pendingFile = MessagePackStorage.PrepareWrite(Path.Combine(SlotController.CurrentSlot ?? "mp", "MP_" + h.TeamId), data);
			timers = TimersToJson();
			return pendingFile.Bytes;
		}
	}

	public static void LoadHuman(Human h, byte[] bytes, string timers)
	{
		string text = Path.Combine(Path.GetTempPath(), "em2026-mp");
		Directory.CreateDirectory(text);
		string key = Path.Combine(text, $"load-{h.TeamId}-{System.Environment.ProcessId}");
		string msgPackPath = MessagePackStorage.GetMsgPackPath(key);
		File.WriteAllBytes(msgPackPath, bytes);
		SlotController.SlotData data;
		try
		{
			if (!MessagePackStorage.TryLoad<SlotController.SlotData>(key, out data) || data == null)
			{
				throw new InvalidDataException("Couldn't read the saved state of " + h.TeamId);
			}
		}
		finally
		{
			try
			{
				File.Delete(msgPackPath);
			}
			catch
			{
			}
		}
		using (Lockstep.Simulation())
		{
			using (Context.Enter(h))
			{
				BudgetLedger budgetLedger = new BudgetLedger();
				Context.Set(h, "DataFinances.Club", budgetLedger);
				SlotController.FinanceSaveData financeSaveData = data.FinanceSaveData;
				if (financeSaveData != null)
				{
					budgetLedger.WageBudget = financeSaveData.WageBudget;
					budgetLedger.UnlocatedBudget = financeSaveData.UnlocatedBudget;
					budgetLedger.MarketingBudget = financeSaveData.MarketingBudget;
					budgetLedger.OperationalBudget = financeSaveData.OperationalBudget;
					budgetLedger.TransferBudget = financeSaveData.TransferBudget;
					budgetLedger.Transactions = financeSaveData.Transactions ?? new Il2CppSystem.Collections.Generic.List<DataTransaction>();
				}
				Context.Set(h, "DataFinances.Academy", new BudgetLedger());
				if (data.AcademyFinanceSaveData != null)
				{
					SlotController.LoadAcademyFinances(data.AcademyFinanceSaveData);
				}
				DataEmails.Emails = data.Emails ?? new Il2CppSystem.Collections.Generic.List<DataEmail>();
				for (int i = 0; i < DataEmails.Emails.Count; i++)
				{
					try
					{
						DataEmails.Emails[i]?.Initialize();
					}
					catch (System.Exception ex)
					{
						MpLog.Info("Email relink: " + ex.GetBaseException().Message);
					}
				}
				DataTalks.Talks = data.Talks ?? new Il2CppSystem.Collections.Generic.List<DataTalk>();
				DataTalks.Promises = data.Promises ?? new Il2CppSystem.Collections.Generic.List<DataTalkPromise>();
				DataTalks.Pools = data.Pools ?? new Il2CppSystem.Collections.Generic.List<TalkDialogPool>();
				for (int j = 0; j < DataTalks.Talks.Count; j++)
				{
					try
					{
						DataTalks.Talks[j]?.Initialize();
					}
					catch (System.Exception ex2)
					{
						MpLog.Info("Talk relink: " + ex2.GetBaseException().Message);
					}
				}
				for (int k = 0; k < DataTalks.Promises.Count; k++)
				{
					try
					{
						DataTalks.Promises[k]?.Initialize();
					}
					catch (System.Exception ex3)
					{
						MpLog.Info("Promise relink: " + ex3.GetBaseException().Message);
					}
				}
				for (int l = 0; l < DataTalks.Pools.Count; l++)
				{
					try
					{
						DataTalks.Pools[l]?.Initialize();
					}
					catch (System.Exception ex4)
					{
						MpLog.Info("Talk pool relink: " + ex4.GetBaseException().Message);
					}
				}
				try
				{
					SlotController.RefreshStoredTalkTexts(DataChatDialogs.ChatDialogs, DataTalks.Talks);
				}
				catch (System.Exception ex5)
				{
					MpLog.Info("Talk texts: " + ex5.GetBaseException().Message);
				}
				for (int m = 0; m < DataTalks.Talks.Count; m++)
				{
					DataTalk dataTalk = DataTalks.Talks[m];
					if (dataTalk != null && dataTalk.User == null && dataTalk.UserId != null)
					{
						dataTalk.User = (DataUser)(((object)DataBase<DataPlayers, DataPlayer>.Get(dataTalk.UserId)) ?? ((object)DataBase<DataStaffs, DataStaff>.Get(dataTalk.UserId)));
					}
				}
				DataTrainings.Trainings = data.Trainings ?? new Il2CppSystem.Collections.Generic.List<DataTraining>();
				DataTrainings.Initialize();
				DataShopItems.InCart = Relink(data.BucketItems);
				DataShopItems.Favorites = Relink(data.FavoritesItems);
				HumanItemValues.FromSaved(h, data.PurchasedItems);
				DataShopItems.Owned = Relink(data.PurchasedItems);
				if (h == Context.Current)
				{
					HumanItemValues.Apply(h);
				}
				DataShopItems.Equipped = Relink(data.CurrentItems);
				DataSavedUsers.Initialize(data.SavedUsers ?? new Il2CppSystem.Collections.Generic.List<string>());
				DataOffers.ReleasedByUserBans = data.ReleasedByUserBans ?? new Il2CppSystem.Collections.Generic.List<BanList>();
				GlobalValues.NextUserLoanRequestDate = data.NextUserLoanRequestDate;
				if (data.LawsuitData != null)
				{
					((LawsuitEventEngine)Engines.ByName["LawsuitEventEngine"]).RestoreState(data.LawsuitData);
				}
				if (data.ScoutData != null)
				{
					((ScoutEventEngine)Engines.ByName["ScoutEventEngine"]).RestoreState(data.ScoutData);
				}
				if (data.BankruptcyData != null)
				{
					((BankruptcyEventEngine)Engines.ByName["BankruptcyEventEngine"]).RestoreState(data.BankruptcyData);
				}
				if (data.InactivityData != null)
				{
					((InactivityEventEngine)Engines.ByName["InactivityEventEngine"]).RestoreState(data.InactivityData);
				}
				TimersFromJson(timers);
			}
		}
		MpLog.Event("loaded-human", h.TeamId);
	}

	private static Il2CppSystem.Collections.Generic.List<DataShopItem> Relink(Il2CppSystem.Collections.Generic.List<DataShopItem> saved)
	{
		Il2CppSystem.Collections.Generic.List<DataShopItem> list = new Il2CppSystem.Collections.Generic.List<DataShopItem>();
		int num = 0;
		while (saved != null && num < saved.Count)
		{
			DataShopItem dataShopItem = saved[num];
			if (dataShopItem != null)
			{
				list.Add(DataShopItems.GetById(dataShopItem.Id) ?? dataShopItem);
			}
			num++;
		}
		return list;
	}

	private static string TimersToJson()
	{
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>();
		string[] timerSlots = TimerSlots;
		foreach (string text in timerSlots)
		{
			object obj = Context.Get(Context.Current, text);
			string key = text;
			string value = ((obj != null) ? ((obj is Il2CppSystem.DateTime dateTime) ? ("dt:" + dateTime.Ticks.ToString(CultureInfo.InvariantCulture)) : ((obj is System.Enum value2) ? ("e:" + System.Convert.ToInt64(value2, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)) : ((!(obj is bool flag)) ? ((!(obj is System.IConvertible value3)) ? null : ("n:" + System.Convert.ToInt64(value3, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture))) : ("b:" + (flag ? "1" : "0"))))) : null);
			dictionary[key] = value;
		}
		if (Context.Get(Context.Current, "AnalystEventEngine._reportedMatchIds") is Il2CppSystem.Collections.Generic.HashSet<string> hashSet)
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			Il2CppSystem.Collections.Generic.HashSet<string>.Enumerator enumerator = hashSet.GetEnumerator();
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				list.Add(current);
			}
			list.Sort(System.StringComparer.Ordinal);
			dictionary["AnalystEventEngine._reportedMatchIds"] = "set:" + string.Join("\u001f", list);
		}
		dictionary["mp.SponsorsSettled"] = (Context.Current.SponsorsSettled ? "b:1" : "b:0");
		System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>(Context.Current.Travel);
		list2.Sort(System.StringComparer.Ordinal);
		dictionary["mp.Travel"] = "list:" + string.Join("\u001f", list2);
		System.Collections.Generic.List<string> list3 = new System.Collections.Generic.List<string>(Context.Current.SponsorOffers);
		list3.Sort(System.StringComparer.Ordinal);
		dictionary["mp.SponsorOffers"] = "list:" + string.Join("\u001f", list3);
		if (Context.Current.IsAnchor)
		{
			dictionary["mp.VrsAdjust"] = "list:" + HostEdits.AdjustText();
		}
		return JsonSerializer.Serialize(dictionary);
	}

	private static void TimersFromJson(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return;
		}
		System.Collections.Generic.Dictionary<string, string>? dictionary = JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string>>(json);
		Human current = Context.Current;
		foreach (System.Collections.Generic.KeyValuePair<string, string> item3 in dictionary)
		{
			if (item3.Value == null)
			{
				continue;
			}
			if (item3.Key == "mp.SponsorsSettled")
			{
				current.SponsorsSettled = item3.Value == "b:1";
				continue;
			}
			if (item3.Key == "mp.VrsAdjust")
			{
				if (current.IsAnchor && item3.Value.StartsWith("list:", System.StringComparison.Ordinal))
				{
					HostEdits.LoadAdjust(item3.Value.Substring("list:".Length));
				}
				continue;
			}
			if (item3.Key == "mp.SponsorOffers")
			{
				current.SponsorOffers.Clear();
				string text = item3.Value.Substring("list:".Length);
				if (text.Length > 0)
				{
					string[] array = text.Split('\u001f');
					foreach (string item in array)
					{
						current.SponsorOffers.Add(item);
					}
				}
				continue;
			}
			if (item3.Key == "mp.Travel")
			{
				current.Travel.Clear();
				string text2 = item3.Value.Substring("list:".Length);
				if (text2.Length > 0)
				{
					string[] array = text2.Split('\u001f');
					foreach (string item2 in array)
					{
						current.Travel.Add(item2);
					}
				}
				continue;
			}
			object obj = Context.Get(current, item3.Key);
			string text3 = item3.Value.Substring(0, item3.Value.IndexOf(':'));
			string text4 = item3.Value.Substring(text3.Length + 1);
			object obj2 = text3 switch
			{
				"dt" => new Il2CppSystem.DateTime(long.Parse(text4, CultureInfo.InvariantCulture)), 
				"e" => (obj == null) ? null : System.Enum.ToObject(obj.GetType(), long.Parse(text4, CultureInfo.InvariantCulture)), 
				"b" => text4 == "1", 
				"n" => (obj == null) ? null : System.Convert.ChangeType(long.Parse(text4, CultureInfo.InvariantCulture), obj.GetType(), CultureInfo.InvariantCulture), 
				"set" => ToSet(text4), 
				_ => null, 
			};
			if (obj2 != null)
			{
				Context.Set(current, item3.Key, obj2);
			}
		}
	}

	private static Il2CppSystem.Collections.Generic.HashSet<string> ToSet(string text)
	{
		Il2CppSystem.Collections.Generic.HashSet<string> hashSet = new Il2CppSystem.Collections.Generic.HashSet<string>();
		if (text.Length > 0)
		{
			string[] array = text.Split('\u001f');
			foreach (string item in array)
			{
				hashSet.Add(item);
			}
		}
		return hashSet;
	}
}
