using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

public static class DayChecksum
{
	private struct Fnv
	{
		private ulong _v;

		public ulong Value
		{
			get
			{
				if (_v != 0L)
				{
					return _v;
				}
				return 14695981039346656037uL;
			}
		}

		private void Byte(byte b)
		{
			if (_v == 0L)
			{
				_v = 14695981039346656037uL;
			}
			_v = (_v ^ b) * 1099511628211L;
		}

		public void Add(string s)
		{
			foreach (char c in s)
			{
				Byte((byte)c);
				Byte((byte)((int)c >> 8));
			}
			Byte(0);
		}
	}

	private static readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<string>> Kept = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<string>>();

	private static readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, byte[]>> KeptFiles = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, byte[]>>();

	public static string Compute(int day = -1)
	{
		System.Collections.Generic.List<string> list = Lines();
		Fnv fnv = default(Fnv);
		foreach (string item in list)
		{
			if (!BidTrace.IsNote(item) && !FiveTrace.IsNote(item))
			{
				fnv.Add(Compared(item));
			}
		}
		if (day >= 0)
		{
			BidTrace.DayDone();
			FiveTrace.DayDone();
			Kept[day] = list;
			Kept.Remove(day - 4);
			KeptFiles[day] = Iamgri.LastFiles;
			KeptFiles.Remove(day - 4);
		}
		return fnv.Value.ToString("X16");
	}

	public static void Forget()
	{
		Kept.Clear();
		KeptFiles.Clear();
		BidTrace.Forget();
		FiveTrace.Forget();
	}

	public static System.Collections.Generic.List<string> LinesOf(int day)
	{
		if (!Kept.TryGetValue(day, out var value))
		{
			return null;
		}
		return value;
	}

	public static System.Collections.Generic.List<string> FileLinesOf(int day)
	{
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		if (!KeptFiles.TryGetValue(day, out var value))
		{
			return list;
		}
		foreach (System.Collections.Generic.KeyValuePair<string, byte[]> item in value)
		{
			string[] array = Encoding.UTF8.GetString(item.Value).Split('\n');
			foreach (string text in array)
			{
				if (text.Length != 0)
				{
					string text2 = text.Replace(" | ", " / ").Replace("\t", "  ");
					list.Add("iamgri-line " + item.Key + " :: " + text2);
				}
			}
		}
		return list;
	}

	private static string Compared(string line)
	{
		int num = line.IndexOf(" # ", System.StringComparison.Ordinal);
		if (num >= 0)
		{
			return line.Substring(0, num);
		}
		return line;
	}

	private static string D(Il2CppSystem.DateTime t)
	{
		if (t.Ticks != 0L)
		{
			return t.Ticks.ToString(CultureInfo.InvariantCulture);
		}
		return "-";
	}

	private static string Ymd(Il2CppSystem.DateTime t)
	{
		return $"{t.Year:D4}-{t.Month:D2}-{t.Day:D2}";
	}

	private static string F(float f)
	{
		return System.BitConverter.SingleToInt32Bits(f).ToString("X8") + "(" + f.ToString("0.####", CultureInfo.InvariantCulture) + ")";
	}

