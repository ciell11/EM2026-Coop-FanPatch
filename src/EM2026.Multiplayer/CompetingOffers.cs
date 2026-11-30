using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;

namespace EM2026.Multiplayer;

internal static class CompetingOffers
{
	internal sealed class BiddingWar
	{
		public string PlayerId;
		public string Nick;
		public string CurrentClub;
		public bool IsFreeAgent;
		public System.Collections.Generic.List<(string TeamId, int Fee, int Salary, bool IsLoan)> Bids = new System.Collections.Generic.List<(string, int, int, bool)>();
	}

	internal static System.Collections.Generic.List<BiddingWar> ActiveWars()
	{
		System.Collections.Generic.List<BiddingWar> result = new System.Collections.Generic.List<BiddingWar>();
		if (!Session.Active || Session.Humans.Count < 2)
		{
			return result;
		}
		try
		{
			System.Collections.Generic.Dictionary<string, BiddingWar> byPlayer = new System.Collections.Generic.Dictionary<string, BiddingWar>(StringComparer.Ordinal);
			Il2CppSystem.Collections.Generic.List<ContractOffer>[] lists = new Il2CppSystem.Collections.Generic.List<ContractOffer>[2]
			{
				DataOffers.TransferOffers,
				DataOffers.ContractOffers
			};
			for (int li = 0; li < lists.Length; li++)
			{
				Il2CppSystem.Collections.Generic.List<ContractOffer> list = lists[li];
				for (int i = 0; list != null && i < list.Count; i++)
				{
					ContractOffer o = list[i];
					if (o == null || !o.IsActiveNegolations || string.IsNullOrEmpty(o.UserId))
					{
						continue;
					}
					Human buyer = Session.OwnerOfTeam(o.TeamInput);
					if (buyer == null)
					{
						continue;
					}
					// Skip manager-to-manager direct bids (those are player trades/sales, not bidding wars)
					if (!string.IsNullOrEmpty(o.TeamOutput) && Session.OwnerOfTeam(o.TeamOutput) != null)
					{
						continue;
					}
					if (!byPlayer.TryGetValue(o.UserId, out BiddingWar war))
					{
						DataPlayer p = DataBase<DataPlayers, DataPlayer>.Get(o.UserId);
						string curTeam = p?.TeamId ?? o.TeamOutput ?? "";
						war = new BiddingWar
						{
							PlayerId = o.UserId,
							Nick = p?.Nick ?? o.User?.Nick ?? o.UserId,
							CurrentClub = string.IsNullOrEmpty(curTeam) ? "Свободный агент" : VrsCore.TeamName(curTeam),
							IsFreeAgent = string.IsNullOrEmpty(curTeam)
						};
						byPlayer[o.UserId] = war;
					}
					int idx = war.Bids.FindIndex((b) => b.TeamId == buyer.TeamId);
					int fee = o.TransferPrice;
					int sal = o.Salary;
					bool loan = o.TypeContract == TypeContract.LOAN;
					if (idx < 0)
					{
						war.Bids.Add((buyer.TeamId, fee, sal, loan));
					}
					else if (fee > war.Bids[idx].Fee || sal > war.Bids[idx].Salary)
					{
						war.Bids[idx] = (buyer.TeamId, Math.Max(fee, war.Bids[idx].Fee), Math.Max(sal, war.Bids[idx].Salary), loan);
					}
				}
			}
			foreach (BiddingWar w in byPlayer.Values)
			{
				if (w.Bids.Count >= 2)
				{
					w.Bids.Sort((a, b) =>
					{
						int c = b.Fee.CompareTo(a.Fee);
						return (c != 0) ? c : b.Salary.CompareTo(a.Salary);
					});
					result.Add(w);
				}
			}
		}
		catch
		{
		}
		return result;
	}

	[ThreadStatic]
	private static int _depth;

	[ThreadStatic]
	private static Human _asking;

	private static MethodInfo _willing;