	private static System.Collections.Generic.List<string> Lines()
	{
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(12000) { $"date | {GlobalValues.CurrentDate.Ticks} seed {GlobalValues.WorldSeed} # {Ymd(GlobalValues.CurrentDate)}" };
		foreach (DataTeam item in Sorted(DataBase<DataTeams, DataTeam>.List))
		{
			list.Add($"team {item.Id} | budgets {item._transferBudget} {item.WageBudget} {item.OperationalBudget} {item.MarketingBudget} squad {Ids(item.FullSquad)} main {Ids(item._MainSquad_k__BackingField)} staff {Ids(item._FullStaff_k__BackingField)}");
		}
		try
		{
			list.Add("pricelist | " + string.Join(";", OfferOrder.PricelistIds()));
		}
		catch (System.Exception ex)
		{
			list.Add("pricelist | ? " + ex.GetBaseException().Message);
		}
		BanLists.AddLines(list);
		bool installed = Iamgri.Installed;
		foreach (DataPlayer item2 in Sorted(DataBase<DataPlayers, DataPlayer>.List))
		{
			MemberContract contract = item2.Contract;
			list.Add($"player {item2.Id} | team {item2.TeamId} pr {item2.PrRating} form {item2.Form} rating {F(item2._rating)} last {D(item2.LastMatchDate)} poach {D(item2.FormPoachCooldownExpiry)}" + ((contract == null) ? " contract -" : $" contract {contract.Salary} {D(contract.EndDate)} {contract.TypeContract}") + (installed ? Skills(item2) : ""));
		}
		(string, Il2CppSystem.Collections.Generic.List<ContractOffer>)[] array = new(string, Il2CppSystem.Collections.Generic.List<ContractOffer>)[3]
		{
			("contract", DataOffers.ContractOffers),
			("transfer", DataOffers.TransferOffers),
			("move", DataOffers.ContractTransfers)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (value, list2) = array[i];
			list.Add($"offers {value} | {list2?.Count ?? (-1)}");
			int num = 0;
			while (list2 != null && num < list2.Count)
			{
				ContractOffer contractOffer = list2[num];
				list.Add($"offer {value} {num} | {contractOffer.Id} {contractOffer.UserId} {contractOffer.TeamInput}->{contractOffer.TeamOutput} price {contractOffer.TransferPrice} salary {contractOffer.Salary} round {contractOffer.RoundNumber} pts {contractOffer.Points} counter {contractOffer.CounterOffer} nego {contractOffer.IsActiveNegolations} maxrej {contractOffer.MaxRejectedPrice} urg {contractOffer.BuyerUrgency} listed {contractOffer.ListedPriceAtOffer}");
				num++;
			}
		}
		foreach (Human human in Session.Humans)
		{
			string teamId = human.TeamId;
			BudgetLedger budgetLedger = Context.Club(human);
			list.Add((budgetLedger == null) ? ("ledger " + teamId + " | -") : $"ledger {teamId} | {budgetLedger.WageBudget} {budgetLedger.MarketingBudget} {budgetLedger.OperationalBudget} {budgetLedger.TransferBudget} {budgetLedger.UnlocatedBudget} transactions {budgetLedger.Transactions?.Count ?? (-1)}");
			list.Add(PermaLine(teamId, human.Team));
			Il2CppSystem.Collections.Generic.List<DataEmail> list3 = Context.Inbox(human);
			list.Add($"inbox {teamId} | {list3?.Count ?? (-1)}");
			int num2 = 0;
			while (list3 != null && num2 < list3.Count)
			{
				DataEmail dataEmail = list3[num2];
				list.Add($"mail {teamId} {num2} | active {dataEmail.IsActive} # read {dataEmail.IsRead} {Ymd(dataEmail.Date)} {dataEmail.Subject}");
				num2++;
			}
			Il2CppSystem.Collections.Generic.List<DataTalk> list4 = Context.Talks(human);
			list.Add($"talks {teamId} | {list4?.Count ?? (-1)}");
			int num3 = 0;
			while (list4 != null && num3 < list4.Count)
			{
				DataTalk dataTalk = list4[num3];
				Il2CppSystem.Collections.Generic.List<TalkMessage> messages = dataTalk.Messages;
				StringBuilder stringBuilder = new StringBuilder();
				int num4 = 0;
				while (messages != null && num4 < messages.Count)
				{
					stringBuilder.Append(messages[num4].IsRead ? '1' : '0');
					num4++;
				}
				list.Add($"talk {teamId} {num3} | {dataTalk.UserId} messages {messages?.Count ?? (-1)} end {dataTalk.IsEnd} # read {stringBuilder}");
				num3++;
			}
			list.Add($"trainings {teamId} | {Context.Trainings(human)?.Count ?? (-1)}");
			list.Add($"gear {teamId} | owned {HumanShop.Ids(Context.Get(human, "DataShopItems.Owned"))} equipped {HumanShop.Ids(Context.Get(human, "DataShopItems.Equipped"))}");
			list.Add("gear-values " + teamId + " | " + HumanItemValues.Describe(human));
			if (human.Travel.Count > 0)
			{
				System.Collections.Generic.List<string> list5 = new System.Collections.Generic.List<string>(human.Travel);
				list5.Sort(System.StringComparer.Ordinal);
				list.Add("travel " + teamId + " | " + string.Join(" ", list5));
			}
			if (human.SponsorOffers.Count > 0)
			{
				System.Collections.Generic.List<string> list6 = new System.Collections.Generic.List<string>(human.SponsorOffers);
				list6.Sort(System.StringComparer.Ordinal);
				list.Add("sponsor-offers " + teamId + " | " + string.Join(" ", list6));
			}
		}
		foreach (DataSponsor item3 in Sorted(DataBase<DataSponsors, DataSponsor>.List))
		{
			Il2CppSystem.Collections.Generic.List<string> contractedTeams = item3._contractedTeams;
			if (contractedTeams == null || contractedTeams.Count == 0)
			{
				continue;
			}
			string text = null;
			foreach (Human human2 in Session.Humans)
			{
				if (contractedTeams.Contains(human2.TeamId))
				{
					text = human2.TeamId;
					break;
				}
			}
			if (text != null)
			{
				Il2CppSystem.Collections.Generic.List<SponsorQuest> sponsorQuests = item3.SponsorQuests;
				int num5 = 0;
				while (sponsorQuests != null && num5 < sponsorQuests.Count)
				{
					SponsorQuest sponsorQuest = sponsorQuests[num5];
					list.Add($"quest {item3.Id} {num5} | {sponsorQuest?.Quest?.Current}/{sponsorQuest?.Quest?.Target} done {((sponsorQuest != null && sponsorQuest.IsCompleted) ? 1 : 0)} claimed {((sponsorQuest != null && sponsorQuest.IsClaimed) ? 1 : 0)} # {text} {sponsorQuest?.Quest?.GetIl2CppType().Name}");
					num5++;
				}
			}
		}
		Iamgri.AddChecksumLines(list);
		BidTrace.AddNotes(list);
		FiveTrace.AddNotes(list);
		return list;
	}

	private static string Skills(DataPlayer p)
	{
		try
		{
			Attributes attributes = p.Attributes;
			uint num = 2166136261u;
			float num2 = 0f;
			for (int i = 0; i < 20; i++)
			{
				float value = attributes.GetValue((AttributeType)i);
				num2 += value;
				num = (num ^ (uint)System.BitConverter.SingleToInt32Bits(value)) * 16777619;
			}
			return $" attrs {num:X8}({num2.ToString("0.###", CultureInfo.InvariantCulture)}) role {p.MainRole}/{p.SecondaryRole} igl {p.IsIGL} pot {F(p.Potential)}";
		}
		catch (System.Exception ex)
		{
			return " attrs ? " + ex.GetType().Name;
		}
	}

	internal static System.Collections.Generic.List<T> Sorted<T>(Il2CppSystem.Collections.Generic.IReadOnlyList<T> source) where T : DataEntity
	{
		System.Collections.Generic.List<T> list = new System.Collections.Generic.List<T>();
		if (source == null)
		{
			return list;
		}
		int count = source.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<T>>().Count;
		for (int i = 0; i < count; i++)
		{
			if (source[i] != null)
			{
				list.Add(source[i]);
			}
		}
		list.Sort((T a, T b) => string.CompareOrdinal(a.Id, b.Id));
		return list;
	}

	private static string PermaLine(string teamId, DataTeam team)
	{
		if (team == null)
		{
			return "perma " + teamId + " | -";
		}
		return $"perma {teamId} | picks {Maps(team.PermaPickMaps)} bans {Maps(team.PermaBanMaps)}";
	}

	private static string Maps(Il2CppSystem.Collections.Generic.List<MapType> maps)
	{
		if (maps == null)
		{
			return "-";
		}
		StringBuilder stringBuilder = new StringBuilder("[");
		for (int i = 0; i < maps.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(';');
			}
			stringBuilder.Append(maps[i].ToString());
		}
		return stringBuilder.Append(']').ToString();
	}

	private static string Ids(Il2CppSystem.Collections.Generic.List<string> ids)
	{
		if (ids == null)
		{
			return "-";
		}
		StringBuilder stringBuilder = new StringBuilder("[");
		for (int i = 0; i < ids.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(';');
			}
			stringBuilder.Append(ids[i]);
		}
		return stringBuilder.Append(']').ToString();
	}

	public static string Pack(System.Collections.Generic.List<string> lines)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (GZipStream stream = new GZipStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
		{
			using StreamWriter streamWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			foreach (string line in lines)
			{
				streamWriter.Write(line + "\n");
			}
		}
		return System.Convert.ToBase64String(memoryStream.ToArray());
	}

	public static System.Collections.Generic.List<string> Unpack(string packed)
	{
		using GZipStream stream = new GZipStream(new MemoryStream(System.Convert.FromBase64String(packed)), CompressionMode.Decompress);
		using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		string item;
		while ((item = streamReader.ReadLine()) != null)
		{
			list.Add(item);
		}
		return list;
	}

	public static System.Collections.Generic.List<string> Compare(System.Collections.Generic.List<string> mine, System.Collections.Generic.List<string> theirs)
	{
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>();
		foreach (string their in theirs)
		{
			dictionary[Key(their)] = their;
		}
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>();
		foreach (string item in mine)
		{
			string text = Key(item);
			hashSet.Add(text);
			if (!dictionary.TryGetValue(text, out var value))
			{
				list.Add(text + ": " + Value(item) + "  |  (missing)");
			}
			else if (Compared(item) != Compared(value))
			{
				list.Add($"{text}: {Value(item)}  |  {Value(value)}");
			}
		}
		foreach (string their2 in theirs)
		{
			if (!hashSet.Contains(Key(their2)))
			{
				list.Add(Key(their2) + ": (missing)  |  " + Value(their2));
			}
		}
		return list;
		static string Key(string l)
		{
			int num = l.IndexOf(" | ", System.StringComparison.Ordinal);
			if (num >= 0)
			{
				return l.Substring(0, num);
			}
			return l;
		}
		static string Value(string l)
		{
			int num = l.IndexOf(" | ", System.StringComparison.Ordinal);
			if (num >= 0)
			{
				return l.Substring(num + 3);
			}
			return "";
		}
	}
}