	public static void Apply(Harmony harmony)
	{
		try
		{
			HarmonyMethod scopeIn = new HarmonyMethod(typeof(CompetingOffers), "ScopeIn") { priority = 800 };
			HarmonyMethod scopeOut = new HarmonyMethod(typeof(CompetingOffers), "ScopeOut");
			MethodInfo[] scoped = new MethodInfo[]
			{
				Fullest(typeof(ContractEngine), "CreateContractOffer"),
				AccessTools.Method(typeof(ContractEngine), "IsContractOfferBlocked"),
				Fullest(typeof(ContractEngine), "CreateTransferOffer"),
				AccessTools.Method(typeof(TransferOfferPopup), "Init"),
				AccessTools.Method(typeof(TransferOfferPopup), "ResolveSendBlock"),
				AccessTools.Method(typeof(TransferOfferPopup), "CreateOffer"),
				AccessTools.Method(typeof(ContractOfferPopup), "Init"),
				AccessTools.Method(typeof(ContractOfferPopup), "CreateOffer"),
				AccessTools.Method(typeof(PlayerTransferWindow), "Init"),
				AccessTools.Method(typeof(PlayerTransferWindow), "Renew"),
				AccessTools.Method(typeof(PlayerTransferWindow), "Buy"),
				AccessTools.Method(typeof(PopupCreator), "ShowTransferOffer"),
				AccessTools.Method(typeof(UserContextMenuBuilder), "BuildItems")
			};
			foreach (MethodInfo methodInfo in scoped)
			{
				if (methodInfo != null)
				{
					harmony.Patch(methodInfo, prefix: scopeIn, finalizer: scopeOut);
				}
			}

			HarmonyMethod afterBusy = new HarmonyMethod(typeof(CompetingOffers), "AfterBusy") { priority = 0 };
			MethodInfo hasActive = AccessTools.Method(typeof(DataOffers), "HasActiveNegotiations");
			if (hasActive != null) harmony.Patch(hasActive, postfix: afterBusy);
			MethodInfo isActiveNego = AccessTools.Method(typeof(ContractEngine), "IsActiveNegolations");
			if (isActiveNego != null) harmony.Patch(isActiveNego, postfix: afterBusy);
			MethodInfo aiHasActive = AccessTools.Method(typeof(AiMarketRules), "HasActiveNegotiations");
			if (aiHasActive != null) harmony.Patch(aiHasActive, postfix: afterBusy);

			// Bidding war notification when two managers bid on the same player.
			MethodInfo createTransfer = Fullest(typeof(ContractEngine), "CreateTransferOffer");
			if (createTransfer != null)
			{
				harmony.Patch(createTransfer, postfix: new HarmonyMethod(typeof(CompetingOffers), "AfterTransferBid") { priority = 200 });
			}
			MethodInfo createContract = Fullest(typeof(ContractEngine), "CreateContractOffer");
			if (createContract != null)
			{
				harmony.Patch(createContract, postfix: new HarmonyMethod(typeof(CompetingOffers), "AfterContractBid") { priority = 200 });
			}

			// Competing free-agent contract replies.
			MethodInfo contractReply = AccessTools.Method(typeof(OfferResponseEngine), "CreateSigningContractEmail", new Type[2]
			{
				typeof(ContractEngine),
				typeof(ContractOffer)
			});
			if (contractReply != null)
			{
				harmony.Patch(contractReply, prefix: new HarmonyMethod(typeof(CompetingOffers), "BeforeReply") { priority = 800 });
			}

			// Competing paid transfer replies (higher fee wins when two managers bid on the same AI player).
			MethodInfo transferReply = AccessTools.Method(typeof(OfferResponseEngine), "CreateSigningTransferEmail", new Type[2]
			{
				typeof(ContractEngine),
				typeof(ContractOffer)
			});
			if (transferReply != null)
			{
				harmony.Patch(transferReply, prefix: new HarmonyMethod(typeof(CompetingOffers), "BeforeTransferReply") { priority = 800 });
			}

			_willing = typeof(WillingnessCalculator).GetMethods(BindingFlags.Static | BindingFlags.Public).FirstOrDefault((MethodInfo x) => x.Name == "Calculate" && x.ReturnType == typeof(float) && (from p in x.GetParameters()
				select p.ParameterType).SequenceEqual(new Type[4]
			{
				typeof(DataPlayer),
				typeof(DataTeam),
				typeof(ContractOffer),
				typeof(bool)
			}));
			MpLog.Info("Competing offers: enabled for both free agents and transfers (bidding war active).");
		}
		catch (Exception ex)
		{
			MpLog.Error("Competing offers patch", ex);
		}
	}

	internal static void ScopeIamgri(Harmony harmony, MethodInfo why)
	{
		if (why == null)
		{
			return;
		}
		try
		{
			harmony.Patch(why, prefix: new HarmonyMethod(typeof(CompetingOffers), "ScopeIn") { priority = 800 }, finalizer: new HarmonyMethod(typeof(CompetingOffers), "ScopeOut"));
		}
		catch (Exception ex)
		{
			MpLog.Error("Competing offers (iamgri's filter)", ex);
		}
	}

	private static MethodInfo Fullest(Type t, string name)
	{
		return (from m in t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public)
			where m.Name == name
			orderby m.GetParameters().Length descending
			select m).FirstOrDefault();
	}

	private static void ScopeIn()
	{
		if (_depth++ == 0)
		{
			_asking = ((Session.Active && Session.Humans.Count > 1) ? Context.Current : null);
		}
	}

	private static Exception ScopeOut(Exception __exception)
	{
		if (_depth > 0 && --_depth == 0)
		{
			_asking = null;
		}
		return __exception;
	}

	private static void AfterBusy(DataUser __0, ref bool __result)
	{
		if (!__result || __0 == null || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		Human asking = _asking;
		if (asking == null && Context.OnMainThread && !Lockstep.Simulating && !CommandBus.Applying)
		{
			asking = Session.Local;
		}
		if (asking == null)
		{
			return;
		}
		try
		{
			if (OnlyOtherManagersOffers(__0.Id, asking))
			{
				__result = false;
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Competing offers (busy)", ex);
		}
	}

	private static bool OnlyOtherManagersOffers(string playerId, Human asking)
	{
		bool foundOtherHuman = false;
		// Finalized moves in ContractTransfers still block everyone.
		Il2CppSystem.Collections.Generic.List<ContractOffer> moves = DataOffers.ContractTransfers;
		for (int i = 0; moves != null && i < moves.Count; i++)
		{
			ContractOffer o = moves[i];
			if (o != null && o.IsActiveNegolations && o.UserId == playerId)
			{
				return false;
			}
		}
		// Open contract & transfer offers: allow if ALL active offers on this player belong to OTHER humans (not asking, not AI).
		Il2CppSystem.Collections.Generic.List<ContractOffer>[] openLists = new Il2CppSystem.Collections.Generic.List<ContractOffer>[2]
		{
			DataOffers.ContractOffers,
			DataOffers.TransferOffers
		};
		for (int li = 0; li < openLists.Length; li++)
		{
			Il2CppSystem.Collections.Generic.List<ContractOffer> list = openLists[li];
			for (int i = 0; list != null && i < list.Count; i++)
			{
				ContractOffer o = list[i];
				if (o != null && o.IsActiveNegolations && o.UserId == playerId)
				{
					Human owner = Session.OwnerOfTeam(o.TeamInput);
					if (owner == null || owner == asking)
					{
						return false;
					}
					foundOtherHuman = true;
				}
			}
		}
		return foundOtherHuman;
	}

	private static void AfterTransferBid(DataUser player, int fee)
	{
		NotifyBiddingWar(player, fee, isTransfer: true);
	}

	private static void AfterContractBid(DataUser player)
	{
		NotifyBiddingWar(player, 0, isTransfer: false);
	}

	private static void NotifyBiddingWar(DataUser player, int fee, bool isTransfer)
	{
		if (!Session.Active || Session.Humans.Count < 2 || !FirewallPatches.SharedLogicNow || player == null)
		{
			return;
		}
		try
		{
			Human bidder = Context.Current;
			if (bidder == null)
			{
				return;
			}
			CoopRivalry.WarnOnOffer(bidder, player);
			// Ignore manager-to-manager bids (those are between buyer and seller, not a bidding war).
			Human sellerHuman = string.IsNullOrEmpty(player.TeamId) ? null : Session.OwnerOfTeam(player.TeamId);
			if (sellerHuman != null)
			{
				return;
			}
			System.Collections.Generic.List<Human> rivals = new System.Collections.Generic.List<Human>();
			Il2CppSystem.Collections.Generic.List<ContractOffer>[] lists = new Il2CppSystem.Collections.Generic.List<ContractOffer>[2]
			{
				DataOffers.TransferOffers,
				DataOffers.ContractOffers
			};
			for (int li = 0; li < lists.Length; li++)
			{
				Il2CppSystem.Collections.Generic.List<ContractOffer> list = lists[li];
				for (int i = 0; list != null && i < list.Count; i++)
				{
					ContractOffer o = list[i];
					if (o != null && o.IsActiveNegolations && o.UserId == player.Id)
					{
						Human other = Session.OwnerOfTeam(o.TeamInput);
						if (other != null && other != bidder && !rivals.Contains(other))
						{
							rivals.Add(other);
						}
					}
				}
			}
			if (rivals.Count == 0)
			{
				return;
			}
			string nick = player.TryCast<DataPlayer>()?.Nick ?? player.Nick ?? player.Id;
			string bidderName = VrsCore.TeamName(bidder.TeamId);
			string feeText = (isTransfer && fee > 0) ? (" ($" + fee.ToString("N0", CultureInfo.InvariantCulture) + ")") : "";
			MpLog.Event("bidding-war", $"{nick}: {bidder.TeamId}{feeText} vs {string.Join(", ", rivals.Select((Human h) => h.TeamId))}");
			if (bidder == Session.Local)
			{
				string rivalNames = string.Join(", ", rivals.Select((Human h) => VrsCore.TeamName(h.TeamId)));
				MpGame.Notice($"[!] БОРЬБА ЗА ИГРОКА {nick}! {rivalNames} уже торгуется — подробности в «Зона игроков» -> «Клубы».");
			}
			else if (rivals.Contains(Session.Local))
			{
				MpGame.Notice($"[!] БОРЬБА ЗА ИГРОКА {nick}! {bidderName} тоже сделал предложение{feeText} — проверьте «Зона игроков».");
			}
			PlayerAreaPage.MarkDirty();
		}
		catch (Exception ex)
		{
			MpLog.Error("CompetingOffers.NotifyBiddingWar", ex);
		}
	}

	private static bool BeforeTransferReply(ContractEngine __0, ContractOffer __1)
	{
		if (!Session.Active || Session.Humans.Count < 2 || !FirewallPatches.SharedLogicNow || __0 == null || __1 == null)
		{
			return true;
		}
		try
		{
			if (!__1.IsActiveNegolations)
			{
				return true;
			}
			Human human = Session.OwnerOfTeam(__1.TeamInput);
			DataUser user = __1.User;
			if (human == null || user == null)
			{
				return true;
			}
			// Skip manager-to-manager deals (the human seller decides directly).
			if (!string.IsNullOrEmpty(__1.TeamOutput) && Session.OwnerOfTeam(__1.TeamOutput) != null)
			{
				return true;
			}
			System.Collections.Generic.List<ContractOffer> list = new System.Collections.Generic.List<ContractOffer>();
			Il2CppSystem.Collections.Generic.List<ContractOffer> transferOffers = DataOffers.TransferOffers;
			for (int i = 0; transferOffers != null && i < transferOffers.Count; i++)
			{
				ContractOffer o = transferOffers[i];
				if (o != null && o.Pointer != __1.Pointer && o.IsActiveNegolations && o.UserId == __1.UserId)
				{
					Human other = Session.OwnerOfTeam(o.TeamInput);
					if (other != null && other != human)
					{
						list.Add(o);
					}
				}
			}
			if (list.Count == 0)
			{
				return true;
			}
			double myScore = Math.Max(1, __1.TransferPrice);
			ContractOffer best = null;
			double bestScore = 0.0;
			foreach (ContractOffer item in list)
			{
				double sc = Math.Max(1, item.TransferPrice);
				if (Beats(item, sc, __1, myScore) && (best == null || Beats(item, sc, best, bestScore)))
				{
					best = item;
					bestScore = sc;
				}
			}
			MpLog.Event("competing-transfer", $"{user.Id}: {__1.TeamInput} ${__1.TransferPrice} vs {string.Join(", ", list.Select((ContractOffer o) => o.TeamInput + " $" + o.TransferPrice))}" + ((best == null) ? " -> wins" : $" -> turned down for {best.TeamInput} (${best.TransferPrice})"));
			if (best == null)
			{
				return true;
			}
			__0.DeactivatedOffer(__1);
			TellLoser(human, user, isTransfer: true);
			return false;
		}
		catch (Exception ex)
		{
			MpLog.Error("Competing offers (transfer reply)", ex);
			return true;
		}
	}

	private static bool BeforeReply(ContractEngine __0, ContractOffer __1)
	{
		if (!Session.Active || Session.Humans.Count < 2 || !FirewallPatches.SharedLogicNow || __0 == null || __1 == null)
		{
			return true;
		}
		try
		{
			if (!__1.IsActiveNegolations || __1.TransferPrice > 0)
			{
				return true;
			}
			Human human = Session.OwnerOfTeam(__1.TeamInput);
			DataUser user = __1.User;
			if (human == null || user == null || !string.IsNullOrEmpty(user.TeamId))
			{
				return true;
			}
			System.Collections.Generic.List<ContractOffer> list = new System.Collections.Generic.List<ContractOffer>();
			Il2CppSystem.Collections.Generic.List<ContractOffer> contractOffers = DataOffers.ContractOffers;
			int num = 0;
			while (contractOffers != null && num < contractOffers.Count)
			{
				ContractOffer contractOffer = contractOffers[num];
				if (contractOffer != null && !(contractOffer.Pointer == __1.Pointer) && contractOffer.IsActiveNegolations && !(contractOffer.UserId != __1.UserId) && contractOffer.TransferPrice <= 0)
				{
					Human human2 = Session.OwnerOfTeam(contractOffer.TeamInput);
					if (human2 != null && human2 != human)
					{
						list.Add(contractOffer);
					}
				}
				num++;
			}
			if (list.Count == 0)
			{
				return true;
			}
			double num2 = Score(__1, user);
			ContractOffer contractOffer2 = null;
			double num3 = 0.0;
			foreach (ContractOffer item in list)
			{
				double num4 = Score(item, user);
				if (Beats(item, num4, __1, num2) && (contractOffer2 == null || Beats(item, num4, contractOffer2, num3)))
				{
					contractOffer2 = item;
					num3 = num4;
				}
			}
			MpLog.Event("competing-offer", $"{user.Id}: {__1.TeamInput} {__1.Salary} ({num2:0.##}) against {string.Join(", ", list.Select((ContractOffer o) => o.TeamInput + " " + o.Salary))}" + ((contractOffer2 == null) ? " - answered as usual" : $" - turned down, the offer of {contractOffer2.TeamInput} is better ({num3:0.##})"));
			if (contractOffer2 == null)
			{
				return true;
			}
			__0.DeactivatedOffer(__1);
			TellLoser(human, user, isTransfer: false);
			return false;
		}
		catch (Exception ex)
		{
			MpLog.Error("Competing offers (reply)", ex);
			return true;
		}
	}

	private static bool Beats(ContractOffer a, double sa, ContractOffer b, double sb)
	{
		if (sa != sb)
		{
			return sa > sb;
		}
		long ticks = a.CreateDate.Ticks;
		long ticks2 = b.CreateDate.Ticks;
		if (ticks != ticks2)
		{
			return ticks < ticks2;
		}
		return string.CompareOrdinal(a.TeamInput, b.TeamInput) < 0;
	}

	private static double Score(ContractOffer o, DataUser user)
	{
		double num = 1.0;
		try
		{
			DataPlayer dataPlayer = user.TryCast<DataPlayer>();
			DataTeam dataTeam = DataBase<DataTeams, DataTeam>.Get(o.TeamInput);
			if (dataPlayer != null && dataTeam != null && _willing != null)
			{
				float num2 = (float)_willing.Invoke(null, new object[4] { dataPlayer, dataTeam, o, false });
				if (!float.IsNaN(num2) && !float.IsInfinity(num2))
				{
					num = Math.Max(0.0001, num2);
				}
			}
		}
		catch
		{
		}
		return (double)Math.Max(1, o.Salary) * num;
	}

	private static void TellLoser(Human me, DataUser user, bool isTransfer)
	{
		string text = user.Nick ?? user.Id;
		using (Context.Enter(me))
		{
			DataEmail email = new DataEmail(EmailAuthorFactory.Create(user), isIncoming: true);
			if (isTransfer)
			{
				email.WithSubject(text + ": предложение перебито другим клубом")
					.WithBodyBeforeContent("Клуб-продавец отклонил ваше трансферное предложение по " + text + ", так как другой менеджер предложил более выгодные условия.");
			}
			else
			{
				email.WithSubject(text + " отклонил ваше предложение")
					.WithBodyBeforeContent("Спасибо за предложение. Другой клуб предложил более выгодные условия, поэтому я отклоняю ваш оффер.\n\n" + text);
			}
			DataEmails.Add(email);
		}
		MpLog.Event("competing-offer-mail", me.TeamId + ": " + text + " turned the offer down");
	}
}
