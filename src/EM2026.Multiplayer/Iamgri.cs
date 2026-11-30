using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class Iamgri
{
	private sealed class KeyedDrawState
	{
		public FieldInfo Field;

		public object Previous;
	}

	private sealed class AskedState
	{
		public IDictionary Table;

		public object Key;

		public object Value;

		public bool Had;
	}

	private sealed class PriceState
	{
		public string Key;

		public bool Had;

		public object Value;

		public object Dirty;
	}

	private sealed class TableState
	{
		public IDictionary Table;

		public System.Collections.Generic.List<DictionaryEntry> Entries;
	}

	private sealed class KeptTable
	{
		public FieldInfo Field;

		public FieldInfo Version;

		public object Table;

		public int VersionAt;

		public System.Collections.Generic.List<object> Items = new System.Collections.Generic.List<object>();

		public MethodInfo Clear;

		public MethodInfo Add;

		public bool Deep;

		public FieldInfo Dirty;

		public object DirtyAt;
	}

	private sealed class PackState
	{
		public int Pack;

		public int Next;

		public System.Collections.Generic.List<object> Pays = new System.Collections.Generic.List<object>();
	}

	internal sealed class MajorView
	{
		public string Id;

		public string Name;

		public System.DateTime Start;

		public System.DateTime Close;

		public bool Entered;

		public readonly System.Collections.Generic.Dictionary<string, int> Stage = new System.Collections.Generic.Dictionary<string, int>(System.StringComparer.Ordinal);
	}

	private sealed class OfflineEv
	{
		public DataTournament T;

		public string Id;

		public System.DateTime Start;

		public System.DateTime End;

		public int State;

		public bool Open;

		public System.DateTime Close;

		public bool PreClose;
	}

	private const int Stream = 13;

	private static bool _looked;

	private static bool _hooked;

	private static Assembly _core;

	private static volatile Assembly _newest;

	private static bool _watching;

	private static System.Collections.Generic.List<FieldInfo> _randoms = new System.Collections.Generic.List<FieldInfo>();

	private static readonly System.Collections.Generic.List<(string Name, System.Action Run)> Ticks = new System.Collections.Generic.List<(string, System.Action)>();

	private static readonly System.Collections.Generic.List<(string Name, System.Func<bool> Busy)> BusyChecks = new System.Collections.Generic.List<(string, System.Func<bool>)>();

	private static FieldInfo _dayRunning;

	private static MethodInfo _statsTick;

	private static FieldInfo _statsReady;

	internal static bool Driving;

	private static readonly System.Collections.Generic.List<FieldInfo> _pageOpen = new System.Collections.Generic.List<FieldInfo>();

	private static int _anchorIdentity;

	private static readonly string[] TickNames = new string[57]
	{
		"TourGuard.Tick", "Formats.Tick", "Vrs.Tick", "VrsLog.Tick", "Invites.Tick", "AnalystPace.Tick", "MapPools.Tick", "Scrims.Tick", "AcademyPurse.Tick", "DoubleDays.LoadTick",
		"DoubleDays.Tick", "MapIdentity.Tick", "BudgetAuto.Tick", "YearAwards.Tick", "TopTwenty.Tick", "Retirement.Tick", "RolePrefs.Tick", "Chemistry.Tick", "Reputation.Tick", "ClubReputation.Tick",
		"PriceMemory.Tick", "Dormant.Tick", "Debuts.Tick", "AiClauses.Tick", "ClubMoney.Tick", "LockedClub.Tick", "Lineups.Tick", "SquadMoves.Tick", "AcademyMoves.Tick", "TransferTalks.Tick",
		"TalentScouting.Tick", "Buyouts.Tick", "ClubPlan.Tick", "Ladder.Tick", "CoreBuyout.Tick", "Form.Tick", "PlayerForm.Tick", "HiddenTraits.Tick", "Negotiations.Tick", "PreContracts.Tick",
		"ContractTerms.Tick", "StandIns.Tick", "Regens.RepairNicks", "Regens.RepairMentals", "HiddenTraits.Ensure", "Ailments.Tick", "ScoutKnow.Tick", "MailScoutJob.LevelTick", "ScoutAssign.Tick", "Growth.Tick",
		"RoleStars.Tick", "StaffNations.Tick", "StaffAges.Tick", "TravelTalks.Tick", "AiIdentity.Tick", "SeasonReport.Tick", "AcademyNews.Tick"
	};

	private static readonly string[] AnchorIdentityMethods = new string[1] { "Invites.Load/1" };

	private static readonly (string Field, int Value)[] Throttles = new(string, int)[11]
	{
		("Scrims._frame", 22),
		("AcademyPurse._frame", 16),
		("DoubleDays._tick", 119),
		("MapIdentity._frame", 40),
		("BudgetAuto._frame", 29),
		("YearAwards._frame", 22),
		("TransferTalks._tick", 119),
		("CoreBuyout._frame", 30),
		("TravelTalks._frame", 29),
		("SeasonReport._frame", 46),
		("AcademyNews._frame", 40)
	};

	private static readonly string[] FrameCaches = new string[4] { "Invites._evsFrame", "ScoutKnow._scoutFrame", "ScoutKnow._mineFrame", "ScoutKnow._nfFrame" };

	private static readonly System.Collections.Generic.List<(FieldInfo Field, object Value)> ThrottleFields = new System.Collections.Generic.List<(FieldInfo, object)>();

	private static readonly System.Collections.Generic.List<(FieldInfo Field, object Value)> FrameCacheFields = new System.Collections.Generic.List<(FieldInfo, object)>();

	private static readonly string[] DayStamps = new string[1] { "AiIdentity._day" };

	private static readonly string[] Memos = new string[23]
	{
		"RolePrefs._memo", "RoleStars._cache", "PlayerMoney._paid", "MarketView._cache", "ClubPlan._form", "ClubMoney._bills", "ClubMoney._limits", "Lineups._atCache", "Chemistry._cache", "TourData._cache",
		"TourData._cacheN", "TourData._parts", "TourData._allCache", "MarketPrice._fees", "MarketView._scout", "SquadNeeds._needs", "MatchStats._mapPts", "TourData._teamCache", "TourData._betweenCache", "MatchStats._awpStyle",
		"MatchStats._hsStyle", "Negotiations._aims", "PlayerModel._cache"
	};

	private static MethodInfo _keptFinished;

	private static int _keptSwaps;

	private static bool _offloadSaid;

	private static FieldInfo _formRng;

	private static FieldInfo _hiddenRng;

	private static string _careerKey;

	private static FieldInfo _userAsks;

	private static bool _resendPatched;

	private static MethodInfo _setAiMoney;

	private static int _aiMoneySwaps;

	[System.ThreadStatic]
	internal static bool ManagerBidNow;

	private static readonly System.Collections.Generic.List<(FieldInfo Field, MethodInfo Clear)> MemoFields = new System.Collections.Generic.List<(FieldInfo, MethodInfo)>();

	private static readonly (string Method, string Table, int KeyArg, string Loader)[] FirstAsked = new(string, string, int, string)[3]
	{
		("PlayerForm.Touch", "PlayerForm._f", 0, "PlayerForm.Load/0"),
		("HiddenTraits.Season", "HiddenTraits._s", 0, "HiddenTraits.LoadState/0"),
		("HiddenTraits.TeamEvent", "HiddenTraits._t", 0, "HiddenTraits.LoadState/0")
	};

	private static readonly System.Collections.Generic.Dictionary<MethodBase, (FieldInfo Table, int KeyArg, MethodInfo Loader)> FirstAskedOf = new System.Collections.Generic.Dictionary<MethodBase, (FieldInfo, int, MethodInfo)>();

	private static readonly string[] StringHashMethods = new string[3] { "RolePrefs.Tick", "Regens.RepairMentals", "PlayerForm.Touch" };

	private static readonly string[] ScreenFlags = new string[2] { "PreMatch.get_IsOpen", "PostMatch.get_IsOpen" };

	private const BindingFlags Statics = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	public static Harmony Harmony;

	private static readonly System.Collections.Generic.HashSet<string> GamePatched = new System.Collections.Generic.HashSet<string>();

	private static readonly System.Collections.Generic.HashSet<string> AiClubSystems = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal)
	{
		"ClubMoney.Tick", "AcademyPurse.Tick", "Lineups.Tick", "SquadMoves.Tick", "AcademyMoves.Tick", "TalentScouting.Tick", "Buyouts.Tick", "ClubPlan.Tick", "Ladder.Tick", "ContractTerms.Tick",
		"AiClauses.Tick", "StandIns.Tick", "Dormant.Tick", "StaffNations.Tick", "StaffAges.Tick", "PreContracts.Tick", "Negotiations.Tick", "AiIdentity.Tick", "Debuts.Tick", "MapIdentity.Tick"
	};

	internal static int IdentityLoadsDeferred;

	private static FieldInfo _priceMem;

	private static FieldInfo _priceDirty;

	private static readonly string[] AiPassTypes = new string[5] { "AiAcquisitionPasses", "AiListingPasses", "AiEventReactionPasses", "AiRosterLifecyclePasses", "AiEconomyPasses" };

	private static readonly System.Collections.Generic.Dictionary<string, int> _shownPrice = new System.Collections.Generic.Dictionary<string, int>(System.StringComparer.Ordinal);

	internal static int ShownSkips;

	[System.ThreadStatic]
	private static int _screenAsk;

	private static readonly Regex RefreshName = new Regex("^(Renew|Refresh|RefreshAll)$");

	private static System.Collections.Generic.List<(object Table, System.Collections.Generic.List<DictionaryEntry> Entries)> _memoSnapshot;

	private static System.Collections.Generic.List<(FieldInfo Field, long At)> _stampSnapshot;

	private static readonly System.Collections.Generic.HashSet<string> _tracedBack = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

	private static int _tracedBackDay = -1;

	private static readonly System.Collections.Generic.HashSet<string> _tracedRoles = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

	private static int _tracedRolesDay = -1;

	private static readonly bool Tracing = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-iamgri-trace") >= 0;

	private static MethodInfo _invProcess;

	private static MethodInfo _invToday;

	private static FieldInfo _invDay;

	private static long _invSeen = -1L;

	private static bool _invRerun;

	private static readonly (string Method, string Table)[] ScreenWhatIfs = new(string, string)[4]
	{
		("Vrs.Explain/3", "Vrs._events"),
		("Vrs.Stakes/6", "Vrs._events"),
		("Vrs.Both/7", "Vrs._events"),
		("ClubPlan.StateOf/2", "ClubPlan._state")
	};

	private static readonly System.Collections.Generic.Dictionary<MethodBase, FieldInfo> WhatIfTable = new System.Collections.Generic.Dictionary<MethodBase, FieldInfo>();

	private static object _menuItem;

	private static TMP_Text _menuText;

	private static TMP_Text _loadText;

	private static readonly string[] OffInSharedCareer = new string[4] { "Scrims.Tick/0", "BudgetAuto.Tick/0", "BudgetAuto.BonusPost/0", "ScoutAssign.WatchlistRescout/1" };

	private static readonly string[] PassThroughInSharedCareer = new string[0];

	private static readonly string[] PerHumanChecks = new string[2] { "SeasonReport", "AcademyNews" };

	private static readonly System.Collections.Generic.Dictionary<string, (FieldInfo Day, MethodInfo Check)> _perHumanCheck = new System.Collections.Generic.Dictionary<string, (FieldInfo, MethodInfo)>(System.StringComparer.Ordinal);

	private static readonly System.Collections.Generic.Dictionary<string, System.DateTime> _perHumanSeen = new System.Collections.Generic.Dictionary<string, System.DateTime>(System.StringComparer.Ordinal);

	private static MethodInfo _userBidsWeekly;

	private static FieldInfo _ubMonth;

	private static FieldInfo _ubSent;

	private static bool _bidsForOthers;

	private static FieldInfo _passiveFlag;

	private static FieldInfo _splitsMemo;

	private static int _splitScreen;

	internal static int SplitSkips;

	private static readonly string[] ButtonActions = new string[11]
	{
		"ScoutKnow.Assign/1", "ScoutKnow.Unassign/1", "ScoutKnow.SetPack/1", "StandIns.SignMine/2", "LoanRecall.Recall/2", "PreContracts.Offer/1", "ContractReminders.Offer/1", "ContractReminders.Expire/1", "RolePrefs.UserEntry/2", "RolePrefs.MarkUser/1",
		"TrainingPage.ToggleAuto/0"
	};

	private static readonly (string Method, string What)[] NotSharedYet = new(string, string)[2]
	{
		("CoreBuyout.OpenFor/2", "Buying a club's core"),
		("QuickMatch.Start/0", "The mod's own match start")
	};

	private static readonly System.Collections.Generic.Dictionary<MethodBase, string> NotSharedYetOf = new System.Collections.Generic.Dictionary<MethodBase, string>();

	private static MethodInfo _setPending;

	private static bool _settingPending;

	private static readonly string[] ScreenTables = new string[5] { "RolePrefs._recs*", "RolePrefs._entries", "ClubPlan._state", "Formats._shaped", "Formats._matchDays" };

	private static readonly string[] SessionStartMemos = new string[2] { "Formats._shaped", "Formats._matchDays" };

	private static readonly MethodInfo CloneRecord = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly System.Collections.Generic.List<KeptTable> _keptTables = new System.Collections.Generic.List<KeptTable>();

	private static readonly string[] ScreenStamps = new string[7] { "MarketView._mapDay", "MarketView._mainDay", "SquadNeeds._starsDay", "SquadNeeds._standingDay", "SquadNeeds._placesDay", "Negotiations._levelsDay", "Negotiations._aimsDay" };

	private static readonly System.Collections.Generic.List<(FieldInfo Field, long At)> _stamps = new System.Collections.Generic.List<(FieldInfo, long)>();

	private static readonly System.Collections.Generic.List<FieldInfo> _stampFields = new System.Collections.Generic.List<FieldInfo>();

	private static bool _keptValid;

	private static int _putBack;

	private static int _unpairedDay = -1;

	private static bool _everEnded;

	private static MethodInfo _payBacking;

	private static FieldInfo _paidMonth;

	private static bool _payingOthers;

	private static readonly string[] GuidTypes = new string[5] { "Calendar", "ContractTerms", "PreContracts", "Ladder", "TalentScouting" };

	private static System.Random _guidRng = new System.Random(1);

	private static bool _saidNoOdds;

	private static readonly string[] SelfSwitches = new string[7] { "MatchOdds", "MatchStats", "Veto", "ScoutPrices", "FastStaff", "PageParking", "Regens" };

	private static readonly System.Collections.Generic.Dictionary<string, (System.Type Type, bool Off)> _switchSeen = new System.Collections.Generic.Dictionary<string, (System.Type, bool)>();

	private static readonly bool TimeTicks = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-time-ticks") >= 0;

	private static readonly System.Collections.Generic.Dictionary<string, double> _tickMs = new System.Collections.Generic.Dictionary<string, double>();

	private static readonly FieldInfo Impl = typeof(System.Random).GetField("_impl", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly System.Collections.Generic.HashSet<string> Complained = new System.Collections.Generic.HashSet<string>();

	private static readonly string[] UnorderedFiles = new string[1] { "/roles-" };

	private static readonly string[] PerPcFiles = new string[4] { "/faces-", "/talks-", "emskin-teamstats/", "/columns-" };

	private const int DetailLimit = 300000;

	private static MethodInfo _purseTick;

	private static FieldInfo _purseFrame;

	internal static readonly bool BudgetPerPlayer = false;

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private static FieldInfo _baKept;

	private static FieldInfo _baShares;

	private static FieldInfo _baSlot;

	private static FieldInfo _baDirty;

	private static FieldInfo _baShort;

	private static FieldInfo _baMailCount;

	private static FieldInfo _baFrame;

	private static FieldInfo _baAllocations;

	private static FieldInfo _baMailsDropped;

	private static FieldInfo _baDayRunning;

	private static MethodInfo _baState;

	private static MethodInfo _baSave;

	private static MethodInfo _baUserSet;

	private static MethodInfo _baTick;

	private static MethodInfo _baMyTeamId;

	private static bool _budgetRunning;

	private static bool _budgetUserSet;

	private static Human _budgetOther;

	private static int _baAnchorKept;

	private static System.Collections.Generic.Dictionary<BudgetType, float> _baAnchorShares;

	private static bool _baAnchorDirty;

	private static string _baAnchorSlot;

	private static BudgetType[] _baAnchorShort;

	private static int _budgetAllocAt;

	private static int _budgetDropAt;

	private static int _anchorAllocAt;

	private static int _anchorDropAt;

	private static readonly System.Collections.Generic.Dictionary<string, BudgetType[]> _budgetShort = new System.Collections.Generic.Dictionary<string, BudgetType[]>(System.StringComparer.Ordinal);

	private static readonly System.Collections.Generic.HashSet<string> _budgetSaid = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

	private static FieldInfo _cbBid;

	private static FieldInfo _cbSlot;

	private static FieldInfo _cbFrame;

	private static FieldInfo _cbSeller;

	private static FieldInfo _cbFee;

	private static FieldInfo _cbPremium;

	private static FieldInfo _cbAskPct;

	private static FieldInfo _cbAskAmt;

	private static FieldInfo _cbValue;

	private static FieldInfo _cbCanSend;

	private static FieldInfo _cbRoot;

	private static MethodInfo _cbLoad;

	private static MethodInfo _cbTick;

	private static MethodInfo _cbTickWindow;

	private static MethodInfo _cbTicked;

	private static MethodInfo _cbChance;

	private static MethodInfo _cbHash;

	private static MethodInfo _cbWage;

	private static MethodInfo _cbClose;

	private static System.Type _cbBidType;

	private static readonly System.Collections.Generic.Dictionary<string, object> _bidOf = new System.Collections.Generic.Dictionary<string, object>(System.StringComparer.Ordinal);

	private static bool _cbPerHuman;

	private static System.DateTime _cbOthersDay;

	internal static bool CoreBuyForEveryone;

	private static readonly string[] BidFields = new string[14]
	{
		"Key", "Seller", "State", "Why", "Ids", "Wages", "Fee", "Premium", "Ask", "Chance",
		"AskAmt", "Made", "Due", "Answered"
	};

	private static string _anchorCbState;

	internal static readonly bool MemCheckOn = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-iamgri-memcheck") >= 0;

	private static readonly System.Collections.Generic.HashSet<string> MemDump = ArgSet("-mp-iamgri-memdump");

	private static System.Collections.Generic.List<FieldInfo> _memFields;

	private static System.Collections.Generic.Dictionary<string, string> _memEnd;

	private static System.Collections.Generic.Dictionary<System.IntPtr, string> _ids;

	private const int MemCap = 400000;

	private static FieldInfo _skJobs;

	private static FieldInfo _skScoutFrame;

	private static FieldInfo _skMineFrame;

	private static FieldInfo _skSlot;

	private static MethodInfo _skJobsDay;

	private static MethodInfo _skLoad;

	private static FieldInfo _jPlayer;

	private static FieldInfo _jScout;

	private static FieldInfo _jStart;

	private static FieldInfo _jDue;

	private static System.Type _jType;

	private static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>> _scoutJobsOf = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>>(System.StringComparer.Ordinal);

	private static bool _scoutPerHuman;

	private static System.DateTime _scoutOthersDay;

	private static IDictionary _skRecs;

	private static FieldInfo _recReport;

	private static MethodInfo _skRecOf;

	private static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>> _reportsOf = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>>(System.StringComparer.Ordinal);

	private static string _reportsShown;

	private static bool _reportsPerHuman;

	private static MethodInfo _skCareerStart;

	private static MethodInfo _skOwn;

	private static MethodInfo _rawDate;

	internal static readonly bool RngTracing = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-rngtrace") >= 0;

	private static FieldInfo _statsRng;

	private static bool _rngHooked;

	private static string _rngMatch = "?";

	private static int _rngMap;

	private static FieldInfo _ourWinners;

	private static FieldInfo _gameWinners;

	private static int _ourWinnersSeen;

	private static int _gameWinnersSeen;

	private static FieldInfo _foHooks;

	private static object _foSeenFor;

	private static FieldInfo _fcOff;

	private static object _fcSeenFor;

	private static readonly bool KeepFastCounts = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-test-keep-fastcounts") >= 0;

	private static FieldInfo _skPack;

	private static FieldInfo _skNext;

	private static FieldInfo _skPays;

	private static MethodInfo _skPayMonth;

	private static bool _packPerHuman;

	private static string _packShown;

	private static System.DateTime _packOthersDay;

	private static readonly System.Collections.Generic.Dictionary<string, PackState> _packOf = new System.Collections.Generic.Dictionary<string, PackState>(System.StringComparer.Ordinal);

	private static MethodInfo _ttSteered;

	private static System.Type _ttPrep;

	private static bool _ttApplying;

	private static object _ttPendingPrep;

	private static string _ttPendingNick;

	private static System.Collections.Generic.List<(ContractOffer Offer, string Id, int[] Fields)> _ttBefore;

	internal static bool TalksForEveryone;

	private static readonly string[] PrepFields = new string[11]
	{
		"Id", "Key", "Club", "Buying", "Final", "Over", "K", "Next", "Limit", "Price",
		"Mark"
	};

	private static readonly bool TracingChecks = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-iamgri-checks") >= 0;

	private static FieldInfo _tpDirty;

	private static bool _permaWatched;

	private static FieldInfo _cstvItem;

	private static FieldInfo _cstvHl;

	private static FieldInfo _cstvHlCol;

	private static FieldInfo _cstvHlNow;

	private static FieldInfo _pmCanPlay;

	private static FieldInfo _pmPlay;

	private static FieldInfo _pmCanQuick;

	private static FieldInfo _btnGo;

	private static FieldInfo _pmQuick;

	private static MethodInfo _placeButton;

	private static FieldInfo _sbItems;

	private static FieldInfo _sbKey;

	private static FieldInfo _sbOn;

	private static FieldInfo _sbLabel;

	private static MethodInfo _sbPaintItem;

	private static FieldInfo _setExit;

	private static FieldInfo _setRoot;

	private static FieldInfo _btnLabel;

	private static FieldInfo _starsCache;

	private static bool _starsLooked;

	private static MethodInfo _crRead;

	private static MethodInfo _crAnswer;

	private static FieldInfo _noteLoan;

	private static FieldInfo _noteUser;

	private static FieldInfo _vrsPoints;

	private static FieldInfo _vrsComputed;

	private static FieldInfo _vrsPointsValue;

	private static MethodInfo _fmtEnsureInit;

	private static readonly System.Collections.Generic.Dictionary<string, System.IntPtr> _stagesReady = new System.Collections.Generic.Dictionary<string, System.IntPtr>(System.StringComparer.Ordinal);

	private static int _stagesInitialised;

	private static bool _majorLooked;

	private static FieldInfo _recOrder;

	private static FieldInfo _recStage;

	private static FieldInfo _evMajor;

	private static FieldInfo _evName;

	private static FieldInfo _evLan;

	private static MethodInfo _invAdd;

	private static MethodInfo _invClash;

	private static MethodInfo _invFill;

	private static MethodInfo _invFillOpen;

	private static MethodInfo _invEntered;

	private static MethodInfo _invLoad;

	private const int OfflineSignUpDays = 60;

	private const int OfflineSignUpBeforeClose = 7;

	private static string _asOfflineTeam;

	private static DataTeam _asOfflineTeamObj;

	private static long _offlineInvSeen = -1L;

	private static MethodInfo _invAnswer;

	private static MethodInfo _invSignUp;

	private static MethodInfo _invEvents;

	private static FieldInfo _invRecs;

	private static FieldInfo _recSt;

	private static FieldInfo _evT;

	private static FieldInfo _evId;

	private static FieldInfo _evStart;

	private static FieldInfo _evEnd;

	private static FieldInfo _evState;

	private static PropertyInfo _evOpen;

	private static PropertyInfo _evCloseDay;

	private static PropertyInfo _evPreClose;

	private static readonly System.Collections.Generic.HashSet<string> _offlineBandSaid = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

	private static MethodInfo _invSkip;

	private static MethodInfo _invMaxRank;

	private static bool _bandLooked;

	private static MethodInfo _pcDeal;

	private static MethodInfo _pcAiPass;

	private static MethodInfo _pcDrop;

	private static long _lastAiPassSig = long.MinValue;

	private static MethodInfo _pcLoadRecs;

	private static MethodInfo _pcSaveRecs;

	private static FieldInfo _pcRecs;

	private static FieldInfo _pcRecPlayer;

	private static FieldInfo _pcRecBuyer;

	private static FieldInfo _pcRecSeller;

	private static FieldInfo _ctKept;

	private static FieldInfo _ctLock;

	private static FieldInfo _ctDirty;

	private static FieldInfo _ctTermsId;

	private static FieldInfo _ctTermsPlayer;

	private static FieldInfo _ctTermsTo;

	private static MethodInfo _ctLoad;

	private static MethodInfo _ctSave;

	private static MethodInfo _homeMyTeam;

	public static bool Installed => Core != null;

	private static Assembly Core
	{
		get
		{
			if (_looked)
			{
				return _core;
			}
			_looked = true;
			try
			{
				_core = _newest;
				if (_core == null)
				{
					Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
					foreach (Assembly assembly in assemblies)
					{
						if (IsCore(assembly))
						{
							_core = assembly;
						}
					}
				}
				if (_core == null)
				{
					return null;
				}
				System.Collections.Generic.List<FieldInfo> list = new System.Collections.Generic.List<FieldInfo>();
				System.Type[] types = _core.GetTypes();
				for (int j = 0; j < types.Length; j++)
				{
					FieldInfo[] fields = types[j].GetFields(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (FieldInfo fieldInfo in fields)
					{
						if (fieldInfo.FieldType == typeof(System.Random) && !fieldInfo.IsLiteral)
						{
							list.Add(fieldInfo);
						}
					}
				}
				list.Sort((FieldInfo a, FieldInfo b) => string.CompareOrdinal(Name(a), Name(b)));
				_randoms = list;
				MpLog.Event("iamgri", $"found, {list.Count} random generators");
			}
			catch (System.Exception ex)
			{
				MpLog.Error("Couldn't look at the iamgri mod", ex);
			}
			return _core;
		}
	}

	private static bool Shared
	{
		get
		{
			if (!Session.Active)
			{
				return MpGame.ActiveMode != "off";
			}
			return true;
		}
	}

	internal static int ScreenAskDepth => _screenAsk;

	public static System.Collections.Generic.Dictionary<string, byte[]> LastFiles { get; private set; } = new System.Collections.Generic.Dictionary<string, byte[]>();

	private static bool BudgetActive
	{
		get
		{
			if (BudgetPerPlayer && _baTick != null)
			{
				return Session.Active;
			}
			return false;
		}
	}

	internal static bool PackagePerHuman => _packPerHuman;

	private static bool Sharing
	{
		get
		{
			if (TalksForEveryone && Session.Active && !_ttApplying && !CommandBus.Applying && !Lockstep.Simulating)
			{
				return Context.OnMainThread;
			}
			return false;
		}
	}

	private static bool CheckNow
	{
		get
		{
			if (Session.Active)
			{
				return FirewallPatches.SharedLogicNow;
			}
			return false;
		}
	}

	private static void FindCounters(System.Collections.Generic.List<string> missing)
	{
		(string, int)[] throttles = Throttles;
		for (int i = 0; i < throttles.Length; i++)
		{
			var (name, value) = throttles[i];
			AddField(name, value, ThrottleFields, missing);
		}
		string[] frameCaches = FrameCaches;
		for (int j = 0; j < frameCaches.Length; j++)
		{
			AddField(frameCaches[j], -1, FrameCacheFields, missing);
		}
		AddField("MatchStats._weaponCalls", 0, FrameCacheFields, missing);
		frameCaches = DayStamps;
		string[] array = frameCaches;
		foreach (string text in array)
		{
			int num = text.IndexOf('.');
			FieldInfo fieldInfo = T(text.Substring(0, num))?.GetField(text.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo == null || fieldInfo.FieldType != typeof(System.DateTime))
			{
				missing.Add(text);
			}
			else
			{
				FrameCacheFields.Add((fieldInfo, default(System.DateTime)));
			}
		}
	}

	private static void AddField(string name, int value, System.Collections.Generic.List<(FieldInfo, object)> to, System.Collections.Generic.List<string> missing)
	{
		int num = name.IndexOf('.');
		FieldInfo fieldInfo = T(name.Substring(0, num))?.GetField(name.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (fieldInfo == null || (fieldInfo.FieldType != typeof(int) && fieldInfo.FieldType != typeof(long)))
		{
			missing.Add(name);
		}
		else
		{
			to.Add((fieldInfo, (fieldInfo.FieldType == typeof(long)) ? ((object)(long)value) : ((object)value)));
		}
	}

	private static void Set(System.Collections.Generic.List<(FieldInfo Field, object Value)> fields)
	{
		foreach (var (fieldInfo, value) in fields)
		{
			try
			{
				fieldInfo.SetValue(null, value);
			}
			catch (System.Exception ex)
			{
				Complain(Name(fieldInfo), ex.GetBaseException().Message);
			}
		}
	}

	private static void FindKeptReaders(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_keptFinished = M("PlayerStatsData.Finished/1");
		if (_keptFinished == null || _keptFinished.ReturnType.IsValueType)
		{
			missing.Add("PlayerStatsData.Finished (shared work reads the events themselves)");
			_keptFinished = null;
			return;
		}
		int num = 0;
		string[] array = new string[3] { "TourData.Resolve/3", "TourData.KeptTeam/2", "TourData.Between/4" };
		foreach (string text in array)
		{
			MethodInfo methodInfo = M(text);
			if (methodInfo == null)
			{
				missing.Add(text + " (kept events)");
				continue;
			}
			try
			{
				_keptSwaps = 0;
				harmony.Patch(methodInfo, null, null, new HarmonyMethod(typeof(Iamgri), "KeptReaderCode"));
				if (_keptSwaps == 0)
				{
					missing.Add(text + " (no kept question found)");
				}
				num += _keptSwaps;
			}
			catch (System.Exception ex)
			{
				missing.Add(text + " (" + ex.GetBaseException().Message + ")");
			}
		}
		MpLog.Event("iamgri", $"kept events: {num} question(s) in the event reader answered from the events themselves in shared work");
	}

	private static void FindDayOffload(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("DayOffload.Post/2");
		if (methodInfo == null)
		{
			missing.Add("DayOffload.Post (iamgri's background match day stays on)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "NoOffloadInSession"));
		}
		catch (System.Exception ex)
		{
			missing.Add("DayOffload.Post (" + ex.GetBaseException().Message + ")");
		}
	}

	private static bool NoOffloadInSession()
	{
		if (!Session.Active)
		{
			return true;
		}
		if (!_offloadSaid)
		{
			_offloadSaid = true;
			MpLog.Event("iamgri", "day offload: iamgri's background match day left out in a shared career");
		}
		return false;
	}

	private static void FindKeyedDraws(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_formRng = T("PlayerForm")?.GetField("_rng", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_hiddenRng = T("HiddenTraits")?.GetField("_rng", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_formRng?.FieldType != typeof(System.Random))
		{
			_formRng = null;
		}
		if (_hiddenRng?.FieldType != typeof(System.Random))
		{
			_hiddenRng = null;
		}
		HarmonyMethod finalizer = new HarmonyMethod(typeof(Iamgri), "KeyedDrawOut");
		(string, string, FieldInfo)[] array = new(string, string, FieldInfo)[3]
		{
			("PlayerForm.Touch/2", "FormDrawIn", _formRng),
			("HiddenTraits.Season/2", "SeasonDrawIn", _hiddenRng),
			("HiddenTraits.TeamEvent/2", "TeamEventDrawIn", _hiddenRng)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, FieldInfo) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			FieldInfo item3 = tuple.Item3;
			MethodInfo methodInfo = M(item);
			if (methodInfo == null || item3 == null)
			{
				missing.Add(item + " (its draw could differ by who asks first)");
				continue;
			}
			try
			{
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), item2)
				{
					priority = 800
				}, null, null, finalizer, null);
			}
			catch (System.Exception ex)
			{
				missing.Add(item + " (" + ex.GetBaseException().Message + ")");
			}
		}
	}

	private static void FormDrawIn(string __0, string __1, out KeyedDrawState __state)
	{
		__state = ((string.IsNullOrEmpty(__0) || string.IsNullOrEmpty(__1)) ? null : KeyedDraw(_formRng, "form|" + __0 + "|" + __1));
	}

	private static void SeasonDrawIn(string __0, out KeyedDrawState __state)
	{
		__state = (string.IsNullOrEmpty(__0) ? null : KeyedDraw(_hiddenRng, "season|" + __0 + "|" + GlobalValues.CurrentDate.Ticks / 864000000000L));
	}

	private static void TeamEventDrawIn(string __0, string __1, out KeyedDrawState __state)
	{
		__state = ((string.IsNullOrEmpty(__0) || string.IsNullOrEmpty(__1)) ? null : KeyedDraw(_hiddenRng, "teamevent|" + __0 + "|" + __1));
	}

	private static void ReadCareerKey()
	{
		_careerKey = null;
		string text = null;
		try
		{
			text = SlotController.CurrentSlot;
		}
		catch
		{
		}
		try
		{
			string text2 = StateDir();
			if (text2 != null && !string.IsNullOrEmpty(text))
			{
				string text3 = string.Concat(text.Split(Path.GetInvalidFileNameChars()));
				string path = Path.Combine(text2, "career-" + text3 + ".txt");
				if (File.Exists(path))
				{
					string text4 = File.ReadAllText(path).Trim().Split(';')[0].Trim();
					if (text4.Length > 0)
					{
						_careerKey = "career:" + text4;
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("career seed", ex.GetBaseException().Message);
		}
		if (_careerKey == null && !string.IsNullOrEmpty(text))
		{
			_careerKey = "slot:" + text;
		}
		uint num = 2166136261u;
		string text5 = _careerKey ?? "";
		foreach (char c in text5)
		{
			num ^= c;
			num *= 16777619;
		}
		MpLog.Event("iamgri", $"session start: keyed draws from {((_careerKey == null) ? "the session's seed (no career seed found)" : (_careerKey.StartsWith("career:") ? "the career's seed" : "the slot (no career seed file)"))} [{num:X8}]");
	}

	private static KeyedDrawState KeyedDraw(FieldInfo field, string key)
	{
		if (!Session.Active || field == null)
		{
			return null;
		}
		try
		{
			ulong num = 14695981039346656037uL;
			string text = (_careerKey ?? GlobalValues.WorldSeed.ToString()) + "|" + key;
			foreach (char c in text)
			{
				num ^= c;
				num *= 1099511628211L;
			}
			KeyedDrawState result = new KeyedDrawState
			{
				Field = field,
				Previous = field.GetValue(null)
			};
			field.SetValue(null, new System.Random((int)(num ^ (num >> 32))));
			return result;
		}
		catch (System.Exception ex)
		{
			Complain("keyed draw " + key.Split('|')[0], ex.GetBaseException().Message);
			return null;
		}
	}

	private static System.Exception KeyedDrawOut(KeyedDrawState __state, System.Exception __exception)
	{
		if (__state != null)
		{
			try
			{
				__state.Field.SetValue(null, __state.Previous);
			}
			catch (System.Exception ex)
			{
				Complain("keyed draw (back)", ex.GetBaseException().Message);
			}
		}
		return __exception;
	}

	private static void FindUserAskResend(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_userAsks = T("SquadMoves")?.GetField("_userAsks", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_userAsks == null || _userAsks.FieldType != typeof(int))
		{
			missing.Add("SquadMoves._userAsks (a bid sent again could be refused on the other PCs)");
			_userAsks = null;
		}
		else if (!_resendPatched)
		{
			try
			{
				_resendPatched = true;
				harmony.Patch(AccessTools.Method(typeof(ContractEngine), "SendAgainTransferOffer"), new HarmonyMethod(typeof(Iamgri), "ResendIsAnAsk")
				{
					priority = 800
				}, null, null, new HarmonyMethod(typeof(Iamgri), "ResendAskDone"), null);
			}
			catch (System.Exception ex)
			{
				missing.Add("SendAgainTransferOffer (" + ex.GetBaseException().Message + ")");
			}
		}
	}

	private static void ResendIsAnAsk(out bool __state)
	{
		__state = false;
		if (!Session.Active || _userAsks == null)
		{
			return;
		}
		try
		{
			_userAsks.SetValue(null, (int)_userAsks.GetValue(null) + 1);
			__state = true;
		}
		catch
		{
		}
	}

	private static System.Exception ResendAskDone(bool __state, System.Exception __exception)
	{
		if (__state)
		{
			try
			{
				int num = (int)_userAsks.GetValue(null);
				if (num > 0)
				{
					_userAsks.SetValue(null, num - 1);
				}
			}
			catch
			{
			}
		}
		return __exception;
	}

	private static void FindPrizeMoney(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_setAiMoney = M("Prizes.SetAiMoney/3");
		MethodInfo methodInfo = M("Prizes.Post/1");
		if (_setAiMoney == null || methodInfo == null)
		{
			missing.Add("Prizes.SetAiMoney/Post (managers' clubs could be paid prizes as AI clubs)");
			_setAiMoney = null;
			return;
		}
		try
		{
			_aiMoneySwaps = 0;
			harmony.Patch(methodInfo, null, null, new HarmonyMethod(typeof(Iamgri), "PrizePostCode"));
			if (_aiMoneySwaps == 0)
			{
				missing.Add("Prizes.Post (no AI money call found)");
			}
			MpLog.Event("iamgri", $"prizes: {_aiMoneySwaps} AI-money call(s) skip managers' clubs");
		}
		catch (System.Exception ex)
		{
			missing.Add("Prizes.Post (" + ex.GetBaseException().Message + ")");
		}
	}

	private static System.Collections.Generic.IEnumerable<CodeInstruction> PrizePostCode(System.Collections.Generic.IEnumerable<CodeInstruction> code)
	{
		MethodInfo ours = AccessTools.Method(typeof(Iamgri), "AiMoneyUnlessManager");
		foreach (CodeInstruction item in code)
		{
			if (_setAiMoney != null && (item.opcode == OpCodes.Call || item.opcode == OpCodes.Callvirt) && item.operand is MethodInfo methodInfo && methodInfo == _setAiMoney)
			{
				_aiMoneySwaps++;
				CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, ours);
				codeInstruction.labels.AddRange(item.labels);
				codeInstruction.blocks.AddRange(item.blocks);
				yield return codeInstruction;
			}
			else
			{
				yield return item;
			}
		}
	}

	public static void AiMoneyUnlessManager(DataTeam team, int gamePaid, int share)
	{
		if (!Session.Active || team == null || Session.OwnerOfTeam(team) == null)
		{
			_setAiMoney.Invoke(null, new object[3] { team, gamePaid, share });
		}
	}

	private static void FindManagerDealGate(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("AiIdentity.UserOffer/3");
		if (methodInfo == null || methodInfo.ReturnType != typeof(bool))
		{
			missing.Add("AiIdentity.UserOffer (iamgri's AI rules may refuse bids between managers)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "ManagerBidPassesGate"));
		}
		catch (System.Exception ex)
		{
			missing.Add("AiIdentity.UserOffer (" + ex.GetBaseException().Message + ")");
		}
	}

	private static bool ManagerBidPassesGate(ref bool __result, ref bool __2)
	{
		if (!ManagerBidNow)
		{
			return true;
		}
		__result = true;
		__2 = false;
		return false;
	}

	private static System.Collections.Generic.IEnumerable<CodeInstruction> KeptReaderCode(System.Collections.Generic.IEnumerable<CodeInstruction> code)
	{
		MethodInfo ours = AccessTools.Method(typeof(Iamgri), "KeptUnlessShared");
		foreach (CodeInstruction item in code)
		{
			if (_keptFinished != null && (item.opcode == OpCodes.Call || item.opcode == OpCodes.Callvirt) && item.operand is MethodInfo methodInfo && methodInfo == _keptFinished)
			{
				_keptSwaps++;
				CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, ours);
				codeInstruction.labels.AddRange(item.labels);
				codeInstruction.blocks.AddRange(item.blocks);
				yield return codeInstruction;
				yield return new CodeInstruction(OpCodes.Castclass, _keptFinished.ReturnType);
			}
			else
			{
				yield return item;
			}
		}
	}

	public static object KeptUnlessShared(string tourId)
	{
		if (Session.Active && FirewallPatches.SharedLogicNow)
		{
			return null;
		}
		return _keptFinished.Invoke(null, new object[1] { tourId });
	}

	private static void FindMemos(System.Collections.Generic.List<string> missing)
	{
		string[] memos = Memos;
		foreach (string text in memos)
		{
			if (!(text == "MatchStats._mapPts") || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mp-test-keep-mappts") < 0)
			{
				int num = text.IndexOf('.');
				FieldInfo fieldInfo = T(text.Substring(0, num))?.GetField(text.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				MethodInfo methodInfo = fieldInfo?.FieldType.GetMethod("Clear", System.Type.EmptyTypes);
				if (fieldInfo == null || methodInfo == null)
				{
					missing.Add(text);
				}
				else
				{
					MemoFields.Add((fieldInfo, methodInfo));
				}
			}
		}
	}

	private static void ClearMemos()
	{
		foreach (var (fieldInfo, methodInfo) in MemoFields)
		{
			try
			{
				object value = fieldInfo.GetValue(null);
				if (value != null)
				{
					lock (value)
					{
						methodInfo.Invoke(value, null);
					}
				}
			}
			catch (System.Exception ex)
			{
				Complain(Name(fieldInfo), ex.GetBaseException().Message);
			}
		}
	}

	private static void FindFirstAsked(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		(string, string, int, string)[] firstAsked = FirstAsked;
		for (int i = 0; i < firstAsked.Length; i++)
		{
			(string, string, int, string) tuple = firstAsked[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			int item3 = tuple.Item3;
			string item4 = tuple.Item4;
			MethodInfo methodInfo = M(item);
			int num = item2.IndexOf('.');
			FieldInfo fieldInfo = T(item2.Substring(0, num))?.GetField(item2.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo methodInfo2 = M(item4);
			if (methodInfo == null || fieldInfo == null || methodInfo2 == null || methodInfo2.GetParameters().Length != 0)
			{
				missing.Add(item + "/" + item2 + "/" + item4);
			}
			else
			{
				try
				{
					FirstAskedOf[methodInfo] = (fieldInfo, item3, methodInfo2);
					harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeFirstAsked"), null, null, new HarmonyMethod(typeof(Iamgri), "AfterFirstAsked"), null);
				}
				catch (System.Exception ex)
				{
					missing.Add(item + " (" + ex.GetBaseException().Message + ")");
				}
			}
		}
	}

	private static void BeforeFirstAsked(MethodBase __originalMethod, object[] __args, out AskedState __state)
	{
		__state = null;
		if (!Session.Active || FirewallPatches.SharedLogicNow || !FirstAskedOf.TryGetValue(__originalMethod, out (FieldInfo, int, MethodInfo) value) || __args == null || value.Item2 >= __args.Length || __args[value.Item2] == null)
		{
			return;
		}
		try
		{
			value.Item3.Invoke(null, null);
		}
		catch (System.Exception ex)
		{
			Complain("first-asked table (read)", ex.GetBaseException().Message);
			return;
		}
		if (!(value.Item1.GetValue(null) is IDictionary dictionary))
		{
			return;
		}
		object key = __args[value.Item2];
		lock (dictionary)
		{
			__state = new AskedState
			{
				Table = dictionary,
				Key = key,
				Had = dictionary.Contains(key)
			};
			if (__state.Had)
			{
				__state.Value = dictionary[key];
			}
		}
	}

	private static System.Exception AfterFirstAsked(AskedState __state, System.Exception __exception)
	{
		if (__state == null)
		{
			return __exception;
		}
		try
		{
			lock (__state.Table)
			{
				if (__state.Had)
				{
					__state.Table[__state.Key] = __state.Value;
				}
				else
				{
					__state.Table.Remove(__state.Key);
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("first-asked value", ex.GetBaseException().Message);
		}
		return __exception;
	}

	private static string Name(FieldInfo f)
	{
		return f.DeclaringType.FullName + "." + f.Name;
	}

	private static System.Type T(string name)
	{
		return Core?.GetType(name, throwOnError: false);
	}

	internal static System.Type CoreType(string name)
	{
		return T(name);
	}

	private static MethodInfo M(string typeAndMethod)
	{
		int num = -1;
		int num2 = typeAndMethod.IndexOf('/');
		if (num2 >= 0)
		{
			num = int.Parse(typeAndMethod.Substring(num2 + 1));
			typeAndMethod = typeAndMethod.Substring(0, num2);
		}
		int num3 = typeAndMethod.IndexOf('.');
		System.Type type = T(typeAndMethod.Substring(0, num3));
		if (type == null)
		{
			return null;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == typeAndMethod.Substring(num3 + 1) && (num < 0 || methodInfo.GetParameters().Length == num))
			{
				return methodInfo;
			}
		}
		return null;
	}

	private static bool IsCore(Assembly a)
	{
		try
		{
			return a != null && a.GetName().Name == "EMSkinCore";
		}
		catch
		{
			return false;
		}
	}

	public static void Watch()
	{
		if (!_watching)
		{
			_watching = true;
			System.AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
		}
	}

	private static void OnAssemblyLoad(object sender, System.AssemblyLoadEventArgs e)
	{
		if (IsCore(e.LoadedAssembly))
		{
			ForgetMonoModLookups();
			_newest = e.LoadedAssembly;
		}
	}

	private static void ForgetMonoModLookups()
	{
		try
		{
			System.Type type = null;
			Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				if (!(assembly.GetName().Name != "MonoMod.Utils"))
				{
					type = assembly.GetType("MonoMod.Utils.ReflectionHelper", throwOnError: false);
					if (type != null)
					{
						break;
					}
				}
			}
			if (type == null)
			{
				MpLog.Warn("MonoMod's lookups: ReflectionHelper not found; a reloaded iamgri core may misbehave when patched.");
				return;
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			string[] array = new string[3] { "ResolveReflectionCache", "AssemblyCache", "AssembliesCache" };
			foreach (string text in array)
			{
				if (!(type.GetField(text, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary))
				{
					list.Add(text + " missing");
					continue;
				}
				int count;
				lock (dictionary)
				{
					count = dictionary.Count;
					dictionary.Clear();
				}
				list.Add($"{text} {count}");
			}
			MpLog.Info("iamgri core loading: MonoMod's remembered lookups forgotten (" + string.Join(", ", list) + ").");
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Forgetting MonoMod's lookups", ex);
		}
	}

	private static bool FirstGamePatch(string key)
	{
		return GamePatched.Add(key);
	}

	public static void CheckCore()
	{
		Assembly newest = _newest;
		if (!(newest == null) && (object)newest != _core)
		{
			bool num = _core != null;
			_looked = false;
			_hooked = false;
			_core = null;
			Ticks.Clear();
			BusyChecks.Clear();
			_pageOpen.Clear();
			ThrottleFields.Clear();
			FrameCacheFields.Clear();
			MemoFields.Clear();
			FirstAskedOf.Clear();
			Complained.Clear();
			_invProcess = null;
			_invDay = null;
			_invToday = null;
			_invSeen = -1L;
			ForgetOfflineEvents();
			ForgetPreContracts();
			_payBacking = null;
			_paidMonth = null;
			_userBidsWeekly = null;
			_ubMonth = null;
			_ubSent = null;
			_bidsForOthers = false;
			ForgetBudget();
			_memFields = null;
			_memEnd = null;
			_skJobs = null;
			_scoutPerHuman = false;
			_scoutJobsOf.Clear();
			_skRecs = null;
			_reportsPerHuman = false;
			_reportsOf.Clear();
			_reportsShown = null;
			_splitsMemo = null;
			_splitScreen = 0;
			_keptTables.Clear();
			_keptValid = false;
			_setPending = null;
			_randoms = new System.Collections.Generic.List<FieldInfo>();
			_dayRunning = null;
			_priceMem = null;
			_priceDirty = null;
			_statsTick = null;
			_statsReady = null;
			if (num)
			{
				MpLog.Event("iamgri", "the mod loaded its core again: hooking the new one");
			}
			Hook();
		}
	}

	public static void Hook()
	{
		Harmony harmony = Harmony;
		if (_hooked || harmony == null || !Installed)
		{
			return;
		}
		_hooked = true;
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		HarmonyMethod prefix = new HarmonyMethod(typeof(Iamgri), "Gate");
		HarmonyMethod prefix2 = new HarmonyMethod(typeof(Iamgri), "GateForce");
		string[] tickNames = TickNames;
		foreach (string text in tickNames)
		{
			MethodInfo m = M(text);
			if (m == null)
			{
				list.Add(text);
				continue;
			}
			try
			{
				ParameterInfo[] parameters = m.GetParameters();
				if (parameters.Length == 0)
				{
					harmony.Patch(m, prefix);
					if (m.ReturnType == typeof(void))
					{
						Ticks.Add((text, (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), m)));
						continue;
					}
					Ticks.Add((text, delegate
					{
						m.Invoke(null, null);
					}));
				}
				else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(bool))
				{
					harmony.Patch(m, prefix2);
					object[] args = new object[1] { false };
					Ticks.Add((text, delegate
					{
						m.Invoke(null, args);
					}));
				}
				else
				{
					list.Add(text + " (parameters)");
				}
			}
			catch (System.Exception ex)
			{
				list.Add(text + " (" + ex.GetBaseException().Message + ")");
			}
		}
		tickNames = AnchorIdentityMethods;
		foreach (string text2 in tickNames)
		{
			MethodInfo methodInfo = M(text2);
			if (methodInfo == null)
			{
				list.Add(text2);
			}
			else
			{
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "EnterAnchorIdentity"), null, null, new HarmonyMethod(typeof(Iamgri), "LeaveAnchorIdentity"), null);
			}
		}
		(string, string)[] array = new(string, string)[2]
		{
			("HomeData.MyTeam", "AfterMyTeam"),
			("HomeData.MyTeamId", "AfterMyTeamId")
		};
		for (int num = 0; num < array.Length; num++)
		{
			(string, string) tuple = array[num];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			MethodInfo methodInfo2 = M(item);
			if (methodInfo2 == null)
			{
				list.Add(item);
			}
			else
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), item2));
			}
		}
		tickNames = ScreenFlags;
		foreach (string text3 in tickNames)
		{
			MethodInfo methodInfo3 = M(text3);
			if (methodInfo3 == null)
			{
				list.Add(text3);
			}
			else
			{
				harmony.Patch(methodInfo3, null, new HarmonyMethod(typeof(Iamgri), "NoScreenWhileDriving"));
			}
		}
		tickNames = StringHashMethods;
		foreach (string text4 in tickNames)
		{
			MethodInfo methodInfo4 = M(text4);
			if (methodInfo4 == null)
			{
				list.Add(text4);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo4, null, null, new HarmonyMethod(typeof(Iamgri), "StableHashes"));
			}
			catch (System.Exception ex2)
			{
				list.Add(text4 + " (" + ex2.GetBaseException().Message + ")");
			}
		}
		MethodInfo methodInfo5 = M("Invites.Write");
		if (methodInfo5 == null)
		{
			list.Add("Invites.Write");
		}
		else
		{
			harmony.Patch(methodInfo5, new HarmonyMethod(typeof(Iamgri), "AnchorAsMe"));
		}
		FindCounters(list);
		FindMemos(list);
		FindFirstAsked(harmony, list);
		FindGuids(harmony, list);
		FindWhatIfs(harmony, list);
		FindPerHumanCoreBuy(harmony, list);
		FindSharedTalks(harmony, list);
		FindButtons(harmony, list);
		FindPermaTakeOff(harmony, list);
		FindVrsCorePage(harmony, list);
		FindPreMatchButtons(harmony, list);
		FindSidebarLight(harmony, list);
		FindVrsAdjust(harmony, list);
		FindLoanOffer(harmony, list);
		FindSettingsExit(harmony, list);
		FindScreenTables(list);
		FindAiPasses(harmony, list);
		FindMoney(harmony, list);
		FindMajorSplits(harmony, list);
		FindExtrasOff(harmony, list);
		if (Tracing)
		{
			MethodInfo methodInfo6 = M("RolePrefs.Preferred/2");
			if (methodInfo6 != null)
			{
				harmony.Patch(methodInfo6, null, new HarmonyMethod(typeof(Iamgri), "AfterRoleAsk"));
			}
			else
			{
				list.Add("RolePrefs.Preferred (trace)");
			}
		}
		if (TracingChecks)
		{
			TraceChecks(harmony, list);
		}
		HookRngTrace(harmony);
		FindUserBids(harmony, list);
		FindPerHumanChecks(harmony, list);
		FindAcademyPurse(list);
		CompetingOffers.ScopeIamgri(harmony, M("OfferAvail.Why/1"));
		FindPerHumanScouting(harmony, list);
		FindPerHumanPackages(list);
		FindPerHumanDoubleDays(harmony, list);
		if (FirstGamePatch("DataTournament.AddParticipant"))
		{
			try
			{
				harmony.Patch(AccessTools.Method(typeof(DataTournament), "AddParticipant"), new HarmonyMethod(typeof(Iamgri), "NotTwice"));
			}
			catch (System.Exception ex3)
			{
				list.Add("DataTournament.AddParticipant (" + ex3.GetBaseException().Message + ")");
			}
		}
		AiTrace.PatchMapTrace(harmony);
		tickNames = new string[2] { "GetDisplayPrice", "GetDisplayPriceCached" };
		foreach (string text5 in tickNames)
		{
			MethodInfo methodInfo7 = AccessTools.Method(typeof(PlayerScouting), text5);
			if (methodInfo7 == null)
			{
				list.Add("PlayerScouting." + text5);
			}
			else if (FirstGamePatch("PlayerScouting." + text5))
			{
				try
				{
					harmony.Patch(methodInfo7, new HarmonyMethod(typeof(Iamgri), "ShownPriceDuringSharedWork")
					{
						priority = 800
					});
					harmony.Patch(methodInfo7, new HarmonyMethod(typeof(Iamgri), "ScreenAskIn"), new HarmonyMethod(typeof(Iamgri), "RememberShownPrice"), null, new HarmonyMethod(typeof(Iamgri), "ScreenAskOut"), null);
				}
				catch (System.Exception ex4)
				{
					list.Add($"PlayerScouting.{text5} ({ex4.GetBaseException().Message})");
				}
			}
		}
		FindInvites(harmony, list);
		FindPreContracts(harmony, list);
		MethodInfo methodInfo8 = M("PriceMemory.Post");
		_priceMem = T("PriceMemory")?.GetField("_mem", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_priceDirty = T("PriceMemory")?.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (methodInfo8 == null || _priceMem == null)
		{
			list.Add("PriceMemory.Post/_mem");
		}
		else
		{
			harmony.Patch(methodInfo8, new HarmonyMethod(typeof(Iamgri), "BeforePriceMemory"), null, null, new HarmonyMethod(typeof(Iamgri), "AfterPriceMemory"), null);
		}
		MethodInfo methodInfo9 = M("PreMatch.AskOdds");
		if (methodInfo9 == null)
		{
			list.Add("PreMatch.AskOdds");
		}
		else
		{
			harmony.Patch(methodInfo9, new HarmonyMethod(typeof(Iamgri), "NotInSharedCareer"));
		}
		tickNames = new string[2] { "PreMatch", "PostMatch" };
		foreach (string text6 in tickNames)
		{
			FieldInfo fieldInfo = T(text6)?.GetField("_open", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo == null || fieldInfo.FieldType != typeof(bool))
			{
				list.Add(text6 + "._open");
			}
			else
			{
				_pageOpen.Add(fieldInfo);
			}
		}
		_statsTick = M("PlayerStatsData.Tick/1");
		_statsReady = T("PlayerStatsData")?.GetField("Ready", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_statsTick == null || _statsReady == null || _statsReady.FieldType != typeof(bool))
		{
			list.Add("PlayerStatsData.Tick/Ready");
			_statsTick = null;
		}
		FindKeptReaders(harmony, list);
		FindManagerDealGate(harmony, list);
		FindRenewalTerms(harmony, list);
		FindFormatStages(harmony, list);
		FindPrizeMoney(harmony, list);
		FindDayOffload(harmony, list);
		FindUserAskResend(harmony, list);
		FindKeyedDraws(harmony, list);
		_dayRunning = T("Day")?.GetField("Running", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_dayRunning == null)
		{
			list.Add("Day.Running");
		}
		System.Collections.Generic.HashSet<System.Type> hashSet = new System.Collections.Generic.HashSet<System.Type>();
		tickNames = TickNames;
		foreach (string text7 in tickNames)
		{
			System.Type type = T(text7.Substring(0, text7.IndexOf('.')));
			if (type == null || !hashSet.Add(type))
			{
				continue;
			}
			string[] array2 = new string[2] { "Busy", "Waiting" };
			foreach (string text8 in array2)
			{
				PropertyInfo property = type.GetProperty(text8, BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && property.PropertyType == typeof(bool))
				{
					MethodInfo get = property.GetGetMethod(nonPublic: true);
					BusyChecks.Add((type.Name + "." + text8, () => (bool)get.Invoke(null, null)));
				}
				FieldInfo f = type.GetField(text8, BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (f != null && f.FieldType == typeof(bool))
				{
					BusyChecks.Add((type.Name + "." + text8, () => (bool)f.GetValue(null)));
				}
			}
		}
		tickNames = new string[2] { "Vrs", "MapPools" };
		foreach (string text9 in tickNames)
		{
			FieldInfo q = T(text9)?.GetField("_toRead", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (q == null)
			{
				list.Add(text9 + "._toRead");
				continue;
			}
			BusyChecks.Add((text9 + " queue", () => q.GetValue(null) is ICollection collection && collection.Count > 0));
		}
		MpLog.Message($"iamgri mod found: {Ticks.Count} daily systems, {BusyChecks.Count} busy flags, {_randoms.Count} random generators" + ((list.Count > 0) ? ("; NOT FOUND: " + string.Join(", ", list)) : ""));
	}

	private static bool Gate()
	{
		if (Shared)
		{
			return Driving;
		}
		return true;
	}

	private static bool GateForce(bool force)
	{
		return !Shared || Driving || force;
	}

	private static bool EnterAnchorIdentity(out bool __state)
	{
		__state = false;
		if (!Session.Active && Shared)
		{
			IdentityLoadsDeferred++;
			return false;
		}
		_anchorIdentity++;
		__state = true;
		return true;
	}

	private static System.Exception LeaveAnchorIdentity(bool __state, System.Exception __exception)
	{
		if (__state)
		{
			_anchorIdentity--;
		}
		return __exception;
	}

	private static void AfterMyTeam(ref DataTeam __result)
	{
		if (_anchorIdentity > 0 && Session.Active)
		{
			__result = Session.Anchor.Team;
		}
		else if (_asOfflineTeam != null && Session.Active)
		{
			__result = _asOfflineTeamObj;
		}
	}

	private static void AfterMyTeamId(ref string __result)
	{
		if (_anchorIdentity > 0 && Session.Active)
		{
			__result = Session.Anchor.TeamId;
		}
		else if (_asOfflineTeam != null && Session.Active)
		{
			__result = _asOfflineTeam;
		}
	}

	private static void FindAiPasses(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		int num = 0;
		HarmonyMethod prefix = new HarmonyMethod(typeof(Iamgri), "BeforeAiPass");
		string[] aiPassTypes = AiPassTypes;
		foreach (string text in aiPassTypes)
		{
			System.Type type = typeof(Windows).Assembly.GetType(text, throwOnError: false);
			if (type == null)
			{
				missing.Add(text + " (AI passes)");
				continue;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name.StartsWith("AI", System.StringComparison.Ordinal) && !methodInfo.IsGenericMethodDefinition && !(methodInfo.ReturnType != typeof(void)))
				{
					try
					{
						harmony.Patch(methodInfo, prefix);
						num++;
					}
					catch (System.Exception ex)
					{
						missing.Add($"{text}.{methodInfo.Name} ({ex.GetBaseException().Message})");
					}
				}
			}
		}
		MpLog.Event("iamgri", $"{num} AI market passes start from fresh memos");
	}

	private static long MarketStateSignature()
	{
		try
		{
			long sig = DataOffers.OfferActivityVersion;
			sig = sig * 397L + (DataOffers.ContractTransfers?.Count ?? 0);
			sig = sig * 397L + (DataOffers.Pricelist?.Count ?? 0);
			sig = sig * 397L + (DataOffers.TransferOffers?.Count ?? 0);
			sig = sig * 397L + (DataOffers.ContractOffers?.Count ?? 0);
			sig = sig * 397L + (DataBase<DataPlayers, DataPlayer>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataPlayer>>()?.Count ?? 0);
			return sig;
		}
		catch
		{
			return long.MinValue;
		}
	}

	internal static void PrepareForMatch()
	{
		if (!Installed || !_hooked)
		{
			return;
		}
		try
		{
			ClearMemos();
			Set(FrameCacheFields);
			_lastAiPassSig = long.MinValue;
		}
		catch
		{
		}
	}

	internal static void ClearRoleEntry(DataPlayer p)
	{
		if (!Installed || !_hooked || p == null)
		{
			return;
		}
		try
		{
			string id = p.Id;
			if (string.IsNullOrEmpty(id))
			{
				return;
			}
			System.Type rp = T("RolePrefs");
			if (rp != null)
			{
				FieldInfo entriesField = rp.GetField("_entries", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				object entriesObj = entriesField?.GetValue(null);
				if (entriesObj != null)
				{
					MethodInfo remove = entriesObj.GetType().GetMethod("Remove", new System.Type[1] { typeof(string) });
					lock (entriesObj)
					{
						remove?.Invoke(entriesObj, new object[1] { id });
					}
				}
				FieldInfo recsField = rp.GetField("_recs", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (recsField?.GetValue(null) is IDictionary recs && recs.Contains(id))
				{
					object rec = recs[id];
					if (rec != null)
					{
						rec.GetType().GetField("Entry", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(rec, false);
						MethodInfo nowMethod = rp.GetMethod("Now", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[1] { typeof(DataPlayer) }, null);
						if (nowMethod != null && nowMethod.Invoke(null, new object[1] { p }) is int curRole)
						{
							rec.GetType().GetField("Role", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(rec, curRole);
						}
					}
				}
				rp.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, true);
				FieldInfo memoField = rp.GetField("_memo", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				object memoObj = memoField?.GetValue(null);
				memoObj?.GetType().GetMethod("Remove", new System.Type[1] { typeof(System.IntPtr) })?.Invoke(memoObj, new object[1] { p.Pointer });
			}
			System.Type rs = T("RoleStars");
			rs?.GetMethod("Forget", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[1] { typeof(System.IntPtr) }, null)?.Invoke(null, new object[1] { p.Pointer });
		}
		catch
		{
		}
	}

	internal static void MarkSquadTableDirty()
	{
		if (!Installed || !_hooked)
		{
			return;
		}
		try
		{
			T("SquadTable")?.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, true);
		}
		catch
		{
		}
	}

	internal static string ActiveScreenLabel()
	{
		if (!Installed || !_hooked)
		{
			return null;
		}
		try
		{
			if (T("PreMatch")?.GetProperty("IsOpen", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is bool preOpen && preOpen)
			{
				return "перед матчем";
			}
			if (T("PostMatch")?.GetProperty("IsOpen", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is bool postOpen && postOpen)
			{
				return "после матча";
			}
			if (T("VetoPage")?.GetProperty("IsOpen", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is bool vetoOpen && vetoOpen)
			{
				return "на банах карт";
			}
		}
		catch
		{
		}
		return null;
	}

	private static void BeforeAiPass()
	{
		if (Session.Active && (FirewallPatches.SharedLogicNow || Driving) && Context.OnMainThread)
		{
			long sig = MarketStateSignature();
			if (sig == long.MinValue || sig != _lastAiPassSig)
			{
				ClearMemos();
				Set(FrameCacheFields);
				_lastAiPassSig = sig;
			}
		}
	}

	private static bool ShownPriceDuringSharedWork(DataPlayer player, ref int __result)
	{
		if (!Session.Active || (!FirewallPatches.SharedLogicNow && !Driving) || player == null)
		{
			return true;
		}
		string text = null;
		try
		{
			text = player.Id;
		}
		catch
		{
		}
		__result = ((text != null && _shownPrice.TryGetValue(text, out var value)) ? value : 0);
		ShownSkips++;
		return false;
	}

	private static void RememberShownPrice(DataPlayer player, int __result)
	{
		if (!Session.Active || player == null || FirewallPatches.SharedLogicNow || Driving)
		{
			return;
		}
		try
		{
			if (player.Id != null)
			{
				_shownPrice[player.Id] = __result;
			}
		}
		catch
		{
		}
	}

	private static void ScreenRefreshes(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		int num = 0;
		HarmonyMethod prefix = new HarmonyMethod(typeof(Iamgri), "ScreenAskIn");
		HarmonyMethod finalizer = new HarmonyMethod(typeof(Iamgri), "ScreenAskOut");
		System.Type[] types;
		try
		{
			types = typeof(Windows).Assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			types = ex.Types;
		}
		System.Type[] array = types;
		foreach (System.Type type in array)
		{
			if (type == null || type == typeof(Windows) || !typeof(Windows).IsAssignableFrom(type))
			{
				continue;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (!methodInfo.IsAbstract && !methodInfo.IsGenericMethodDefinition && !methodInfo.IsSpecialName && methodInfo.GetParameters().Length == 0 && RefreshName.IsMatch(methodInfo.Name))
				{
					try
					{
						harmony.Patch(methodInfo, prefix, null, null, finalizer, null);
						num++;
					}
					catch
					{
					}
				}
			}
		}
		if (num == 0)
		{
			missing.Add("the game's windows (refresh)");
			return;
		}
		MpLog.Event("iamgri", $"{num} window methods ask prices for the screen only");
	}

	internal static void ScreenAskEnter()
	{
		ScreenAskIn();
	}

	internal static void ScreenAskLeave()
	{
		ScreenAskOut(null);
	}

	private static void ScreenAskIn()
	{
		if (_screenAsk++ != 0 || !Session.Active || (!FirewallPatches.SharedLogicNow && !Driving) || !Context.OnMainThread)
		{
			return;
		}
		_memoSnapshot = SnapshotMemos();
		_stampSnapshot = new System.Collections.Generic.List<(FieldInfo, long)>();
		foreach (FieldInfo stampField in _stampFields)
		{
			try
			{
				_stampSnapshot.Add((stampField, (long)stampField.GetValue(null)));
			}
			catch (System.Exception ex)
			{
				Complain("screen stamp " + Name(stampField), ex.GetBaseException().Message);
			}
		}
	}

	private static System.Exception ScreenAskOut(System.Exception __exception)
	{
		if (--_screenAsk == 0 && _memoSnapshot != null)
		{
			RestoreMemos(_memoSnapshot);
			_memoSnapshot = null;
			foreach (var (fieldInfo, num) in _stampSnapshot ?? new System.Collections.Generic.List<(FieldInfo, long)>())
			{
				try
				{
					if ((long)fieldInfo.GetValue(null) != num)
					{
						fieldInfo.SetValue(null, num);
					}
				}
				catch (System.Exception ex)
				{
					Complain("screen stamp " + Name(fieldInfo), ex.GetBaseException().Message);
				}
			}
			_stampSnapshot = null;
		}
		return __exception;
	}

	private static System.Collections.Generic.List<(object, System.Collections.Generic.List<DictionaryEntry>)> SnapshotMemos()
	{
		System.Collections.Generic.List<(object, System.Collections.Generic.List<DictionaryEntry>)> list = new System.Collections.Generic.List<(object, System.Collections.Generic.List<DictionaryEntry>)>();
		foreach (var memoField in MemoFields)
		{
			FieldInfo item = memoField.Field;
			try
			{
				if (!(item.GetValue(null) is IDictionary dictionary))
				{
					continue;
				}
				System.Collections.Generic.List<DictionaryEntry> list2 = new System.Collections.Generic.List<DictionaryEntry>(dictionary.Count);
				lock (dictionary)
				{
					foreach (DictionaryEntry item2 in dictionary)
					{
						list2.Add(item2);
					}
				}
				list.Add((dictionary, list2));
			}
			catch (System.Exception ex)
			{
				Complain(Name(item), ex.GetBaseException().Message);
			}
		}
		return list;
	}

	private static void RestoreMemos(System.Collections.Generic.List<(object Table, System.Collections.Generic.List<DictionaryEntry> Entries)> snapshot)
	{
		foreach (var (obj, list) in snapshot)
		{
			try
			{
				IDictionary dictionary = (IDictionary)obj;
				lock (dictionary)
				{
					dictionary.Clear();
					foreach (DictionaryEntry item in list)
					{
						dictionary[item.Key] = item.Value;
					}
				}
			}
			catch (System.Exception ex)
			{
				Complain("memo put back", ex.GetBaseException().Message);
			}
		}
	}

	private static void BeforePriceMemory(DataPlayer __0, DataTeam __1, out PriceState __state)
	{
		__state = null;
		if (_screenAsk > 0 && Session.Active && __0 != null && __1 != null && _priceMem?.GetValue(null) is IDictionary dictionary)
		{
			string key = __0.Id + "|" + __1.Id;
			if (Tracing)
			{
				TracePutBack("screen", key);
			}
			__state = new PriceState
			{
				Key = key,
				Had = dictionary.Contains(key),
				Dirty = _priceDirty?.GetValue(null)
			};
			if (__state.Had)
			{
				__state.Value = dictionary[key];
			}
			return;
		}
		if (Tracing && Session.Active && FirewallPatches.SharedLogicNow && __0 != null && __1 != null)
		{
			MpLog.Event("iamgri-price", $"{__0.Id}|{__1.Id} as {Context.Current?.TeamId} <- {Callers()}");
		}
		if (Session.Active && !FirewallPatches.SharedLogicNow && __0 != null && __1 != null && _priceMem?.GetValue(null) is IDictionary dictionary2)
		{
			string key2 = __0.Id + "|" + __1.Id;
			if (Tracing)
			{
				TracePutBack("outside", key2);
			}
			__state = new PriceState
			{
				Key = key2,
				Had = dictionary2.Contains(key2),
				Dirty = _priceDirty?.GetValue(null)
			};
			if (__state.Had)
			{
				__state.Value = dictionary2[key2];
			}
		}
	}

	private static void AfterRoleAsk(DataPlayer p, int __result)
	{
		if (Tracing && Session.Active && p != null)
		{
			string text = (Driving ? "tick" : ((!FirewallPatches.SharedLogicNow) ? "outside" : ((_screenAsk > 0) ? "inside-screen" : "inside")));
			string id;
			try
			{
				id = p.Id;
			}
			catch
			{
				return;
			}
			if (_tracedRolesDay != MpLog.Day)
			{
				_tracedRolesDay = MpLog.Day;
				_tracedRoles.Clear();
			}
			if (_tracedRoles.Add(text + id + "=" + __result))
			{
				MpLog.Event("iamgri-role", $"{text} {id}={__result} as {Context.Current?.TeamId} <- {Callers()}");
			}
		}
	}

	private static void TracePutBack(string why, string key)
	{
		if (_tracedBackDay != MpLog.Day)
		{
			_tracedBackDay = MpLog.Day;
			_tracedBack.Clear();
		}
		if (_tracedBack.Add(why + key))
		{
			MpLog.Event("iamgri-price-back", $"{why} {key} as {Context.Current?.TeamId} <- {Callers()}");
		}
	}

	internal static string Callers()
	{
		try
		{
			StackFrame[] frames = new StackTrace(2, fNeedFileInfo: false).GetFrames();
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			int num = 0;
			while (frames != null && num < frames.Length && list.Count < 9)
			{
				MethodBase method = frames[num].GetMethod();
				if (!(method == null))
				{
					string text = (method.DeclaringType?.Name ?? "?") + "." + method.Name;
					if (text.Contains("DMD<") || text.StartsWith("?."))
					{
						text = ((method.Name.Length > 60) ? method.Name.Substring(0, 60) : method.Name);
					}
					list.Add(text);
				}
				num++;
			}
			return string.Join(" < ", list);
		}
		catch (System.Exception ex)
		{
			return ex.GetType().Name;
		}
	}

	private static System.Exception AfterPriceMemory(PriceState __state, System.Exception __exception)
	{
		if (__state == null)
		{
			return __exception;
		}
		try
		{
			if (_priceMem?.GetValue(null) is IDictionary dictionary)
			{
				if (__state.Had)
				{
					dictionary[__state.Key] = __state.Value;
				}
				else
				{
					dictionary.Remove(__state.Key);
				}
			}
			if (__state.Dirty != null)
			{
				_priceDirty?.SetValue(null, __state.Dirty);
			}
		}
		catch (System.Exception ex)
		{
			Complain("price memory", ex.GetBaseException().Message);
		}
		return __exception;
	}

	private static void AnchorAsMe(ref string me)
	{
		if (Session.Active)
		{
			me = Session.Anchor.TeamId;
		}
	}

	public static int StableHash(object o)
	{
		if (o is string text)
		{
			uint num = 2166136261u;
			string text2 = text;
			foreach (char c in text2)
			{
				num = (num ^ c) * 16777619;
			}
			return (int)num;
		}
		return o.GetHashCode();
	}

	private static void FindInvites(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("Invites");
		if (type == null)
		{
			missing.Add("Invites");
			return;
		}
		int num = 0;
		System.Collections.Generic.List<System.Type> list = new System.Collections.Generic.List<System.Type>();
		list.Add(type);
		list.AddRange(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic));
		foreach (System.Type item in list)
		{
			MethodInfo[] methods = item.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				try
				{
					if (methodInfo.IsAbstract || methodInfo.IsGenericMethodDefinition || methodInfo.GetMethodBody() == null)
					{
						continue;
					}
					bool flag = false;
					foreach (CodeInstruction originalInstruction in PatchProcessor.GetOriginalInstructions(methodInfo))
					{
						if (IsIdCompare(originalInstruction) != 0)
						{
							flag = true;
							break;
						}
					}
					if (flag)
					{
						harmony.Patch(methodInfo, null, null, new HarmonyMethod(typeof(Iamgri), "EveryHumanIsThePlayer"));
						num++;
					}
				}
				catch (System.Exception ex)
				{
					missing.Add($"Invites.{methodInfo.Name} ids ({ex.GetBaseException().Message})");
				}
			}
		}
		_invProcess = M("Invites.Process/1");
		_invDay = type.GetField("_day", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_invToday = M("HomeData.Today/0");
		if (_invProcess == null || _invDay == null || _invDay.FieldType != typeof(long) || _invToday == null)
		{
			missing.Add("Invites.Process/_day");
			_invProcess = null;
		}
		MethodInfo methodInfo2 = M("Invites.PullOutsAi/1");
		if (methodInfo2 == null)
		{
			missing.Add("Invites.PullOutsAi");
		}
		else
		{
			harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "NotOnInviteRerun"));
		}
		int num2 = 0;
		string[] array = new string[3] { "Invites.Answer/2", "Invites.SignUp/3", "Invites.PullOut/1" };
		foreach (string text in array)
		{
			if (ActionCapture.Watch(harmony, M(text), hostOrdered: true))
			{
				num2++;
			}
			else
			{
				missing.Add(text + " (action)");
			}
		}
		BindOfflineEvents(type, missing);
		MpLog.Event("iamgri", $"invitations: {num} methods ask about every human's club, {num2} answers watched as actions");
	}

	private static int IsIdCompare(CodeInstruction ins)
	{
		if (ins.opcode != OpCodes.Call || !(ins.operand is MethodInfo methodInfo) || methodInfo.DeclaringType != typeof(string))
		{
			return 0;
		}
		if (methodInfo.GetParameters().Length != 2)
		{
			return 0;
		}
		if (!(methodInfo.Name == "op_Equality"))
		{
			if (!(methodInfo.Name == "op_Inequality"))
			{
				return 0;
			}
			return -1;
		}
		return 1;
	}

	private static System.Collections.Generic.IEnumerable<CodeInstruction> EveryHumanIsThePlayer(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo same = AccessTools.Method(typeof(Iamgri), "SameClub");
		MethodInfo other = AccessTools.Method(typeof(Iamgri), "OtherClub");
		foreach (CodeInstruction instruction in instructions)
		{
			int num = IsIdCompare(instruction);
			if (num == 0)
			{
				yield return instruction;
				continue;
			}
			CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, (num > 0) ? same : other);
			codeInstruction.labels.AddRange(instruction.labels);
			codeInstruction.blocks.AddRange(instruction.blocks);
			yield return codeInstruction;
		}
	}

	public static bool SameClub(string a, string b)
	{
		if (string.Equals(a, b))
		{
			return true;
		}
		if (a == null || b == null || !Session.Active || (Session.Humans.Count < 2 && !AbsentClubs.Any))
		{
			return false;
		}
		if (!Driving && !FirewallPatches.SharedLogicNow)
		{
			return false;
		}
		string text = (Context.Current ?? Session.Anchor)?.TeamId;
		if (text == null)
		{
			return false;
		}
		if (a == text)
		{
			return HumanClub(b);
		}
		if (b == text)
		{
			return HumanClub(a);
		}
		return false;
	}

	public static bool OtherClub(string a, string b)
	{
		return !SameClub(a, b);
	}

	private static bool HumanClub(string id)
	{
		foreach (Human human in Session.Humans)
		{
			if (human.TeamId == id)
			{
				return true;
			}
		}
		return AbsentClubs.IsMain(id);
	}

	private static bool NotOnInviteRerun()
	{
		return !_invRerun;
	}

	private static void InvitesForTheOthers()
	{
		if (_invProcess == null || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		try
		{
			long num = (long)_invDay.GetValue(null);
			if (num == -1 || num == _invSeen)
			{
				return;
			}
			_invSeen = num;
			System.DateTime date = ((System.DateTime)_invToday.Invoke(null, null)).Date;
			foreach (Human human in Session.Humans)
			{
				if (human.IsAnchor)
				{
					continue;
				}
				_invRerun = true;
				try
				{
					using (Context.Enter(human))
					{
						_invProcess.Invoke(null, new object[1] { date });
					}
				}
				finally
				{
					_invRerun = false;
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("invitations for the other players", ex.GetBaseException().Message);
		}
	}

	private static void FindWhatIfs(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		WhatIfTable.Clear();
		(string, string)[] screenWhatIfs = ScreenWhatIfs;
		for (int i = 0; i < screenWhatIfs.Length; i++)
		{
			(string, string) tuple = screenWhatIfs[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			MethodInfo methodInfo = M(item);
			int num = item2.IndexOf('.');
			FieldInfo fieldInfo = T(item2.Substring(0, num))?.GetField(item2.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo == null || fieldInfo == null)
			{
				missing.Add(item + "/" + item2);
				continue;
			}
			try
			{
				WhatIfTable[methodInfo] = fieldInfo;
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeWhatIf"), null, null, new HarmonyMethod(typeof(Iamgri), "AfterWhatIf"), null);
			}
			catch (System.Exception ex)
			{
				missing.Add(item + " (" + ex.GetBaseException().Message + ")");
			}
		}
	}

	private static void BeforeWhatIf(MethodBase __originalMethod, out TableState __state)
	{
		__state = null;
		if (!Session.Active || Driving || FirewallPatches.SharedLogicNow || !WhatIfTable.TryGetValue(__originalMethod, out var value) || !(value.GetValue(null) is IDictionary dictionary))
		{
			return;
		}
		System.Collections.Generic.List<DictionaryEntry> list = new System.Collections.Generic.List<DictionaryEntry>(dictionary.Count);
		lock (dictionary)
		{
			foreach (DictionaryEntry item in dictionary)
			{
				list.Add(item);
			}
		}
		__state = new TableState
		{
			Table = dictionary,
			Entries = list
		};
	}

	private static System.Exception AfterWhatIf(TableState __state, System.Exception __exception)
	{
		if (__state == null)
		{
			return __exception;
		}
		try
		{
			lock (__state.Table)
			{
				__state.Table.Clear();
				foreach (DictionaryEntry entry in __state.Entries)
				{
					__state.Table[entry.Key] = entry.Value;
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("what-if table", ex.GetBaseException().Message);
		}
		return __exception;
	}

	internal static void EnsureMenuEntry()
	{
		try
		{
			System.Type type = T("MainMenuPage");
			if (!(type?.GetField("_items", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is IList { Count: not 0 } list))
			{
				return;
			}
			System.Type nestedType = type.GetNestedType("Item", BindingFlags.Public | BindingFlags.NonPublic);
			if (nestedType == null)
			{
				return;
			}
			FieldInfo field = nestedType.GetField("Btn");
			object obj = null;
			foreach (object item in list)
			{
				string text = field.GetValue(item) as string;
				if (text == "Multiplayer")
				{
					if (_menuText != null && _loadText != null && _menuText.fontSize != _loadText.fontSize)
					{
						_menuText.fontSize = _loadText.fontSize;
					}
					return;
				}
				if (text == "Load")
				{
					obj = item;
				}
			}
			if (obj == null || !(nestedType.GetField("Go").GetValue(obj) is GameObject gameObject) || gameObject == null)
			{
				return;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, gameObject.transform.parent);
			gameObject2.name = "I_Multiplayer";
			gameObject2.transform.SetSiblingIndex(gameObject.transform.GetSiblingIndex() + 1);
			object obj2 = System.Activator.CreateInstance(nestedType, nonPublic: true);
			field.SetValue(obj2, "Multiplayer");
			nestedType.GetField("Big").SetValue(obj2, false);
			FieldInfo field2 = nestedType.GetField("Page");
			field2.SetValue(obj2, System.Enum.Parse(field2.FieldType, "None"));
			nestedType.GetField("Go").SetValue(obj2, gameObject2);
			TMP_Text tMP_Text = gameObject2.transform.Find("T")?.GetComponent<TMP_Text>();
			_loadText = nestedType.GetField("Text").GetValue(obj) as TMP_Text;
			if (tMP_Text != null)
			{
				tMP_Text.text = "Мультиплеер";
				if (_loadText != null)
				{
					tMP_Text.fontSize = _loadText.fontSize;
				}
			}
			_menuText = tMP_Text;
			nestedType.GetField("Text").SetValue(obj2, tMP_Text);
			RawImage rawImage = gameObject2.transform.Find("Icon")?.GetComponent<RawImage>();
			Texture2D texture2D = type.GetMethod("MenuPic", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[1] { "person" }) as Texture2D;
			if (rawImage != null && texture2D != null)
			{
				rawImage.texture = texture2D;
			}
			nestedType.GetField("Icon").SetValue(obj2, rawImage);
			RawImage rawImage2 = gameObject2.transform.Find("Glow")?.GetComponent<RawImage>();
			nestedType.GetField("Glow").SetValue(obj2, rawImage2);
			nestedType.GetField("Active").SetValue(obj2, gameObject2.transform.Find("Active")?.GetComponent<RawImage>());
			try
			{
				if (type.GetField("_exact", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is System.Collections.Generic.HashSet<int> exactSet)
				{
					T("Look")?.GetMethod("ExactSizes", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[2] { gameObject2, exactSet });
				}
			}
			catch
			{
			}
			Button component = gameObject2.GetComponent<Button>();
			System.Type type2 = T("UiClicks");
			if (component == null || type2 == null)
			{
				UnityEngine.Object.Destroy(gameObject2);
				return;
			}
			type2.GetMethod("OnClick", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[2]
			{
				component,
				new System.Action(MenuEntryClicked)
			});
			type2.GetMethod("OnHover", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[2]
			{
				component,
				new System.Action<bool>(MenuEntryHover)
			});
			if (type.GetField("_clickables", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is System.Collections.Generic.List<System.IntPtr> list2)
			{
				list2.Add(component.Pointer);
			}
			list.Insert(list.IndexOf(obj) + 1, obj2);
			_menuItem = obj2;
			type.GetField("_dirtyColumn", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, true);
			MpLog.Info("Added the Multiplayer entry to iamgri's main menu.");
		}
		catch (System.Exception ex)
		{
			Complain("main menu entry", ex.GetBaseException().Message);
		}
	}

	internal static bool TestClickMenuEntry()
	{
		if (_menuItem == null || !Installed)
		{
			return false;
		}
		MenuEntryClicked();
		return true;
	}

	private static void MenuEntryClicked()
	{
		try
		{
			MethodInfo methodInfo = T("MainMenuPage")?.GetMethod("ClickItem", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo != null && _menuItem != null)
			{
				methodInfo.Invoke(null, new object[1] { _menuItem });
			}
			else
			{
				MultiplayerMenu.OpenView("home");
			}
		}
		catch (System.Exception ex)
		{
			Complain("main menu entry", ex.GetBaseException().Message);
		}
	}

	private static void MenuEntryHover(bool on)
	{
		try
		{
			if (_menuItem != null)
			{
				System.Type type = T("MainMenuPage");
				_menuItem.GetType().GetField("Hover").SetValue(_menuItem, on);
				type?.GetMethod("ItemLook", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[1] { _menuItem });
			}
		}
		catch
		{
		}
	}

	private static void FindExtrasOff(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		int num = 0;
		bool flag = BudgetPerPlayer && FindBudget(harmony, missing);
		string[] offInSharedCareer = OffInSharedCareer;
		foreach (string text in offInSharedCareer)
		{
			if (flag && text.StartsWith("BudgetAuto.", System.StringComparison.Ordinal))
			{
				continue;
			}
			MethodInfo methodInfo = M(text);
			if (methodInfo == null || methodInfo.ReturnType != typeof(void))
			{
				missing.Add(text);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "ExtraOff"));
				num++;
			}
			catch (System.Exception ex)
			{
				missing.Add(text + " (" + ex.GetBaseException().Message + ")");
			}
		}
		offInSharedCareer = PassThroughInSharedCareer;
		foreach (string text2 in offInSharedCareer)
		{
			MethodInfo methodInfo2 = M(text2);
			if (methodInfo2 == null || methodInfo2.ReturnType != typeof(bool))
			{
				missing.Add(text2);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "GameRunsInSharedCareer"));
				num++;
			}
			catch (System.Exception ex2)
			{
				missing.Add(text2 + " (" + ex2.GetBaseException().Message + ")");
			}
		}
		_passiveFlag = T("BudgetAuto")?.GetField("_passive", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (!flag)
		{
			if (_passiveFlag == null || _passiveFlag.FieldType != typeof(bool))
			{
				missing.Add("BudgetAuto._passive");
			}
			else if (!FirstGamePatch("SponsorsEventEngine.SendPassiveIncome"))
			{
				num++;
			}
			else
			{
				try
				{
					harmony.Patch(AccessTools.Method(typeof(SponsorsEventEngine), "SendPassiveIncome"), new HarmonyMethod(typeof(Iamgri), "SponsorMailKept")
					{
						priority = 0
					});
					num++;
				}
				catch (System.Exception ex3)
				{
					missing.Add("SponsorsEventEngine.SendPassiveIncome (" + ex3.GetBaseException().Message + ")");
				}
			}
		}
		MpLog.Event("iamgri", $"{num} personal extras off in a shared career until every player has them");
	}

	private static bool ExtraOff()
	{
		return !Shared;
	}

	private static void FindPerHumanChecks(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_perHumanCheck.Clear();
		_perHumanSeen.Clear();
		string[] perHumanChecks = PerHumanChecks;
		foreach (string text in perHumanChecks)
		{
			FieldInfo fieldInfo = T(text)?.GetField("_day", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo methodInfo = M(text + ".Check/2");
			if (fieldInfo == null || fieldInfo.FieldType != typeof(System.DateTime) || methodInfo == null)
			{
				missing.Add(text + " (per player): kept off");
				MethodInfo methodInfo2 = M(text + ".Tick/0");
				if (methodInfo2 != null)
				{
					harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "ExtraOff"));
				}
			}
			else
			{
				_perHumanCheck[text + ".Tick"] = (fieldInfo, methodInfo);
			}
		}
	}

	private static void ChecksForTheOthers(string tickName)
	{
		if (!_perHumanCheck.TryGetValue(tickName, out (FieldInfo, MethodInfo) value) || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		try
		{
			System.DateTime dateTime = (System.DateTime)value.Item1.GetValue(null);
			if (dateTime == default(System.DateTime) || (_perHumanSeen.TryGetValue(tickName, out var value2) && value2 == dateTime))
			{
				return;
			}
			_perHumanSeen[tickName] = dateTime;
			Human human = Context.Current ?? Session.Anchor;
			foreach (Human human2 in Session.Humans)
			{
				if (human2 == human)
				{
					continue;
				}
				using (Context.Enter(human2))
				{
					DataTeam dataTeam = GlobalValues.DataTeam;
					if (dataTeam != null)
					{
						value.Item2.Invoke(null, new object[2] { dataTeam, dateTime });
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain(tickName + " for the other players", ex.GetBaseException().Message);
		}
	}

	private static void FindUserBids(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_userBidsWeekly = M("UserBids.Weekly/1");
		System.Type type = T("UserBids");
		_ubMonth = type?.GetField("_month", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ubSent = type?.GetField("_sent", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo methodInfo = M("UserBids.SaveCount/0");
		if (_userBidsWeekly == null || methodInfo == null || _ubMonth?.FieldType != typeof(int) || _ubSent?.FieldType != typeof(int) || StateDir() == null)
		{
			missing.Add("UserBids (per player): kept off");
			if (_userBidsWeekly != null)
			{
				harmony.Patch(_userBidsWeekly, new HarmonyMethod(typeof(Iamgri), "ExtraOff"));
			}
			_userBidsWeekly = null;
		}
		else
		{
			harmony.Patch(_userBidsWeekly, null, new HarmonyMethod(typeof(Iamgri), "AfterUserBids"));
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "AnchorCountOnly"));
		}
	}

	private static bool AnchorCountOnly()
	{
		return !_bidsForOthers;
	}

	private static string StateDir()
	{
		try
		{
			System.Type type = T("Diag");
			return (type?.GetProperty("StateDir", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as string) ?? (type?.GetField("StateDir", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as string);
		}
		catch
		{
			return null;
		}
	}

	private static string BidCountsPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("userbids-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".txt"));
	}

	private static void AfterUserBids(System.DateTime __0)
	{
		if (_bidsForOthers || _userBidsWeekly == null || !Session.Active || Session.Humans.Count < 2 || (!Driving && !FirewallPatches.SharedLogicNow))
		{
			return;
		}
		string text = BidCountsPath();
		if (text == null)
		{
			return;
		}
		System.Collections.Generic.SortedDictionary<string, (int, int)> sortedDictionary = new System.Collections.Generic.SortedDictionary<string, (int, int)>(System.StringComparer.Ordinal);
		try
		{
			if (File.Exists(text))
			{
				string[] array = File.ReadAllLines(text);
				for (int i = 0; i < array.Length; i++)
				{
					string[] array2 = array[i].Split('\t');
					if (array2.Length == 3 && int.TryParse(array2[1], out var result) && int.TryParse(array2[2], out var result2))
					{
						sortedDictionary[array2[0]] = (result, result2);
					}
				}
			}
		}
		catch
		{
		}
		int num = (int)_ubMonth.GetValue(null);
		int num2 = (int)_ubSent.GetValue(null);
		bool active = HumanClubsAside.Active;
		Human human = Context.Current ?? Session.Anchor;
		_bidsForOthers = true;
		try
		{
			foreach (Human human2 in Session.Humans)
			{
				if (human2 != human && !string.IsNullOrEmpty(human2.TeamId))
				{
					(int, int) value;
					(int, int) tuple = (sortedDictionary.TryGetValue(human2.TeamId, out value) ? value : (-1, 0));
					_ubMonth.SetValue(null, tuple.Item1);
					_ubSent.SetValue(null, tuple.Item2);
					HumanClubsAside.Keep(human2);
					using (Context.Enter(human2))
					{
						_userBidsWeekly.Invoke(null, new object[1] { __0 });
					}
					sortedDictionary[human2.TeamId] = ((int)_ubMonth.GetValue(null), (int)_ubSent.GetValue(null));
				}
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (System.Collections.Generic.KeyValuePair<string, (int, int)> item in sortedDictionary)
			{
				list.Add($"{item.Key}\t{item.Value.Item1}\t{item.Value.Item2}");
			}
			File.WriteAllLines(text, list);
		}
		catch (System.Exception ex)
		{
			Complain("AI bids for the other players", ex.GetBaseException().Message);
		}
		finally
		{
			_ubMonth.SetValue(null, num);
			_ubSent.SetValue(null, num2);
			HumanClubsAside.Keep(null);
			if (!active)
			{
				HumanClubsAside.Set(aside: false);
			}
			_bidsForOthers = false;
		}
	}

	private static void SponsorMailKept()
	{
		if (Shared)
		{
			try
			{
				_passiveFlag?.SetValue(null, false);
			}
			catch
			{
			}
		}
	}

	private static bool GameRunsInSharedCareer(ref bool __result)
	{
		if (!Shared)
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static void FindMajorSplits(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("Invites.MajorQuotas/2");
		MethodInfo methodInfo2 = M("Invites.KeepSplit/5");
		MethodInfo methodInfo3 = M("Invites.WriteSplits/0");
		_splitsMemo = T("Invites")?.GetField("_splits", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (methodInfo == null || methodInfo2 == null || methodInfo3 == null || _splitsMemo == null)
		{
			missing.Add("Invites.MajorQuotas/KeepSplit/WriteSplits/_splits");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "SplitAskIn"), null, null, new HarmonyMethod(typeof(Iamgri), "SplitAskOut"), null);
			harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "NotKeptForAPage"));
			harmony.Patch(methodInfo3, new HarmonyMethod(typeof(Iamgri), "NotKeptForAPage"));
		}
		catch (System.Exception ex)
		{
			missing.Add("Invites Major split (" + ex.GetBaseException().Message + ")");
			return;
		}
		string[] array = new string[2] { "HomePage.FillRanking/0", "HomePage.MyStage/0" };
		foreach (string text in array)
		{
			MethodInfo methodInfo4 = M(text);
			if (methodInfo4 == null)
			{
				missing.Add(text);
				continue;
			}
			try
			{
				harmony.Patch(methodInfo4, new HarmonyMethod(typeof(Iamgri), "ScreenAskIn"), null, null, new HarmonyMethod(typeof(Iamgri), "ScreenAskOut"), null);
			}
			catch (System.Exception ex2)
			{
				missing.Add(text + " (" + ex2.GetBaseException().Message + ")");
			}
		}
	}

	private static void SplitAskIn(out bool __state)
	{
		__state = Session.Active && (_screenAsk > 0 || (!FirewallPatches.SharedLogicNow && !Driving));
		if (__state)
		{
			_splitScreen++;
		}
	}

	private static System.Exception SplitAskOut(bool __state, System.Exception __exception)
	{
		if (!__state)
		{
			return __exception;
		}
		if (--_splitScreen == 0)
		{
			try
			{
				_splitsMemo?.SetValue(null, null);
			}
			catch
			{
			}
		}
		return __exception;
	}

	private static bool NotKeptForAPage()
	{
		if (_splitScreen <= 0)
		{
			return true;
		}
		SplitSkips++;
		return false;
	}

	private static void FindButtons(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		int num = 0;
		string[] buttonActions = ButtonActions;
		foreach (string text in buttonActions)
		{
			if (ActionCapture.Watch(harmony, M(text), hostOrdered: true))
			{
				num++;
			}
			else
			{
				missing.Add(text + " (button)");
			}
		}
		NotSharedYetOf.Clear();
		(string, string)[] notSharedYet = NotSharedYet;
		for (int j = 0; j < notSharedYet.Length; j++)
		{
			var (text2, value) = notSharedYet[j];
			if (text2 == "CoreBuyout.OpenFor/2" && CoreBuyForEveryone)
			{
				continue;
			}
			MethodInfo methodInfo = M(text2);
			if (methodInfo == null)
			{
				missing.Add(text2 + " (switch-off)");
				continue;
			}
			try
			{
				NotSharedYetOf[methodInfo] = value;
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "NotInASharedCareerYet"));
			}
			catch (System.Exception ex)
			{
				missing.Add(text2 + " (" + ex.GetBaseException().Message + ")");
			}
		}
		_setPending = M("ContractTerms.SetPending/3");
		if (_setPending == null)
		{
			missing.Add("ContractTerms.SetPending");
		}
		else
		{
			harmony.Patch(_setPending, new HarmonyMethod(typeof(Iamgri), "BeforeSetPending"));
			if (ActionCapture.Watch(harmony, AccessTools.Method(typeof(Iamgri), "OfferTerms"), hostOrdered: true))
			{
				num++;
			}
		}
		MpLog.Event("iamgri", $"buttons: {num} of the mod's own actions watched, {NotSharedYetOf.Count} switched off in a shared career");
	}

	private static bool NotInASharedCareerYet(MethodBase __originalMethod)
	{
		if (!Session.Active)
		{
			return true;
		}
		NotSharedYetOf.TryGetValue(__originalMethod, out var value);
		MpGame.Notice((value ?? "That") + " isn't available in a shared career yet.");
		MpLog.Event("iamgri", "not in a shared career yet: " + __originalMethod.DeclaringType?.Name + "." + __originalMethod.Name);
		return false;
	}

	private static bool BeforeSetPending(string __0, object __1, int __2)
	{
		if (!Session.Active || _settingPending || FirewallPatches.SharedLogicNow)
		{
			return true;
		}
		try
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			if (__1 is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					System.Type type = item.GetType();
					object value = type.GetField("Item1")?.GetValue(item);
					object value2 = type.GetField("Item2")?.GetValue(item);
					list.Add(System.Convert.ToInt32(value) + ":" + System.Convert.ToInt32(value2));
				}
			}
			OfferTerms(__0, string.Join(";", list), __2);
			return false;
		}
		catch (System.Exception ex)
		{
			Complain("offer terms", ex.GetBaseException().Message);
			return true;
		}
	}

	private static void FindPermaTakeOff(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("TrainingPage.Perma/2");
		if (methodInfo == null)
		{
			missing.Add("TrainingPage.Perma (map-pool take-off)");
			return;
		}
		_tpDirty = T("TrainingPage")?.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (!_permaWatched)
		{
			if (!ActionCapture.Watch(harmony, AccessTools.Method(typeof(Iamgri), "PermaTakeOff")))
			{
				missing.Add("Iamgri.PermaTakeOff (map-pool take-off)");
				return;
			}
			_permaWatched = true;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforePerma"));
		}
		catch (System.Exception ex)
		{
			missing.Add("TrainingPage.Perma (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void FindVrsCorePage(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("Cstv.Show/0");
		MethodInfo methodInfo2 = M("Cstv.Item/0");
		MethodInfo methodInfo3 = M("Cstv.Paint/0");
		System.Type type = T("Cstv");
		_cstvItem = type?.GetField("_item", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cstvHl = type?.GetField("_hl", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cstvHlCol = type?.GetField("_hlCol", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cstvHlNow = type?.GetField("_hlNow", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (methodInfo == null)
		{
			missing.Add("Cstv.Show (VRS core page)");
			return;
		}
		try
		{
			VrsCorePage.Patch(harmony);
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeCstvShow"));
			if (methodInfo2 == null || _cstvItem == null)
			{
				missing.Add("Cstv.Item / Cstv._item (the VRS core label)");
			}
			else
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), "AfterCstvItem"));
			}
			if (methodInfo3 == null || _cstvHl == null || _cstvHlCol == null)
			{
				missing.Add("Cstv.Paint (the VRS core highlight)");
			}
			else
			{
				harmony.Patch(methodInfo3, null, new HarmonyMethod(typeof(Iamgri), "AfterCstvPaint"));
			}
		}
		catch (System.Exception ex)
		{
			missing.Add("Cstv (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void FindPreMatchButtons(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("PreMatch");
		MethodInfo methodInfo = M("PreMatch.ReadGame/0");
		MethodInfo methodInfo2 = M("PreMatch.Layout/2");
		_pmCanPlay = type?.GetField("_canPlay", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_pmQuick = type?.GetField("_quick", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_pmPlay = type?.GetField("_play", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_pmCanQuick = type?.GetField("_canQuick", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_btnGo = T("GearKit")?.GetNestedType("Btn", BindingFlags.Public | BindingFlags.NonPublic)?.GetField("Go");
		_placeButton = T("GearKit")?.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo x) => x.Name == "PlaceButton" && x.GetParameters().Length == 5);
		if (methodInfo == null || _pmCanPlay == null)
		{
			missing.Add("PreMatch.ReadGame / _canPlay (one match button)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "AfterPreMatchRead"));
			if (methodInfo2 != null && _pmQuick != null && _placeButton != null)
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), "AfterPreMatchLayout"));
			}
			else
			{
				missing.Add("PreMatch.Layout / GearKit.PlaceButton (the quick match button's place)");
			}
		}
		catch (System.Exception ex)
		{
			missing.Add("PreMatch buttons (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void FindSidebarLight(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("Sidebar");
		System.Type type2 = type?.GetNestedType("Item", BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo methodInfo = M("Sidebar.Paint/0");
		_sbItems = type?.GetField("_items", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_sbKey = type2?.GetField("Key");
		_sbOn = type2?.GetField("On");
		_sbLabel = type2?.GetField("Label");
		_sbPaintItem = ((type2 == null) ? null : type?.GetMethod("Paint", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[1] { type2 }, null));
		if (methodInfo == null || _sbItems == null || _sbKey == null || _sbOn == null || _sbPaintItem == null)
		{
			missing.Add("Sidebar.Paint / its items (the Player area and VRS core highlight)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "AfterSidebarPaint"));
		}
		catch (System.Exception ex)
		{
			missing.Add("Sidebar.Paint (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void FindSettingsExit(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("SettingsScreen");
		MethodInfo methodInfo = M("SettingsScreen.ExitToMenu/0");
		MethodInfo methodInfo2 = M("SettingsScreen.Build/0");
		_setExit = type?.GetField("_exit", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_setRoot = type?.GetField("_root", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_btnLabel = T("GearKit")?.GetNestedType("Btn", BindingFlags.Public | BindingFlags.NonPublic)?.GetField("Label");
		if (methodInfo == null)
		{
			missing.Add("SettingsScreen.ExitToMenu (save and close)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeSettingsExit"));
			if (methodInfo2 != null && _setExit != null && _setRoot != null && _btnLabel != null)
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), "AfterSettingsBuild"));
			}
			else
			{
				missing.Add("SettingsScreen.Build / _exit / GearKit.Btn.Label (the save-and-close label)");
			}
		}
		catch (System.Exception ex)
		{
			missing.Add("SettingsScreen exit (" + ex.GetBaseException().Message + ")");
		}
	}

	private static bool BeforeSettingsExit()
	{
		if (!Session.Active)
		{
			return true;
		}
		MpLog.Event("scene-blocked", "iamgri SettingsScreen.ExitToMenu");
		SaveAndClose.Ask();
		return false;
	}

	private static void AfterSettingsBuild()
	{
		if (!Session.Active)
		{
			return;
		}
		try
		{
			object value = _setExit.GetValue(null);
			if (value != null && _btnLabel.GetValue(value) is TMP_Text tMP_Text)
			{
				tMP_Text.text = "Save and close game";
			}
			Transform transform = (_setRoot.GetValue(null) as GameObject)?.transform.Find("Block/Note");
			TMP_Text tMP_Text2 = ((transform == null) ? null : transform.GetComponentInChildren<TMP_Text>(includeInactive: true));
			if (tMP_Text2 != null)
			{
				tMP_Text2.text = "Saves the shared career as it is now, tells the others, then closes the game.";
			}
		}
		catch (System.Exception ex)
		{
			Complain("the settings screen's exit label", ex.GetBaseException().Message);
		}
	}

	internal static void ForgetStars()
	{
		try
		{
			if (!_starsLooked)
			{
				_starsLooked = true;
				_starsCache = T("PlayerModel")?.GetField("_cache", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (_starsCache == null && Installed)
				{
					MpLog.Warn("Host panel: iamgri's PlayerModel._cache not found; edited stars show from the next day.");
				}
			}
			if (_starsCache?.GetValue(null) is IDictionary dictionary)
			{
				dictionary.Clear();
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Host panel: forgetting iamgri's stars", ex);
		}
	}

	private static void FindLoanOffer(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("ContractReminders");
		MethodInfo methodInfo = M("ContractReminders.Offer/1");
		_crRead = M("ContractReminders.Read/1");
		_crAnswer = M("ContractReminders.Answer/3");
		System.Type? obj = type?.GetNestedType("Note", BindingFlags.Public | BindingFlags.NonPublic);
		_noteLoan = obj?.GetField("Loan");
		_noteUser = obj?.GetField("User");
		if (methodInfo == null || _crRead == null || _crAnswer == null || _noteLoan == null || _noteUser == null)
		{
			missing.Add("ContractReminders.Offer / Read / Answer (the loan mail's Offer button)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeReminderOffer")
			{
				priority = 0
			});
		}
		catch (System.Exception ex)
		{
			missing.Add("ContractReminders.Offer (" + ex.GetBaseException().Message + ")");
		}
	}

	private static bool BeforeReminderOffer(DataEmail __0, bool __runOriginal)
	{
		if (!__runOriginal)
		{
			return false;
		}
		if (!Session.Active || __0 == null)
		{
			return true;
		}
		try
		{
			object obj = _crRead.Invoke(null, new object[1] { __0 });
			DataUser dataUser = ((obj == null) ? null : (_noteUser.GetValue(obj) as DataUser));
			if (dataUser == null)
			{
				return true;
			}
			MemberContract contract = dataUser.Contract;
			object value = _noteLoan.GetValue(obj);
			bool flag = default(bool);
			int num;
			if (value is bool)
			{
				flag = (bool)value;
				num = 1;
			}
			else
			{
				num = 0;
			}
			int num2 = num & (flag ? 1 : 0);
			bool flag2 = contract != null && contract.TypeContract == TypeContract.LOAN && !string.IsNullOrEmpty(contract.LoanParentTeamId) && contract.LoanParentTeamId != dataUser.TeamId && Session.OwnerOfTeam(dataUser.TeamId) == Context.Current;
			if (num2 == 0 && !flag2)
			{
				return true;
			}
			_crAnswer.Invoke(null, new object[3] { __0, obj, "o" });
			string teamId = dataUser.TeamId;
			bool value2 = false;
			try
			{
				value2 = LoanEngine.ProcessLoanReturn(dataUser);
			}
			catch (System.Exception ex)
			{
				MpLog.Error("Loan mail: ending " + dataUser.Nick + "'s loan", ex);
			}
			string teamId2 = dataUser.TeamId;
			bool flag3 = !string.IsNullOrEmpty(teamId2) && teamId2 != teamId;
			MpLog.Event("loan-offer", $"{Context.Current?.TeamId}: {dataUser.Nick} ({dataUser.Id}) loan ended early, {teamId} -> {(string.IsNullOrEmpty(teamId2) ? "free agent" : teamId2)} (the game's return said {value2}){(flag3 ? "; bid window opened" : "")}");
			if (flag3)
			{
				PopupCreator.Instance?.ShowTransferOffer(dataUser);
			}
			else if (Context.Current == Session.Local)
			{
				MpGame.Notice(string.IsNullOrEmpty(teamId2) ? (dataUser.Nick + "'s loan is over and he's a free agent now: offer him a contract from his page.") : ("The game didn't send " + dataUser.Nick + " back to his club, so there's nothing to bid for yet."));
			}
			return false;
		}
		catch (System.Exception ex2)
		{
			Complain("loan mail offer", ex2.GetBaseException().Message);
			return true;
		}
	}

	private static void FindVrsAdjust(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("Vrs");
		MethodInfo methodInfo = M("Vrs.Compute/10");
		MethodInfo methodInfo2 = M("Vrs.OursBack/0");
		_vrsPoints = type?.GetField("_points", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_vrsComputed = type?.GetField("_computed", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_vrsPointsValue = type?.GetNestedType("PointsWhy", BindingFlags.Public | BindingFlags.NonPublic)?.GetField("Points");
		if (methodInfo == null || methodInfo2 == null || _vrsPoints == null || _vrsComputed == null || _vrsPointsValue == null)
		{
			missing.Add("Vrs.Compute / Vrs.OursBack / Vrs._points (the host panel's VRS point edits last only until iamgri's next update)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "AfterVrsCompute"));
			harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), "AfterVrsOursBack"));
		}
		catch (System.Exception ex)
		{
			missing.Add("Vrs points (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void AfterVrsCompute(object[] __args)
	{
		if (__args != null && __args.Length >= 10 && __args[4] == null && __args[5] == null && __args[6] == null && __args[7] == null && __args[9] == null)
		{
			AfterVrsPoints();
		}
	}

	private static void AfterVrsOursBack()
	{
		AfterVrsPoints();
	}

	private static void AfterVrsPoints()
	{
		if (!Session.Active || HostEdits.Adjust.Count == 0)
		{
			return;
		}
		try
		{
			object value = _vrsComputed.GetValue(null);
			if (!(value is bool) || !(bool)value)
			{
				return;
			}
			value = _vrsPoints.GetValue(null);
			IDictionary points = value as IDictionary;
			if (points == null)
			{
				return;
			}
			HostEdits.Reapply(delegate(string team)
			{
				if (!points.Contains(team))
				{
					return (double?)null;
				}
				object value2 = _vrsPointsValue.GetValue(points[team]);
				return (!(value2 is double)) ? ((double?)null) : new double?((double)value2);
			});
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Host panel: VRS adjustments", ex);
		}
	}

	private static void AfterSidebarPaint()
	{
		if (!Session.Active)
		{
			return;
		}
		string text = (PlayerAreaPage.IsOpen ? "tactic" : (VrsCorePage.IsOpen ? "EMCstv" : null));
		if (text == null)
		{
			return;
		}
		try
		{
			if (!(_sbItems.GetValue(null) is IList list))
			{
				return;
			}
			foreach (object item in list)
			{
				if (item == null)
				{
					continue;
				}
				bool flag = _sbKey.GetValue(item) as string == text;
				if (_sbOn.GetValue(item) is bool flag2 && flag2 != flag)
				{
					_sbOn.SetValue(item, flag);
					if (_sbLabel?.GetValue(item) is TMP_Text tMP_Text)
					{
						tMP_Text.fontStyle = (flag ? FontStyles.Bold : FontStyles.Normal);
					}
					_sbPaintItem.Invoke(null, new object[1] { item });
				}
			}
		}
		catch
		{
		}
	}

	private static void AfterPreMatchRead()
	{
		if (!Session.Active)
		{
			return;
		}
		try
		{
			object obj = _pmCanQuick?.GetValue(null);
			bool flag = default(bool);
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (num == 0 || flag)
			{
				_pmCanPlay.SetValue(null, false);
				HidePlayButton();
			}
		}
		catch
		{
		}
	}

	private static void HidePlayButton()
	{
		object obj = _pmCanPlay?.GetValue(null);
		bool flag = default(bool);
		int num;
		if (obj is bool)
		{
			flag = (bool)obj;
			num = 1;
		}
		else
		{
			num = 0;
		}
		if (((uint)num & (flag ? 1u : 0u)) == 0)
		{
			object obj2 = _pmPlay?.GetValue(null);
			if (obj2 != null && _btnGo?.GetValue(obj2) is GameObject { activeSelf: not false } gameObject)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	private static void AfterPreMatchLayout()
	{
		if (!Session.Active)
		{
			return;
		}
		try
		{
			object value = _pmQuick.GetValue(null);
			if (value != null)
			{
				_placeButton.Invoke(null, new object[5] { value, 40f, 106f, 300f, 52f });
			}
			HidePlayButton();
		}
		catch
		{
		}
	}

	private static void AfterCstvPaint()
	{
		if (!VrsCorePage.IsOpen)
		{
			return;
		}
		try
		{
			if (_cstvHl.GetValue(null) is Image hl && _cstvHlCol.GetValue(null) is uint colour)
			{
				VrsCorePage.Highlight(hl, colour, _cstvHlNow);
			}
		}
		catch
		{
		}
	}

	private static bool BeforeCstvShow()
	{
		if (!Session.Active)
		{
			return true;
		}
		VrsCorePage.Open();
		return false;
	}

	private static void AfterCstvItem()
	{
		try
		{
			VrsCorePage.Item(_cstvItem?.GetValue(null) as GameObject);
		}
		catch
		{
		}
	}

	private static bool BeforePerma(object __0, bool __1)
	{
		if (!Session.Active || CommandBus.Applying || Lockstep.Simulating || !Context.OnMainThread || __0 == null)
		{
			return true;
		}
		try
		{
			System.Type type = __0.GetType();
			object obj = type.GetField("InPool")?.GetValue(__0);
			object obj2 = type.GetField("Map")?.GetValue(__0);
			bool flag = default(bool);
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = ((1 == 0) ? 1 : 0);
			}
			else
			{
				num = 1;
			}
			if (((uint)num | (flag ? 1u : 0u)) != 0 || !(obj2 is MapType map))
			{
				return true;
			}
			DataTeam dataTeam = GlobalValues.DataTeam;
			if (dataTeam == null || !(__1 ? MapTrainingEngine.IsPermaPicked(dataTeam, map) : MapTrainingEngine.IsPermaBanned(dataTeam, map)))
			{
				return true;
			}
			PermaTakeOff(map, __1);
			_tpDirty?.SetValue(null, true);
			return false;
		}
		catch (System.Exception ex)
		{
			Complain("map-pool take-off", ex.GetBaseException().Message);
			return true;
		}
	}

	public static void PermaTakeOff(MapType map, bool pick)
	{
		DataTeam dataTeam = GlobalValues.DataTeam;
		Il2CppSystem.Collections.Generic.List<MapType> list = ((dataTeam == null) ? null : (pick ? dataTeam.PermaPickMaps : dataTeam.PermaBanMaps));
		int num = 0;
		for (int num2 = (list?.Count ?? 0) - 1; num2 >= 0; num2--)
		{
			if (list[num2] == map)
			{
				list.RemoveAt(num2);
				num++;
			}
		}
		MpLog.Event("perma-takeoff", $"{dataTeam?.Id ?? "-"}: standing {(pick ? "pick" : "ban")} {map} taken off (not in the map pool), {num} removed");
	}

	public static void OfferTerms(string player, string terms, int clause)
	{
		if (_setPending == null)
		{
			return;
		}
		System.Type parameterType = _setPending.GetParameters()[1].ParameterType;
		System.Type type = parameterType.GetGenericArguments()[0];
		System.Type enumType = type.GetGenericArguments()[0];
		IList list = (IList)System.Activator.CreateInstance(parameterType);
		string[] array = (terms ?? "").Split(new char[1] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			int num = text.IndexOf(':');
			object obj = System.Enum.ToObject(enumType, int.Parse(text.Substring(0, num)));
			list.Add(System.Activator.CreateInstance(type, obj, int.Parse(text.Substring(num + 1))));
		}
		_settingPending = true;
		try
		{
			_setPending.Invoke(null, new object[3] { player, list, clause });
		}
		finally
		{
			_settingPending = false;
		}
	}

	private static void FindScreenTables(System.Collections.Generic.List<string> missing)
	{
		_stampFields.Clear();
		_stamps.Clear();
		string[] screenStamps = ScreenStamps;
		foreach (string text in screenStamps)
		{
			int num = text.IndexOf('.');
			FieldInfo fieldInfo = T(text.Substring(0, num))?.GetField(text.Substring(num + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo == null || fieldInfo.FieldType != typeof(long))
			{
				missing.Add(text + " (screen stamp)");
			}
			else
			{
				_stampFields.Add(fieldInfo);
			}
		}
		_keptTables.Clear();
		_keptValid = false;
		screenStamps = ScreenTables;
		foreach (string text2 in screenStamps)
		{
			bool flag = text2.EndsWith("*");
			string text3 = (flag ? text2.Substring(0, text2.Length - 1) : text2);
			int num2 = text3.IndexOf('.');
			FieldInfo fieldInfo2 = T(text3.Substring(0, num2))?.GetField(text3.Substring(num2 + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			FieldInfo fieldInfo3 = fieldInfo2?.FieldType.GetField("_version", BindingFlags.Instance | BindingFlags.NonPublic);
			MethodInfo methodInfo = fieldInfo2?.FieldType.GetMethod("Clear", System.Type.EmptyTypes);
			if (fieldInfo2 == null || fieldInfo3 == null || methodInfo == null)
			{
				missing.Add(text3 + " (page table)");
				continue;
			}
			MethodInfo methodInfo2 = null;
			if (!typeof(IDictionary).IsAssignableFrom(fieldInfo2.FieldType))
			{
				methodInfo2 = fieldInfo2.FieldType.GetMethod("Add");
				if (methodInfo2 == null || methodInfo2.GetParameters().Length != 1)
				{
					missing.Add(text3 + " (page table: no Add)");
					continue;
				}
			}
			FieldInfo fieldInfo4 = (flag ? fieldInfo2.DeclaringType.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null);
			if (flag && !typeof(IDictionary).IsAssignableFrom(fieldInfo2.FieldType))
			{
				missing.Add(text3 + " (page table: deep needs a dictionary)");
				continue;
			}
			_keptTables.Add(new KeptTable
			{
				Field = fieldInfo2,
				Version = fieldInfo3,
				Clear = methodInfo,
				Add = methodInfo2,
				Deep = flag,
				Dirty = ((fieldInfo4 != null && fieldInfo4.FieldType == typeof(bool)) ? fieldInfo4 : null)
			});
		}
	}

	public static void BeginShared()
	{
		if (!_keptValid)
		{
			if (_keptTables.Count > 0 && Session.Active && !Lockstep.Simulating && _unpairedDay != MpLog.Day && _everEnded)
			{
				_unpairedDay = MpLog.Day;
				MpLog.Event("iamgri", "shared work began without the last piece ending (page-written tables not put back)");
			}
			return;
		}
		_keptValid = false;
		foreach (var (fieldInfo, num) in _stamps)
		{
			try
			{
				if ((long)fieldInfo.GetValue(null) != num)
				{
					fieldInfo.SetValue(null, -1L);
					_putBack++;
				}
			}
			catch (System.Exception ex)
			{
				Complain("screen stamp " + Name(fieldInfo), ex.GetBaseException().Message);
			}
		}
		foreach (KeptTable keptTable in _keptTables)
		{
			try
			{
				object value = keptTable.Field.GetValue(null);
				if (value == null || value != keptTable.Table)
				{
					continue;
				}
				if (keptTable.Deep)
				{
					lock (value)
					{
						IDictionary dictionary = (IDictionary)value;
						dictionary.Clear();
						foreach (DictionaryEntry item in keptTable.Items)
						{
							dictionary[item.Key] = ((item.Value == null) ? null : CloneRecord.Invoke(item.Value, null));
						}
					}
					if (keptTable.Dirty != null)
					{
						keptTable.Dirty.SetValue(null, true);
					}
					keptTable.VersionAt = (int)keptTable.Version.GetValue(value);
					continue;
				}
				bool flag = (int)keptTable.Version.GetValue(value) != keptTable.VersionAt;
				lock (value)
				{
					keptTable.Clear.Invoke(value, null);
					if (value is IDictionary dictionary2)
					{
						foreach (DictionaryEntry item2 in keptTable.Items)
						{
							dictionary2[item2.Key] = item2.Value;
						}
					}
					else
					{
						foreach (object item3 in keptTable.Items)
						{
							keptTable.Add.Invoke(value, new object[1] { item3 });
						}
					}
				}
				keptTable.VersionAt = (int)keptTable.Version.GetValue(value);
				if (flag)
				{
					_putBack++;
				}
			}
			catch (System.Exception ex2)
			{
				Complain("page table " + Name(keptTable.Field), ex2.GetBaseException().Message);
			}
		}
	}

	public static void EndShared()
	{
		if (!Installed || !_hooked || !Session.Active || Driving)
		{
			return;
		}
		_stamps.Clear();
		foreach (FieldInfo stampField in _stampFields)
		{
			try
			{
				_stamps.Add((stampField, (long)stampField.GetValue(null)));
			}
			catch (System.Exception ex)
			{
				Complain("screen stamp " + Name(stampField), ex.GetBaseException().Message);
			}
		}
		foreach (KeptTable keptTable in _keptTables)
		{
			try
			{
				object value = keptTable.Field.GetValue(null);
				if (value == null)
				{
					keptTable.Table = null;
					continue;
				}
				int num = (int)keptTable.Version.GetValue(value);
				if (keptTable.Deep)
				{
					keptTable.Items.Clear();
					lock (value)
					{
						foreach (DictionaryEntry item in (IDictionary)value)
						{
							keptTable.Items.Add(new DictionaryEntry(item.Key, (item.Value == null) ? null : CloneRecord.Invoke(item.Value, null)));
						}
					}
					keptTable.DirtyAt = keptTable.Dirty?.GetValue(null);
					keptTable.Table = value;
					keptTable.VersionAt = num;
				}
				else
				{
					if (value == keptTable.Table && num == keptTable.VersionAt)
					{
						continue;
					}
					keptTable.Items.Clear();
					lock (value)
					{
						if (value is IDictionary dictionary)
						{
							foreach (DictionaryEntry item2 in dictionary)
							{
								keptTable.Items.Add(item2);
							}
						}
						else
						{
							foreach (object item3 in (IEnumerable)value)
							{
								keptTable.Items.Add(item3);
							}
						}
					}
					keptTable.Table = value;
					keptTable.VersionAt = num;
					continue;
				}
			}
			catch (System.Exception ex2)
			{
				Complain("page table " + Name(keptTable.Field), ex2.GetBaseException().Message);
				keptTable.Table = null;
			}
		}
		_keptValid = true;
		_everEnded = true;
	}

	private static void FindMoney(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_payBacking = M("ClubReputation.PayBacking/1");
		_paidMonth = T("ClubReputation")?.GetField("_paidMonth", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_payBacking == null || _paidMonth == null || _paidMonth.FieldType != typeof(string))
		{
			missing.Add("ClubReputation.PayBacking/_paidMonth");
			_payBacking = null;
		}
		else
		{
			harmony.Patch(_payBacking, new HarmonyMethod(typeof(Iamgri), "BeforeBacking"), new HarmonyMethod(typeof(Iamgri), "AfterBacking"));
		}
		MethodInfo methodInfo = M("ScoutKnow.Pay/2");
		if (methodInfo == null)
		{
			missing.Add("ScoutKnow.Pay");
		}
		else
		{
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "AfterScoutingFee"));
		}
	}

	private static bool NotTwice(DataTournament __instance, string teamId)
	{
		if (!Session.Active || __instance == null || teamId == null)
		{
			return true;
		}
		try
		{
			Il2CppSystem.Collections.Generic.Dictionary<string, TeamTournamentState> participants = __instance.Participants;
			if (participants == null || !participants.ContainsKey(teamId))
			{
				return true;
			}
			MpLog.Event("iamgri", $"registration: {teamId} is already in {__instance.Name}; not added again");
			return false;
		}
		catch
		{
			return true;
		}
	}

	private static void BeforeBacking(out string __state)
	{
		__state = null;
		try
		{
			__state = _paidMonth?.GetValue(null) as string;
		}
		catch
		{
		}
	}

	private static void AfterBacking(System.DateTime __0, string __state)
	{
		if (_payingOthers || _payBacking == null || !Session.Active || Session.Humans.Count < 2 || (!Driving && !FirewallPatches.SharedLogicNow))
		{
			return;
		}
		string text;
		try
		{
			text = _paidMonth.GetValue(null) as string;
		}
		catch
		{
			return;
		}
		if (text == null || text == __state)
		{
			return;
		}
		_payingOthers = true;
		try
		{
			foreach (Human human in Session.Humans)
			{
				if (human != (Context.Current ?? Session.Anchor))
				{
					_paidMonth.SetValue(null, __state);
					using (Context.Enter(human))
					{
						_payBacking.Invoke(null, new object[1] { __0 });
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("backing for the other players", ex.GetBaseException().Message);
		}
		finally
		{
			try
			{
				_paidMonth.SetValue(null, text);
			}
			catch
			{
			}
			_payingOthers = false;
		}
	}

	private static void AfterScoutingFee(int __0, string __1, bool __result)
	{
		if (_packPerHuman || !__result || __0 <= 0 || _payingOthers || !Session.Active || Session.Humans.Count < 2 || (!Driving && !FirewallPatches.SharedLogicNow))
		{
			return;
		}
		_payingOthers = true;
		try
		{
			foreach (Human human in Session.Humans)
			{
				if (human != (Context.Current ?? Session.Anchor))
				{
					using (Context.Enter(human))
					{
						FinancesEventEngine.Instance?.FinanceOperation(-__0, FinanceType.CONTRACT, "Scouting package (" + __1 + ")");
					}
				}
			}
			MpLog.Event("iamgri", $"scouting package {__1}: every human paid {__0}");
		}
		catch (System.Exception ex)
		{
			Complain("scouting fee for the other players", ex.GetBaseException().Message);
		}
		finally
		{
			_payingOthers = false;
		}
	}

	private static void FindGuids(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		int num = 0;
		string[] guidTypes = GuidTypes;
		foreach (string text in guidTypes)
		{
			System.Type type = T(text);
			if (type == null)
			{
				missing.Add(text + " (ids)");
				continue;
			}
			System.Collections.Generic.List<System.Type> list = new System.Collections.Generic.List<System.Type>();
			list.Add(type);
			list.AddRange(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic));
			foreach (System.Type item in list)
			{
				MethodInfo[] methods = item.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (MethodInfo methodInfo in methods)
				{
					try
					{
						if (methodInfo.IsAbstract || methodInfo.IsGenericMethodDefinition || methodInfo.GetMethodBody() == null)
						{
							continue;
						}
						bool flag = false;
						foreach (CodeInstruction originalInstruction in PatchProcessor.GetOriginalInstructions(methodInfo))
						{
							if (IsNewGuid(originalInstruction))
							{
								flag = true;
								break;
							}
						}
						if (flag)
						{
							harmony.Patch(methodInfo, null, null, new HarmonyMethod(typeof(Iamgri), "SharedGuids"));
							num++;
						}
					}
					catch (System.Exception ex)
					{
						missing.Add($"{text}.{methodInfo.Name} ids ({ex.GetBaseException().Message})");
					}
				}
			}
		}
		if (num == 0)
		{
			missing.Add("any method making ids");
			return;
		}
		MpLog.Event("iamgri", $"{num} methods take their new ids from the shared stream");
	}

	private static bool IsNewGuid(CodeInstruction ins)
	{
		if (ins.opcode == OpCodes.Call && ins.operand is MethodInfo { Name: "NewGuid" } methodInfo)
		{
			return methodInfo.DeclaringType == typeof(System.Guid);
		}
		return false;
	}

	private static System.Collections.Generic.IEnumerable<CodeInstruction> SharedGuids(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo shared = AccessTools.Method(typeof(Iamgri), "NextGuid");
		foreach (CodeInstruction instruction in instructions)
		{
			if (!IsNewGuid(instruction))
			{
				yield return instruction;
				continue;
			}
			CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, shared);
			codeInstruction.labels.AddRange(instruction.labels);
			codeInstruction.blocks.AddRange(instruction.blocks);
			yield return codeInstruction;
		}
	}

	public static System.Guid NextGuid()
	{
		if (!Session.Active || (!FirewallPatches.SharedLogicNow && !Driving))
		{
			return System.Guid.NewGuid();
		}
		byte[] array = new byte[16];
		_guidRng.NextBytes(array);
		return new System.Guid(array);
	}

	private static System.Collections.Generic.IEnumerable<CodeInstruction> StableHashes(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo stable = AccessTools.Method(typeof(Iamgri), "StableHash");
		CodeInstruction previous = null;
		foreach (CodeInstruction instruction in instructions)
		{
			if ((instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call) && instruction.operand is MethodInfo { Name: "GetHashCode" } methodInfo && methodInfo.GetParameters().Length == 0 && (methodInfo.DeclaringType == typeof(object) || methodInfo.DeclaringType == typeof(string)) && (previous == null || previous.opcode != OpCodes.Constrained))
			{
				CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, stable);
				codeInstruction.labels.AddRange(instruction.labels);
				codeInstruction.blocks.AddRange(instruction.blocks);
				previous = instruction;
				yield return codeInstruction;
			}
			else
			{
				previous = instruction;
				yield return instruction;
			}
		}
	}

	private static bool NotInSharedCareer()
	{
		if (!Session.Active)
		{
			return true;
		}
		if (!_saidNoOdds)
		{
			_saidNoOdds = true;
			MpLog.Event("iamgri", "pre-match page: the game isn't asked for odds in a shared career");
		}
		return false;
	}

	private static void NoScreenWhileDriving(ref bool __result)
	{
		if (Driving)
		{
			__result = false;
		}
	}

	public static void RunDay(string why)
	{
		if (!Installed || !_hooked || Ticks.Count == 0)
		{
			return;
		}
		System.DateTime utcNow = System.DateTime.UtcNow;
		int num = 0;
		int num2 = 0;
		string text = null;
		Driving = true;
		bool[] array = new bool[_pageOpen.Count];
		try
		{
			for (int i = 0; i < _pageOpen.Count; i++)
			{
				array[i] = (bool)_pageOpen[i].GetValue(null);
				if (array[i])
				{
					_pageOpen[i].SetValue(null, false);
					num2++;
				}
			}
			_dayRunning?.SetValue(null, false);
			Seed(MyRandom.DaySeed(GlobalValues.WorldSeed, GlobalValues.CurrentDate, 13) * 214013 + 2531011);
			int num3 = 17;
			string text2 = why ?? "";
			foreach (char c in text2)
			{
				num3 = num3 * 31 + c;
			}
			MyRandom.SetSeed(MyRandom.DaySeed(GlobalValues.WorldSeed, GlobalValues.CurrentDate, 13) ^ 0x5EED1A3B ^ (num3 * 668265261), MyRandom.DayIdTag(GlobalValues.CurrentDate, 13));
			DriveStats(why);
			HumanClubsAside.NewDay();
			while (num < 5000)
			{
				num++;
				Set(ThrottleFields);
				Set(FrameCacheFields);
				foreach (var (text3, action) in Ticks)
				{
					try
					{
						HumanClubsAside.Set(AiClubSystems.Contains(text3));
						long t = (TimeTicks ? Stopwatch.GetTimestamp() : 0);
						action();
						if (text3 == "Invites.Tick")
						{
							InvitesForTheOthers();
							EventsForOfflineClubs();
						}
						else
						{
							ChecksForTheOthers(text3);
						}
						AcademyPurseForTheOthers(text3);
						ScoutJobsForTheOthers(text3);
						PacksForTheOthers(text3);
						CoreBuyForTheOthers(text3);
						int num4 = 0;
						while (num4 < 4000 && StillBusy(text3))
						{
							num4++;
							Set(ThrottleFields);
							Set(FrameCacheFields);
							action();
						}
						if (num4 >= 4000)
						{
							Complain("tick " + text3, "still busy after 4000 calls in a row");
						}
						if (TimeTicks)
						{
							NoteTickTime(text3, num, t);
						}
					}
					catch (System.Exception ex)
					{
						Complain("tick " + text3, ex.GetBaseException().Message);
					}
				}
				text = null;
				foreach (var (text4, func) in BusyChecks)
				{
					bool flag;
					try
					{
						flag = func();
					}
					catch
					{
						flag = false;
					}
					if (flag)
					{
						text = text4;
						break;
					}
				}
				if (text == null && num >= 3)
				{
					break;
				}
			}
		}
		finally
		{
			HumanClubsAside.Set(aside: false);
			Driving = false;
			EndShared();
			for (int k = 0; k < _pageOpen.Count; k++)
			{
				if (array[k])
				{
					try
					{
						_pageOpen[k].SetValue(null, true);
					}
					catch
					{
					}
				}
			}
		}
		if (why == "day")
		{
			BudgetAnchorDone();
		}
		if (num2 > 0)
		{
			MpLog.Event("iamgri", $"{why}: {num2} open match page(s) set aside for the day's work");
		}
		if (_putBack > 0)
		{
			MpLog.Event("iamgri", $"{why}: page-written tables put back {_putBack} time(s) since the last day");
			_putBack = 0;
		}
		if (SplitSkips > 0)
		{
			MpLog.Event("iamgri", $"{why}: a page worked out the Major's places {SplitSkips} time(s) without keeping them");
			SplitSkips = 0;
		}
		if (ShownSkips > 0)
		{
			MpLog.Event("iamgri", $"{why}: the scouting list showed its last prices {ShownSkips} time(s) during shared work");
			ShownSkips = 0;
		}
		CommandBus.ForgetOddsCaches();
		int num5 = (int)(System.DateTime.UtcNow - utcNow).TotalMilliseconds;
		if (TimeTicks)
		{
			SayTickTimes(why);
		}
		WatchSwitches();
		if (text != null)
		{
			MpLog.Event("iamgri", $"{why}: still busy after {num} passes ({text}), {num5} ms");
		}
		else if (num > 3 || num5 > 500)
		{
			MpLog.Event("iamgri-day", $"{why}: {num} passes, {num5} ms");
		}
	}

	private static void WatchSwitches()
	{
		string[] selfSwitches = SelfSwitches;
		foreach (string text in selfSwitches)
		{
			try
			{
				System.Type type = T(text);
				FieldInfo fieldInfo = type?.GetField("_off", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (!(fieldInfo == null) && !(fieldInfo.FieldType != typeof(bool)))
				{
					bool flag = (bool)fieldInfo.GetValue(null);
					(System.Type, bool) value;
					bool flag2 = _switchSeen.TryGetValue(text, out value) && (object)value.Item1 == type;
					if ((flag2 && value.Item2 != flag) || (!flag2 && flag))
					{
						MpLog.Event("iamgri-switch", $"{text}: {(flag ? "switched itself off on this PC" : "on again")} ({new System.DateTime(GlobalValues.CurrentDate.Ticks):d MMM yyyy})");
					}
					_switchSeen[text] = (type, flag);
				}
			}
			catch
			{
			}
		}
	}

	private static void NoteTickTime(string name, int pass, long t0)
	{
		double num = (double)(Stopwatch.GetTimestamp() - t0) * 1000.0 / (double)Stopwatch.Frequency;
		string key = ((pass > 3) ? 4 : pass) + ":" + name;
		_tickMs.TryGetValue(key, out var value);
		_tickMs[key] = value + num;
	}

	private static void SayTickTimes(string why)
	{
		double[] array = new double[5];
		foreach (System.Collections.Generic.KeyValuePair<string, double> tickM in _tickMs)
		{
			array[tickM.Key[0] - 48] += tickM.Value;
		}
		string value = string.Join("; ", _tickMs.OrderByDescending((System.Collections.Generic.KeyValuePair<string, double> kv) => kv.Value).Take(10).Select(delegate(System.Collections.Generic.KeyValuePair<string, double> kv)
		{
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(1, 2);
			System.Collections.Generic.KeyValuePair<string, double> keyValuePair = kv;
			defaultInterpolatedStringHandler.AppendFormatted(keyValuePair.Key);
			defaultInterpolatedStringHandler.AppendLiteral(" ");
			keyValuePair = kv;
			defaultInterpolatedStringHandler.AppendFormatted(keyValuePair.Value, "0");
			return defaultInterpolatedStringHandler.ToStringAndClear();
		}));
		MpLog.Event("iamgri-ticks", $"{why}: pass 1 {array[1]:0} ms, pass 2 {array[2]:0}, pass 3 {array[3]:0}, later {array[4]:0} | {value}");
		_tickMs.Clear();
	}

	private static void DriveStats(string why)
	{
		if (_statsTick == null || _statsReady == null)
		{
			return;
		}
		System.DateTime utcNow = System.DateTime.UtcNow;
		int num = 0;
		object[] parameters = new object[1] { 40 };
		try
		{
			while (true)
			{
				_statsTick.Invoke(null, parameters);
				num++;
				if (!(bool)_statsReady.GetValue(null))
				{
					if ((System.DateTime.UtcNow - utcNow).TotalSeconds > 180.0)
					{
						MpLog.Event("iamgri", $"{why}: the stats data still isn't ready after {num} calls");
						break;
					}
					if (num % 5 == 0)
					{
						Thread.Sleep(1);
					}
					continue;
				}
				break;
			}
		}
		catch (System.Exception ex)
		{
			Complain("stats data", ex.GetBaseException().Message);
		}
		int num2 = (int)(System.DateTime.UtcNow - utcNow).TotalMilliseconds;
		if (num2 > 300)
		{
			MpLog.Event("iamgri-day", $"{why}: stats data read in {num2} ms ({num} calls)");
		}
	}

	private static bool StillBusy(string tick)
	{
		string text = tick.Substring(0, tick.IndexOf('.'));
		foreach (var (text2, func) in BusyChecks)
		{
			if (text2.Length <= text.Length || !text2.StartsWith(text, System.StringComparison.Ordinal) || (text2[text.Length] != '.' && text2[text.Length] != ' '))
			{
				continue;
			}
			try
			{
				if (func())
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public static void SeedDay()
	{
		if (Installed)
		{
			Seed(MyRandom.DaySeed(GlobalValues.WorldSeed, GlobalValues.CurrentDate, 13));
			BudgetDayStart();
		}
	}

	public static void Seed(int seed)
	{
		if (!Installed)
		{
			return;
		}
		BeginShared();
		FastOffersWatchOnly();
		FastCountsOff();
		Set(FrameCacheFields);
		ClearMemos();
		_lastAiPassSig = MarketStateSignature();
		_guidRng = new System.Random(seed ^ 0x51ED270B);
		for (int i = 0; i < _randoms.Count; i++)
		{
			try
			{
				System.Random random = new System.Random(seed ^ ((i + 1) * -1640531535));
				FieldInfo fieldInfo = _randoms[i];
				if (fieldInfo.GetValue(null) is System.Random obj && Impl != null)
				{
					Impl.SetValue(obj, Impl.GetValue(random));
				}
				else if (!fieldInfo.IsInitOnly)
				{
					fieldInfo.SetValue(null, random);
				}
				else
				{
					Complain(Name(fieldInfo), "it is read-only and empty");
				}
			}
			catch (System.Exception ex)
			{
				Complain(Name(_randoms[i]), ex.GetBaseException().Message);
			}
		}
	}

	private static void Complain(string what, string why)
	{
		if (Complained.Add(what))
		{
			MpLog.Event("iamgri", "problem with " + what + ": " + why);
		}
	}

	public static void RefreshPages()
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			FieldInfo fieldInfo = T("HomePage")?.GetField("_loadedDay", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo != null && fieldInfo.FieldType == typeof(long) && (long)fieldInfo.GetValue(null) >= 0)
			{
				fieldInfo.SetValue(null, -1L);
				MpLog.Event("iamgri", "home page built again for " + (Context.Current?.TeamId ?? "?"));
			}
		}
		catch (System.Exception ex)
		{
			Complain("home page refresh", ex.GetBaseException().Message);
		}
	}

	private static bool PerPc(string name)
	{
		if (!name.EndsWith(".done", System.StringComparison.OrdinalIgnoreCase))
		{
			return System.Array.Exists(PerPcFiles, (string p) => name.IndexOf(p, System.StringComparison.OrdinalIgnoreCase) >= 0);
		}
		return true;
	}

	public static void ForgetQuickMatchMark()
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			string path = Path.Combine(Paths.BepInExRootPath, "emskin", "quickmatch.txt");
			if (File.Exists(path))
			{
				string text = File.ReadAllText(path).Trim();
				File.Delete(path);
				MpLog.Event("iamgri", "quick-match mark removed (" + text + "): shared matches end the same way on every PC");
			}
		}
		catch (System.Exception ex)
		{
			Complain("quick-match mark", ex.GetBaseException().Message);
		}
	}

	public static void ReadYearAhead()
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			System.Type type = T("TopTwenty");
			MethodInfo methodInfo = type?.GetMethod("Rank", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[3]
			{
				typeof(int),
				typeof(int).MakeByRefType(),
				typeof(long).MakeByRefType()
			}, null);
			MethodInfo methodInfo2 = type?.GetMethod("SaveKept", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
			FieldInfo fieldInfo = type?.GetField("LiveReads", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			FieldInfo fieldInfo2 = type?.GetField("LiveMs", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo == null || fieldInfo == null || fieldInfo2 == null)
			{
				MpLog.Info("iamgri: TopTwenty.Rank not found; the year's big events aren't read ahead.");
				return;
			}
			System.DateTime date = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
			int num = ((date.Month >= 4) ? date.Year : (date.Year - 1));
			int num2 = (int)fieldInfo.GetValue(null);
			long num3 = (long)fieldInfo2.GetValue(null);
			Stopwatch stopwatch = Stopwatch.StartNew();
			object[] array = new object[3] { num, 0, 0L };
			methodInfo.Invoke(null, array);
			int num4 = (int)fieldInfo.GetValue(null) - num2;
			long value = (long)fieldInfo2.GetValue(null) - num3;
			bool flag = num4 > 0 && methodInfo2 != null;
			if (flag)
			{
				methodInfo2.Invoke(null, null);
			}
			MpLog.Event("iamgri", $"session start: the {num} big events read ahead for the player pages - {array[1]} events, {num4} read from their matches ({value} ms), {stopwatch.ElapsedMilliseconds} ms in all{(flag ? "; iamgri's kept file written" : "")}");
		}
		catch (System.Exception ex)
		{
			Complain("the year's big events ahead", ex.GetBaseException().Message);
		}
	}

	public static void FreshFromFiles()
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			FieldInfo fieldInfo = T("RolePrefs")?.GetField("_slot", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo != null && fieldInfo.FieldType == typeof(string) && fieldInfo.GetValue(null) != null)
			{
				fieldInfo.SetValue(null, null);
				MpLog.Event("iamgri", "session start: role records read again from the career's file");
			}
		}
		catch (System.Exception ex)
		{
			Complain("roles at the session start", ex.GetBaseException().Message);
		}
		try
		{
			FieldInfo fieldInfo2 = T("Ailments")?.GetField("_slot", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo2 != null && fieldInfo2.FieldType == typeof(string) && fieldInfo2.GetValue(null) != null)
			{
				fieldInfo2.SetValue(null, null);
				MpLog.Event("iamgri", "session start: ailments read again from the career's file");
			}
		}
		catch (System.Exception ex2)
		{
			Complain("ailments at the session start", ex2.GetBaseException().Message);
		}
		string[] array = new string[3] { "Reputation", "ClubReputation", "PriceMemory" };
		foreach (string text in array)
		{
			try
			{
				FieldInfo fieldInfo3 = T(text)?.GetField("_slot", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (fieldInfo3 != null && fieldInfo3.FieldType == typeof(string) && fieldInfo3.GetValue(null) != null)
				{
					fieldInfo3.SetValue(null, null);
					MpLog.Event("iamgri", "session start: " + text + " read again from the career's file");
				}
			}
			catch (System.Exception ex3)
			{
				Complain(text + " at the session start", ex3.GetBaseException().Message);
			}
		}
		try
		{
			MethodInfo methodInfo = M("PlayerStatsData.Reset/0");
			FieldInfo fieldInfo4 = T("PlayerStatsData")?.GetField("_cacheTried", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo != null && fieldInfo4 != null && fieldInfo4.FieldType == typeof(bool))
			{
				methodInfo.Invoke(null, null);
				fieldInfo4.SetValue(null, true);
				MpLog.Event("iamgri", "session start: the player numbers of finished events read again from the career's events");
			}
			else
			{
				MpLog.Event("iamgri", "session start: PlayerStatsData.Reset/_cacheTried not found; this PC's kept numbers stay");
			}
		}
		catch (System.Exception ex4)
		{
			Complain("player numbers at the session start", ex4.GetBaseException().Message);
		}
		int num = 0;
		foreach (FieldInfo stampField in _stampFields)
		{
			try
			{
				if ((long)stampField.GetValue(null) != -1)
				{
					stampField.SetValue(null, -1L);
					num++;
				}
			}
			catch (System.Exception ex5)
			{
				Complain("screen stamp " + Name(stampField) + " at the session start", ex5.GetBaseException().Message);
			}
		}
		MpLog.Event("iamgri", $"session start: {num} of {_stampFields.Count} weekly/daily tables built again in shared work");
		array = SessionStartMemos;
		foreach (string text2 in array)
		{
			try
			{
				int num2 = text2.IndexOf('.');
				object obj = T(text2.Substring(0, num2))?.GetField(text2.Substring(num2 + 1), BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
				MethodInfo methodInfo2 = obj?.GetType().GetMethod("Clear", System.Type.EmptyTypes);
				if (methodInfo2 == null)
				{
					MpLog.Event("iamgri", "session start: " + text2 + " not found; this PC's entries stay");
					continue;
				}
				object value = obj.GetType().GetProperty("Count")?.GetValue(obj) ?? "?";
				lock (obj)
				{
					methodInfo2.Invoke(obj, null);
				}
				MpLog.Event("iamgri", $"session start: {text2} emptied ({value} entries)");
			}
			catch (System.Exception ex6)
			{
				Complain(text2 + " at the session start", ex6.GetBaseException().Message);
			}
		}
		ForgetFormatStages();
		ReadCareerKey();
		StartPerHumanScouting();
		StartPerHumanCoreBuy();
	}

	public static void AddChecksumLines(System.Collections.Generic.List<string> lines)
	{
		LastFiles = new System.Collections.Generic.Dictionary<string, byte[]>();
		if (!Installed)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = M("CareerFiles.CareerFilesOf");
			if (methodInfo == null)
			{
				lines.Add("iamgri-files | not found");
				return;
			}
			string currentSlot = SlotController.CurrentSlot;
			if (!(methodInfo.Invoke(null, new object[1] { currentSlot }) is System.Collections.Generic.Dictionary<string, string> dictionary))
			{
				lines.Add("iamgri-files | none");
				return;
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(dictionary.Keys);
			list.Sort(string.CompareOrdinal);
			using SHA256 sHA = SHA256.Create();
			foreach (string name in list)
			{
				if (name.IndexOf("/mappools-", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("/pricemem-", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("\\pricemem-", System.StringComparison.OrdinalIgnoreCase) >= 0 || PerPc(name))
				{
					continue;
				}
				string text;
				try
				{
					byte[] array = File.ReadAllBytes(dictionary[name]);
					if (array.Length == 0)
					{
						continue;
					}
					if (System.Array.Exists(UnorderedFiles, (string u) => name.IndexOf(u, System.StringComparison.OrdinalIgnoreCase) >= 0))
					{
						string[] array2 = Encoding.UTF8.GetString(array).Replace("\r", "").Split('\n');
						System.Array.Sort(array2, (System.Collections.Generic.IComparer<string>?)System.StringComparer.Ordinal);
						array = Encoding.UTF8.GetBytes(string.Join("\n", array2));
					}
					if (System.Array.IndexOf(array, (byte)13) >= 0)
					{
						System.Collections.Generic.List<byte> list2 = new System.Collections.Generic.List<byte>(array.Length);
						byte[] array3 = array;
						foreach (byte b in array3)
						{
							if (b != 13)
							{
								list2.Add(b);
							}
						}
						array = list2.ToArray();
					}
					text = $"{array.Length} {System.BitConverter.ToString(sHA.ComputeHash(array), 0, 6).Replace("-", "")}";
					if (array.Length <= 300000)
					{
						LastFiles[name] = array;
					}
					goto IL_023f;
				}
				catch (System.Exception ex)
				{
					text = "unreadable " + ex.GetType().Name;
					goto IL_023f;
				}
				IL_023f:
				lines.Add("iamgri-file " + name + " | " + text);
			}
		}
		catch (System.Exception ex2)
		{
			lines.Add("iamgri-files | failed " + ex2.GetBaseException().Message);
		}
	}

	private static void FindAcademyPurse(System.Collections.Generic.List<string> missing)
	{
		_purseTick = M("AcademyPurse.Tick/0");
		_purseFrame = T("AcademyPurse")?.GetField("_frame", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_purseTick == null || _purseFrame == null || _purseFrame.FieldType != typeof(int))
		{
			missing.Add("AcademyPurse (per player): the other players keep the game's own academy purse");
			_purseTick = null;
		}
	}

	private static void AcademyPurseForTheOthers(string tickName)
	{
		if (tickName != "AcademyPurse.Tick" || _purseTick == null || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		Human human = Context.Current ?? Session.Anchor;
		foreach (Human human2 in Session.Humans)
		{
			if (human2 == human || string.IsNullOrEmpty(human2.TeamId))
			{
				continue;
			}
			try
			{
				using (Context.Enter(human2))
				{
					_purseFrame.SetValue(null, 16);
					_purseTick.Invoke(null, null);
				}
			}
			catch (System.Exception ex)
			{
				Complain("academy purse for " + human2.TeamId, ex.GetBaseException().Message);
			}
		}
	}

	private static bool FindBudget(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		ForgetBudget();
		System.Type t = T("BudgetAuto");
		_baKept = F("_kept");
		_baShares = F("_shares");
		_baSlot = F("_stateSlot");
		_baDirty = F("_stateDirty");
		_baShort = F("_short");
		_baMailCount = F("_mailCount");
		_baFrame = F("_frame");
		_baAllocations = F("Allocations");
		_baMailsDropped = F("MailsDropped");
		_baDayRunning = T("Day")?.GetField("Running", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_baState = M("BudgetAuto.State/0");
		_baSave = M("BudgetAuto.SaveState/0");
		_baUserSet = M("BudgetAuto.UserSet/0");
		MethodInfo methodInfo = M("BudgetAuto.Tick/0");
		_baMyTeamId = M("HomeData.MyTeamId/0");
		if (!(_baKept?.FieldType == typeof(int)) || !(_baShares?.FieldType == typeof(System.Collections.Generic.Dictionary<BudgetType, float>)) || !(_baSlot?.FieldType == typeof(string)) || !(_baDirty?.FieldType == typeof(bool)) || !(_baShort?.FieldType == typeof(System.Collections.Generic.HashSet<BudgetType>)) || !(_baMailCount?.FieldType == typeof(int)) || !(_baFrame?.FieldType == typeof(int)) || !(_baAllocations?.FieldType == typeof(int)) || !(_baMailsDropped?.FieldType == typeof(int)) || !(_baDayRunning?.FieldType == typeof(bool)) || !(_baState != null) || !(_baSave != null) || !(_baUserSet != null) || !(methodInfo != null) || StateDir() == null)
		{
			missing.Add("BudgetAuto (per player): kept off");
			ForgetBudget();
			return false;
		}
		try
		{
			harmony.Patch(_baUserSet, new HarmonyMethod(typeof(Iamgri), "BudgetUserSetAllowed"));
			harmony.Patch(_baSave, new HarmonyMethod(typeof(Iamgri), "BudgetSaveAllowed"));
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BudgetTickAllowed"));
		}
		catch (System.Exception ex)
		{
			missing.Add("BudgetAuto (per player): " + ex.GetBaseException().Message);
			ForgetBudget();
			return false;
		}
		_baTick = methodInfo;
		MpLog.Event("iamgri", "BudgetAuto on for every player (test switch)");
		return true;
		FieldInfo F(string n)
		{
			return t?.GetField(n, BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}
	}

	private static void ForgetBudget()
	{
		_baKept = (_baShares = (_baSlot = (_baDirty = (_baShort = (_baMailCount = (_baFrame = (_baAllocations = (_baMailsDropped = (_baDayRunning = null)))))))));
		_baState = (_baSave = (_baUserSet = (_baTick = (_baMyTeamId = null))));
		_budgetRunning = (_budgetUserSet = false);
		_budgetOther = null;
		_baAnchorShares = null;
		_baAnchorShort = null;
		_baAnchorSlot = null;
		_budgetShort.Clear();
		_budgetSaid.Clear();
	}

	private static bool BudgetTickAllowed()
	{
		if (Shared && !Driving)
		{
			return _budgetRunning;
		}
		return true;
	}

	private static bool BudgetUserSetAllowed()
	{
		if (Shared)
		{
			return _budgetUserSet;
		}
		return true;
	}

	private static bool BudgetSaveAllowed()
	{
		return _budgetOther == null;
	}

	internal static void BudgetIn(Human h)
	{
		if (!BudgetActive || h == null || h.IsAnchor || _budgetOther != null)
		{
			return;
		}
		try
		{
			_baState.Invoke(null, null);
			_baAnchorKept = (int)_baKept.GetValue(null);
			_baAnchorShares = _baShares.GetValue(null) as System.Collections.Generic.Dictionary<BudgetType, float>;
			_baAnchorDirty = (bool)_baDirty.GetValue(null);
			_baAnchorSlot = (string)_baSlot.GetValue(null);
			_baAnchorShort = ShortNow();
			_budgetOther = h;
			var (num, value) = ReadBudgetOf(h.TeamId);
			_baKept.SetValue(null, num);
			_baShares.SetValue(null, value);
			_baDirty.SetValue(null, false);
			SetShort(_budgetShort.TryGetValue(h.TeamId, out var value2) ? value2 : System.Array.Empty<BudgetType>());
			_baMailCount.SetValue(null, -1);
			_budgetAllocAt = (int)_baAllocations.GetValue(null);
			_budgetDropAt = (int)_baMailsDropped.GetValue(null);
			SayBudgetContext(h);
		}
		catch (System.Exception ex)
		{
			Complain("BudgetAuto for " + h.TeamId, ex.GetBaseException().Message);
		}
	}

	internal static void BudgetTickFor(Human h)
	{
		if (_budgetOther == null || _budgetOther != h)
		{
			return;
		}
		bool flag = false;
		try
		{
			flag = (bool)_baDayRunning.GetValue(null);
			_baFrame.SetValue(null, 29);
			_baDayRunning.SetValue(null, false);
			_budgetRunning = true;
			int num = 0;
			try
			{
				num = DataFinances.UnlocatedBudget;
			}
			catch
			{
			}
			int num2 = (int)_baAllocations.GetValue(null);
			_baTick.Invoke(null, null);
			if (num != 0)
			{
				MpLog.Event("iamgri-budget", $"{h.TeamId}: look with {num} unallocated (kept {(int)_baKept.GetValue(null)}), club {Context.Club(h)?.UnlocatedBudget}, shared out {(int)_baAllocations.GetValue(null) - num2}, now {DataFinances.UnlocatedBudget}");
			}
		}
		catch (System.Exception ex)
		{
			Complain("BudgetAuto for " + h.TeamId, ex.GetBaseException().Message);
		}
		finally
		{
			_budgetRunning = false;
			try
			{
				_baDayRunning.SetValue(null, flag);
			}
			catch
			{
			}
		}
	}

	internal static void BudgetOut(Human h)
	{
		if (_budgetOther == null || _budgetOther != h)
		{
			return;
		}
		try
		{
			int kept = (int)_baKept.GetValue(null);
			System.Collections.Generic.Dictionary<BudgetType, float> shares = Quantised(_baShares.GetValue(null) as System.Collections.Generic.Dictionary<BudgetType, float>);
			_budgetShort[h.TeamId] = ShortNow();
			WriteBudgetOf(h.TeamId, kept, shares);
			SayBudgetDone(h, _budgetAllocAt, _budgetDropAt);
		}
		catch (System.Exception ex)
		{
			Complain("BudgetAuto for " + h.TeamId, ex.GetBaseException().Message);
		}
		finally
		{
			try
			{
				_baKept.SetValue(null, _baAnchorKept);
				_baShares.SetValue(null, _baAnchorShares);
				_baDirty.SetValue(null, _baAnchorDirty);
				_baSlot.SetValue(null, _baAnchorSlot);
				SetShort(_baAnchorShort ?? System.Array.Empty<BudgetType>());
				_baMailCount.SetValue(null, -1);
			}
			catch (System.Exception ex2)
			{
				Complain("BudgetAuto back to the anchor", ex2.GetBaseException().Message);
			}
			_budgetOther = null;
			_baAnchorShares = null;
			_baAnchorShort = null;
		}
	}

	internal static void BudgetSplitSet(Human h)
	{
		if (!BudgetActive || h == null || _budgetOther != null)
		{
			return;
		}
		bool flag = !h.IsAnchor;
		if (flag)
		{
			BudgetIn(h);
			if (_budgetOther != h)
			{
				return;
			}
		}
		_budgetUserSet = true;
		try
		{
			_baUserSet.Invoke(null, null);
			_baShares.SetValue(null, Quantised(_baShares.GetValue(null) as System.Collections.Generic.Dictionary<BudgetType, float>));
			if (!flag)
			{
				_baSave.Invoke(null, null);
			}
			MpLog.Event("iamgri-budget", $"{h.TeamId}: split set, kept {(int)_baKept.GetValue(null)}");
		}
		catch (System.Exception ex)
		{
			Complain("BudgetAuto split for " + h.TeamId, ex.GetBaseException().Message);
		}
		finally
		{
			_budgetUserSet = false;
			if (flag)
			{
				BudgetOut(h);
			}
		}
	}

	private static void BudgetDayStart()
	{
		if (!BudgetActive)
		{
			return;
		}
		try
		{
			_anchorAllocAt = (int)_baAllocations.GetValue(null);
			_anchorDropAt = (int)_baMailsDropped.GetValue(null);
		}
		catch
		{
		}
	}

	private static void BudgetAnchorDone()
	{
		if (BudgetActive && Session.Anchor != null)
		{
			SayBudgetContext(Session.Anchor);
			SayBudgetDone(Session.Anchor, _anchorAllocAt, _anchorDropAt);
		}
	}

	private static void SayBudgetDone(Human h, int allocAt, int dropAt)
	{
		try
		{
			int num = (int)_baAllocations.GetValue(null) - allocAt;
			int num2 = (int)_baMailsDropped.GetValue(null) - dropAt;
			if (num > 0 || num2 > 0)
			{
				MpLog.Event("iamgri-budget", $"{h.TeamId}: shared out {num} time(s), {num2} email(s) dropped");
			}
		}
		catch
		{
		}
	}

	private static void SayBudgetContext(Human h)
	{
		if (_budgetSaid.Add(h.TeamId))
		{
			string value;
			try
			{
				value = (_baMyTeamId?.Invoke(null, null) as string) ?? "none";
			}
			catch (System.Exception ex)
			{
				value = "error " + ex.GetBaseException().Message;
			}
			int value2 = -1;
			int value3 = -1;
			int value4 = 0;
			try
			{
				value2 = DataEmails.Emails?.Count ?? (-1);
			}
			catch
			{
			}
			try
			{
				value3 = DataFinances.Transactions?.Count ?? (-1);
			}
			catch
			{
			}
			try
			{
				value4 = DataFinances.UnlocatedBudget;
			}
			catch
			{
			}
			MpLog.Event("iamgri-budget", $"{h.TeamId}: iamgri sees team {value}, {value2} emails, {value3} transactions, unallocated {value4}");
		}
	}

	private static BudgetType[] ShortNow()
	{
		return ((_baShort.GetValue(null) is System.Collections.Generic.HashSet<BudgetType> source) ? source.ToArray() : null) ?? System.Array.Empty<BudgetType>();
	}

	private static void SetShort(BudgetType[] values)
	{
		if (_baShort.GetValue(null) is System.Collections.Generic.HashSet<BudgetType> hashSet)
		{
			hashSet.Clear();
			foreach (BudgetType item in values)
			{
				hashSet.Add(item);
			}
		}
	}

	private static System.Collections.Generic.Dictionary<BudgetType, float> Quantised(System.Collections.Generic.Dictionary<BudgetType, float> d)
	{
		if (d == null)
		{
			return null;
		}
		System.Collections.Generic.Dictionary<BudgetType, float> dictionary = new System.Collections.Generic.Dictionary<BudgetType, float>();
		foreach (System.Collections.Generic.KeyValuePair<BudgetType, float> item in d)
		{
			dictionary[item.Key] = float.Parse(item.Value.ToString("0.####", Inv), NumberStyles.Float, Inv);
		}
		return dictionary;
	}

	private static string BudgetPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("budget-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".txt"));
	}

	private static (int Kept, System.Collections.Generic.Dictionary<BudgetType, float> Shares) ReadBudgetOf(string team)
	{
		int item = 0;
		System.Collections.Generic.Dictionary<BudgetType, float> dictionary = null;
		string text = BudgetPath();
		if (text == null || !File.Exists(text))
		{
			return (Kept: item, Shares: dictionary);
		}
		string[] array = File.ReadAllLines(text);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length >= 3 && !(array2[0] != team))
			{
				BudgetType result2;
				float result3;
				if (array2[1] == "kept" && array2.Length == 3 && int.TryParse(array2[2], NumberStyles.Integer, Inv, out var result))
				{
					item = System.Math.Max(0, result);
				}
				else if (array2[1] == "share" && array2.Length == 4 && System.Enum.TryParse<BudgetType>(array2[2], out result2) && float.TryParse(array2[3], NumberStyles.Float, Inv, out result3))
				{
					(dictionary ?? (dictionary = new System.Collections.Generic.Dictionary<BudgetType, float>()))[result2] = result3;
				}
			}
		}
		return (Kept: item, Shares: dictionary);
	}

	private static void WriteBudgetOf(string team, int kept, System.Collections.Generic.Dictionary<BudgetType, float> shares)
	{
		string text = BudgetPath();
		if (text == null)
		{
			return;
		}
		bool flag = File.Exists(text);
		if (!flag && kept == 0 && shares == null)
		{
			return;
		}
		System.Collections.Generic.List<string> list = (flag ? (from l in File.ReadAllLines(text)
			where l.Length > 0 && !l.StartsWith(team + "\t", System.StringComparison.Ordinal)
			select l).ToList() : new System.Collections.Generic.List<string>());
		list.Add(team + "\tkept\t" + kept.ToString(Inv));
		if (shares != null)
		{
			foreach (System.Collections.Generic.KeyValuePair<BudgetType, float> share in shares)
			{
				list.Add($"{team}\tshare\t{share.Key}\t{share.Value.ToString("0.####", Inv)}");
			}
		}
		System.Collections.Generic.IEnumerable<string> values = from x in list.Select((string l, int i) => (Line: l, At: i)).OrderBy<(string, int), string>(((string Line, int At) x) => x.Line.Split('\t')[0], System.StringComparer.Ordinal).ThenBy<(string, int), int>(((string Line, int At) x) => x.At)
			select x.Item1;
		string text2 = string.Join("\n", values) + "\n";
		if (!flag || !(File.ReadAllText(text) == text2))
		{
			Directory.CreateDirectory(Path.GetDirectoryName(text));
			File.WriteAllText(text, text2);
		}
	}

	private static void FindPerHumanCoreBuy(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		CoreBuyForEveryone = false;
		_cbPerHuman = false;
		_bidOf.Clear();
		_cbOthersDay = default(System.DateTime);
		System.Type type = T("CoreBuyout");
		_cbBidType = type?.GetNestedType("Bid", BindingFlags.Public | BindingFlags.NonPublic);
		_cbBid = type?.GetField("_bid", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbSlot = type?.GetField("_slot", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbFrame = type?.GetField("_frame", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbSeller = type?.GetField("_seller", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbFee = type?.GetField("_fee", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbPremium = type?.GetField("_premium", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbAskPct = type?.GetField("_askPct", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbAskAmt = type?.GetField("_askAmt", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbValue = type?.GetField("_value", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbCanSend = type?.GetField("_canSend", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbRoot = type?.GetField("_root", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_cbLoad = M("CoreBuyout.Load/1");
		_cbTick = M("CoreBuyout.Tick/0");
		_cbTickWindow = M("CoreBuyout.TickWindow/0");
		_cbTicked = M("CoreBuyout.Ticked/0");
		_cbChance = M("CoreBuyout.Chance/3");
		_cbHash = M("CoreBuyout.Hash/1");
		_cbWage = M("CoreBuyout.WageWithUs/1");
		_cbClose = M("CoreBuyout.Close/0");
		MethodInfo methodInfo = M("CoreBuyout.Save/0");
		MethodInfo methodInfo2 = M("CoreBuyout.Send/0");
		MethodInfo methodInfo3 = M("CoreBuyout.Confirm/1");
		MethodInfo methodInfo4 = M("CoreBuyout.Withdraw/1");
		if (new object[25]
		{
			_cbBidType,
			_cbBid,
			_cbSlot,
			_cbFrame,
			_cbSeller,
			_cbFee,
			_cbPremium,
			_cbAskPct,
			_cbAskAmt,
			_cbValue,
			_cbCanSend,
			_cbRoot,
			_cbLoad,
			_cbTick,
			_cbTickWindow,
			_cbTicked,
			_cbChance,
			_cbHash,
			_cbWage,
			_cbClose,
			methodInfo,
			methodInfo2,
			methodInfo3,
			methodInfo4,
			StateDir()
		}.Any((object p) => p == null) || BidFields.Any((string f) => _cbBidType.GetField(f) == null))
		{
			missing.Add("CoreBuyout (per player): core buyouts stay off in a shared career");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "CoreBuySaveAllowed"));
			harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "BeforeCoreBuySend"));
			if (!ActionCapture.Watch(harmony, AccessTools.Method(typeof(Iamgri), "CoreBuySend"), hostOrdered: true) || !ActionCapture.Watch(harmony, methodInfo3, hostOrdered: true) || !ActionCapture.Watch(harmony, methodInfo4, hostOrdered: true))
			{
				missing.Add("CoreBuyout (per player): its buttons couldn't be watched");
			}
			else
			{
				CoreBuyForEveryone = true;
			}
		}
		catch (System.Exception ex)
		{
			missing.Add("CoreBuyout (per player): " + ex.GetBaseException().Message);
		}
	}

	private static bool CoreBuySaveAllowed()
	{
		if (_cbPerHuman && Session.Active && Context.Current != null)
		{
			return Context.Current.IsAnchor;
		}
		return true;
	}

	private static void CoreBuyLeaving(Human h)
	{
		if (!_cbPerHuman || h == null)
		{
			return;
		}
		try
		{
			_bidOf[h.TeamId] = _cbBid.GetValue(null);
		}
		catch (System.Exception ex)
		{
			Complain("core buyout (leaving)", ex.GetBaseException().Message);
		}
	}

	private static void CoreBuyEntering(Human h)
	{
		if (!_cbPerHuman || h == null)
		{
			return;
		}
		try
		{
			_cbBid.SetValue(null, _bidOf.TryGetValue(h.TeamId, out var value) ? value : null);
		}
		catch (System.Exception ex)
		{
			Complain("core buyout (entering)", ex.GetBaseException().Message);
		}
	}

	private static void StartPerHumanCoreBuy()
	{
		if (!CoreBuyForEveryone || Session.Anchor == null)
		{
			return;
		}
		_cbPerHuman = false;
		_bidOf.Clear();
		_cbOthersDay = default(System.DateTime);
		try
		{
			using (Context.Enter(Session.Anchor))
			{
				_cbSlot.SetValue(null, null);
				_cbLoad.Invoke(null, new object[1] { SlotController.CurrentSlot });
				System.Collections.Generic.Dictionary<string, object> dictionary = ReadBids();
				foreach (Human human in Session.Humans)
				{
					if (!human.IsAnchor)
					{
						_bidOf[human.TeamId] = (dictionary.TryGetValue(human.TeamId, out var value) ? value : null);
					}
				}
				_cbPerHuman = true;
			}
			MpLog.Event("iamgri", "core buyout: each player's own offer (" + string.Join(", ", Session.Humans.Select((Human h) => h.TeamId + " " + ((BidOf(h) == null) ? "none" : "1"))) + ")");
		}
		catch (System.Exception ex)
		{
			Complain("core buyouts at the session start", ex.GetBaseException().Message);
			_cbPerHuman = false;
		}
	}

	private static object BidOf(Human h)
	{
		if (h != Context.Current)
		{
			if (!_bidOf.TryGetValue(h.TeamId, out var value))
			{
				return null;
			}
			return value;
		}
		return _cbBid.GetValue(null);
	}

	private static void CoreBuyForTheOthers(string tickName)
	{
		if (tickName != "CoreBuyout.Tick" || !_cbPerHuman || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		System.DateTime date;
		try
		{
			date = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
		}
		catch
		{
			return;
		}
		if (date == _cbOthersDay)
		{
			return;
		}
		_cbOthersDay = date;
		try
		{
			string text = StateOf(BidOf(Session.Anchor));
			if (text != _anchorCbState && _anchorCbState != null)
			{
				MpLog.Event("iamgri", $"core buyout: {Session.Anchor.TeamId} {_anchorCbState} -> {text}");
			}
			_anchorCbState = text;
		}
		catch
		{
		}
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor || BidOf(human) == null)
			{
				continue;
			}
			try
			{
				using (Context.Enter(human))
				{
					string text2 = TestCoreBuyState();
					_cbFrame.SetValue(null, 30);
					_cbTick.Invoke(null, null);
					string text3 = TestCoreBuyState();
					if (text3 != text2)
					{
						MpLog.Event("iamgri", $"core buyout: {human.TeamId} {text2} -> {text3}");
					}
				}
			}
			catch (System.Exception ex)
			{
				Complain("core buyout for " + human.TeamId, ex.GetBaseException().Message);
			}
		}
	}

	internal static void CoreBuyWindowTick()
	{
		if (!_cbPerHuman || !Session.Active || _cbRoot == null)
		{
			return;
		}
		try
		{
			if (_cbRoot.GetValue(null) != null)
			{
				_cbTickWindow.Invoke(null, null);
			}
		}
		catch (System.Exception ex)
		{
			Complain("core buyout window", ex.GetBaseException().Message);
		}
	}

	private static bool BeforeCoreBuySend()
	{
		if (!_cbPerHuman || !Session.Active)
		{
			return true;
		}
		try
		{
			if (!(bool)_cbCanSend.GetValue(null) || _cbBid.GetValue(null) != null)
			{
				return false;
			}
			if (!(_cbSeller.GetValue(null) is DataTeam dataTeam))
			{
				return false;
			}
			System.Collections.Generic.List<string> list = ((_cbTicked.Invoke(null, null) is IEnumerable source) ? (from DataPlayer p in source
				select p.Id).ToList() : null) ?? new System.Collections.Generic.List<string>();
			long num = System.Convert.ToInt64(_cbFee.GetValue(null));
			if (list.Count < 3 || num <= 0)
			{
				return false;
			}
			CoreBuySend(dataTeam.Id, string.Join(",", list), num.ToString(Inv), System.Convert.ToInt32(_cbPremium.GetValue(null)), System.Convert.ToInt32(_cbAskPct.GetValue(null)), System.Convert.ToInt64(_cbAskAmt.GetValue(null)).ToString(Inv), System.Convert.ToInt64(_cbValue.GetValue(null)).ToString(Inv));
			_cbClose.Invoke(null, null);
		}
		catch (System.Exception ex)
		{
			Complain("core buyout send", ex.GetBaseException().Message);
		}
		return false;
	}

	public static void CoreBuySend(string seller, string ids, string fee, int premium, int askPct, string askAmt, string value)
	{
		if (!_cbPerHuman || _cbBid.GetValue(null) != null || DataBase<DataTeams, DataTeam>.Get(seller) == null)
		{
			return;
		}
		long num = long.Parse(fee, Inv);
		long num2 = long.Parse(askAmt, Inv);
		long num3 = long.Parse(value, Inv);
		System.DateTime date = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
		object bid = System.Activator.CreateInstance(_cbBidType, nonPublic: true);
		Set("Seller", seller);
		Set("Made", date);
		Set("Fee", num);
		Set("Premium", premium);
		System.Collections.Generic.List<string> list = ids.Split(',', System.StringSplitOptions.RemoveEmptyEntries).ToList();
		Set("Ids", list);
		System.Collections.Generic.Dictionary<string, int> dictionary = (System.Collections.Generic.Dictionary<string, int>)_cbBidType.GetField("Wages").GetValue(bid);
		foreach (string item in list)
		{
			DataPlayer dataPlayer = DataBase<DataPlayers, DataPlayer>.Get(item);
			if (dataPlayer != null)
			{
				dictionary[item] = (int)_cbWage.Invoke(null, new object[1] { dataPlayer });
			}
		}
		Set("Ask", askPct);
		Set("AskAmt", num2);
		Set("Chance", (int)_cbChance.Invoke(null, new object[3] { num, num2, num3 }));
		string text = seller + "-" + date.ToString("yyyyMMdd", Inv);
		Set("Key", text);
		uint num4 = (uint)_cbHash.Invoke(null, new object[1] { SlotController.CurrentSlot + "|due|" + text });
		Set("Due", date.AddDays((int)(1 + num4 % 3)));
		_cbBid.SetValue(null, bid);
		if (_cbSlot.GetValue(null) == null)
		{
			_cbSlot.SetValue(null, SlotController.CurrentSlot);
		}
		if (Context.Current == null || Context.Current.IsAnchor)
		{
			M("CoreBuyout.Save/0")?.Invoke(null, null);
		}
		MpLog.Event("iamgri", $"core buyout: {Context.Current?.TeamId} offered {fee} for {list.Count} of {seller}'s players");
		void Set(string f, object v)
		{
			_cbBidType.GetField(f).SetValue(bid, v);
		}
	}

	public static string TestCoreBuyOffer(long fee)
	{
		if (!_cbPerHuman || Context.Current == null)
		{
			return "core buyouts aren't on for every player";
		}
		if (_cbBid.GetValue(null) != null)
		{
			return "an offer is already out";
		}
		MethodInfo methodInfo = M("CoreBuyout.Shown/1");
		Il2CppSystem.Collections.Generic.List<DataTeam> list = DataBase<DataTeams, DataTeam>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataTeam>>();
		System.Collections.Generic.List<DataTeam> list2 = new System.Collections.Generic.List<DataTeam>();
		int num = 0;
		while (list != null && num < list.Count)
		{
			if (list[num] != null)
			{
				list2.Add(list[num]);
			}
			num++;
		}
		foreach (DataTeam item in list2.OrderBy<DataTeam, string>((DataTeam x) => x.Id, System.StringComparer.Ordinal))
		{
			if (Session.OwnerOfTeam(item) != null || !(bool)methodInfo.Invoke(null, new object[1] { item }))
			{
				continue;
			}
			Il2CppSystem.Collections.Generic.List<DataPlayer> mainSquadPlayers = item.GetMainSquadPlayers();
			System.Collections.Generic.List<string> list3 = new System.Collections.Generic.List<string>();
			int num2 = 0;
			while (mainSquadPlayers != null && num2 < mainSquadPlayers.Count && list3.Count < 3)
			{
				if (mainSquadPlayers[num2] != null && !mainSquadPlayers[num2].Retired)
				{
					list3.Add(mainSquadPlayers[num2].Id);
				}
				num2++;
			}
			if (list3.Count >= 3)
			{
				CoreBuySend(item.Id, string.Join(",", list3), fee.ToString(Inv), 10, 10, (fee / 2).ToString(Inv), (fee / 2).ToString(Inv));
				return $"offered {fee} to {item.Id} for {string.Join(", ", list3)}";
			}
		}
		return "no club to buy from";
	}

	public static string TestCoreBuyConfirm()
	{
		if (!_cbPerHuman)
		{
			return null;
		}
		MethodInfo methodInfo = M("CoreBuyout.Read/1");
		MethodInfo methodInfo2 = M("CoreBuyout.Open/1");
		MethodInfo methodInfo3 = M("CoreBuyout.Confirm/1");
		Il2CppSystem.Collections.Generic.List<DataEmail> emails = DataEmails.Emails;
		int num = 0;
		while (emails != null && num < emails.Count)
		{
			DataEmail dataEmail = emails[num];
			object obj = ((dataEmail == null) ? null : methodInfo.Invoke(null, new object[1] { dataEmail }));
			if (obj != null && (bool)methodInfo2.Invoke(null, new object[1] { obj }))
			{
				methodInfo3.Invoke(null, new object[1] { dataEmail });
				return "confirmed the accepted offer in email " + num;
			}
			num++;
		}
		return null;
	}

	public static string TestCoreBuyState()
	{
		if (_cbPerHuman)
		{
			return StateOf(_cbBid.GetValue(null));
		}
		return "off";
	}

	private static string StateOf(object b)
	{
		if (b == null)
		{
			return "none";
		}
		return $"{G("Seller")} {G("State")} fee {G("Fee")} chance {G("Chance")} due {(System.DateTime)G("Due"):yyyy-MM-dd}";
		object G(string f)
		{
			return _cbBidType.GetField(f).GetValue(b);
		}
	}

	private static string CoreBuyPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("corebuy-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".tsv"));
	}

	internal static void SaveHumanCoreBuys()
	{
		if (!_cbPerHuman || !Session.Active)
		{
			return;
		}
		string text = CoreBuyPath();
		if (text == null)
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (Human item in Session.Humans.OrderBy<Human, string>((Human x) => x.TeamId, System.StringComparer.Ordinal))
			{
				if (item.IsAnchor)
				{
					continue;
				}
				object b = BidOf(item);
				if (b != null)
				{
					System.Collections.Generic.Dictionary<string, int> source = (System.Collections.Generic.Dictionary<string, int>)G("Wages");
					list.Add(string.Join("\t", item.TeamId, (string)G("Key"), (string)G("Seller"), (string)G("State"), (((string)G("Why")) ?? "").Replace('\t', ' ').Replace('\n', ' '), string.Join(",", (System.Collections.Generic.List<string>)G("Ids")), string.Join(",", source.OrderBy<System.Collections.Generic.KeyValuePair<string, int>, string>((System.Collections.Generic.KeyValuePair<string, int> kv) => kv.Key, System.StringComparer.Ordinal).Select(delegate(System.Collections.Generic.KeyValuePair<string, int> kv)
					{
						System.Collections.Generic.KeyValuePair<string, int> keyValuePair = kv;
						string key = keyValuePair.Key;
						keyValuePair = kv;
						return key + ":" + keyValuePair.Value.ToString(Inv);
					})), ((long)G("Fee")).ToString(Inv), ((int)G("Premium")).ToString(Inv), ((int)G("Ask")).ToString(Inv), ((int)G("Chance")).ToString(Inv), ((long)G("AskAmt")).ToString(Inv), D("Made"), D("Due"), D("Answered")));
				}
				string D(string f)
				{
					return ((System.DateTime)G(f)).ToString("yyyy-MM-dd", Inv);
				}
				object G(string f)
				{
					return _cbBidType.GetField(f).GetValue(b);
				}
			}
			string text2 = string.Join("\n", list) + "\n";
			if (File.Exists(text) && File.ReadAllText(text) == text2)
			{
				return;
			}
			if (list.Count == 0)
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			else
			{
				File.WriteAllText(text, text2);
			}
		}
		catch (System.Exception ex)
		{
			Complain("core buyout file", ex.GetBaseException().Message);
		}
	}

	private static System.Collections.Generic.Dictionary<string, object> ReadBids()
	{
		System.Collections.Generic.Dictionary<string, object> dictionary = new System.Collections.Generic.Dictionary<string, object>(System.StringComparer.Ordinal);
		string text = CoreBuyPath();
		if (text == null || !File.Exists(text))
		{
			return dictionary;
		}
		string[] array = File.ReadAllLines(text);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length != 15)
			{
				continue;
			}
			try
			{
				object bid = System.Activator.CreateInstance(_cbBidType, nonPublic: true);
				Set("Key", array2[1]);
				Set("Seller", array2[2]);
				Set("State", array2[3]);
				Set("Why", array2[4]);
				Set("Ids", array2[5].Split(',', System.StringSplitOptions.RemoveEmptyEntries).ToList());
				System.Collections.Generic.Dictionary<string, int> dictionary2 = (System.Collections.Generic.Dictionary<string, int>)_cbBidType.GetField("Wages").GetValue(bid);
				string[] array3 = array2[6].Split(',', System.StringSplitOptions.RemoveEmptyEntries);
				foreach (string text2 in array3)
				{
					int num = text2.LastIndexOf(':');
					if (num > 0 && int.TryParse(text2.Substring(num + 1), NumberStyles.Integer, Inv, out var result))
					{
						dictionary2[text2.Substring(0, num)] = result;
					}
				}
				Set("Fee", long.Parse(array2[7], Inv));
				Set("Premium", int.Parse(array2[8], Inv));
				Set("Ask", int.Parse(array2[9], Inv));
				Set("Chance", int.Parse(array2[10], Inv));
				Set("AskAmt", long.Parse(array2[11], Inv));
				Set("Made", Day(array2[12]));
				Set("Due", Day(array2[13]));
				Set("Answered", Day(array2[14]));
				dictionary[array2[0]] = bid;
				void Set(string f, object v)
				{
					_cbBidType.GetField(f).SetValue(bid, v);
				}
			}
			catch (System.Exception ex)
			{
				Complain("core buyout file line", ex.GetBaseException().Message);
			}
		}
		return dictionary;
		static System.DateTime Day(string s)
		{
			if (!System.DateTime.TryParseExact(s, "yyyy-MM-dd", Inv, DateTimeStyles.None, out var result2))
			{
				return default(System.DateTime);
			}
			return result2;
		}
	}

	private static System.Collections.Generic.HashSet<string> ArgSet(string name)
	{
		string[] commandLineArgs = System.Environment.GetCommandLineArgs();
		int num = System.Array.IndexOf(commandLineArgs, name);
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
		if (num >= 0 && num + 1 < commandLineArgs.Length)
		{
			string[] array = commandLineArgs[num + 1].Split(',');
			foreach (string text in array)
			{
				if (text.Length > 0)
				{
					hashSet.Add(text.Trim());
				}
			}
		}
		return hashSet;
	}

	internal static void MemCheck(string phase)
	{
		if (!MemCheckOn || !Installed || !Session.Active)
		{
			return;
		}
		System.DateTime utcNow = System.DateTime.UtcNow;
		try
		{
			if (_memFields == null)
			{
				_memFields = new System.Collections.Generic.List<FieldInfo>();
				System.Type[] types = Core.GetTypes();
				foreach (System.Type type in types)
				{
					if (type.Name.IndexOf('<') >= 0 || type.IsGenericTypeDefinition)
					{
						continue;
					}
					FieldInfo[] fields = type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (FieldInfo fieldInfo in fields)
					{
						if (!fieldInfo.IsLiteral && fieldInfo.Name.IndexOf('<') < 0 && !typeof(System.Delegate).IsAssignableFrom(fieldInfo.FieldType))
						{
							_memFields.Add(fieldInfo);
						}
					}
				}
				_memFields.Sort((FieldInfo a, FieldInfo b) => string.CompareOrdinal(Name(a), Name(b)));
			}
			_ids = Ids();
			System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.Ordinal);
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(_memFields.Count + 4);
			StringBuilder stringBuilder = new StringBuilder();
			foreach (FieldInfo memField in _memFields)
			{
				string text = (memField.DeclaringType.FullName ?? memField.DeclaringType.Name) + "." + memField.Name;
				string text2;
				try
				{
					StringBuilder stringBuilder2 = new StringBuilder();
					Fingerprint(stringBuilder2, memField.GetValue(null), 0, new System.Collections.Generic.HashSet<object>(ReferenceEqualityComparer.Instance));
					text2 = stringBuilder2.ToString();
				}
				catch (System.Exception ex)
				{
					text2 = "!" + ex.GetBaseException().GetType().Name;
				}
				string text3 = (dictionary[text] = Fnv(text2));
				string value = text3;
				list.Add($"{text} | {text2.Length} | {value}");
				if (MemDump.Contains(text) || MemDump.Contains(memField.DeclaringType.Name + "." + memField.Name))
				{
					stringBuilder.Append(text).Append(" = ").Append(text2)
						.Append('\n');
				}
			}
			Il2CppSystem.DateTime currentDate = GlobalValues.CurrentDate;
			string text5 = $"{currentDate.Year:D4}-{currentDate.Month:D2}-{currentDate.Day:D2}";
			string text6 = Path.Combine(Paths.BepInExRootPath, "DeterminismTest", "iamgri-mem");
			Directory.CreateDirectory(text6);
			if (phase == "start")
			{
				WriteGz(Path.Combine(text6, text5 + ".txt.gz"), list);
				if (stringBuilder.Length > 0)
				{
					File.WriteAllText(Path.Combine(text6, text5 + "-dump.txt"), stringBuilder.ToString());
				}
				if (_memEnd != null)
				{
					System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
					foreach (System.Collections.Generic.KeyValuePair<string, string> item in dictionary)
					{
						if (_memEnd.TryGetValue(item.Key, out var value2) && value2 != item.Value)
						{
							list2.Add(item.Key);
						}
					}
					MpLog.Event("iamgri-mem-moved", (list2.Count == 0) ? "none" : string.Join(" ", list2));
				}
			}
			else
			{
				_memEnd = dictionary;
				WriteGz(Path.Combine(text6, text5 + "-end.txt.gz"), list);
				if (stringBuilder.Length > 0)
				{
					File.WriteAllText(Path.Combine(text6, text5 + "-end-dump.txt"), stringBuilder.ToString());
				}
				System.Collections.Generic.HashSet<string> hashSet = ArgSet("-mp-iamgri-mempoke");
				if (MpGame.ActiveMode == "join" && hashSet.Contains(MpLog.Day.ToString(CultureInfo.InvariantCulture)) && T("ClubPlan")?.GetField("_won", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) is System.Collections.Generic.HashSet<string> hashSet2)
				{
					lock (hashSet2)
					{
						hashSet2.Add("memcheck-poke");
					}
					MpLog.Event("iamgri-mem", $"day {MpLog.Day}: poked ClubPlan._won on this PC only");
				}
			}
			MpLog.Event("iamgri-mem", $"{phase}: {list.Count} fields, {_ids.Count} ids, {(int)(System.DateTime.UtcNow - utcNow).TotalMilliseconds} ms");
		}
		catch (System.Exception ex2)
		{
			Complain("memory check", ex2.GetBaseException().Message);
		}
		finally
		{
			_ids = null;
		}
	}

	private static void WriteGz(string path, System.Collections.Generic.List<string> lines)
	{
		using FileStream stream = File.Create(path);
		using GZipStream stream2 = new GZipStream(stream, System.IO.Compression.CompressionLevel.Fastest);
		using StreamWriter streamWriter = new StreamWriter(stream2, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		foreach (string line in lines)
		{
			streamWriter.Write(line);
			streamWriter.Write('\n');
		}
	}

	private static System.Collections.Generic.Dictionary<System.IntPtr, string> Ids()
	{
		System.Collections.Generic.Dictionary<System.IntPtr, string> dictionary = new System.Collections.Generic.Dictionary<System.IntPtr, string>();
		try
		{
			Il2CppSystem.Collections.Generic.List<DataTeam> list = DataBase<DataTeams, DataTeam>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataTeam>>();
			int num = 0;
			while (list != null && num < list.Count)
			{
				DataTeam dataTeam = list[num];
				if (dataTeam != null)
				{
					dictionary[dataTeam.Pointer] = "t:" + dataTeam.Id;
				}
				num++;
			}
			Il2CppSystem.Collections.Generic.List<DataPlayer> list2 = DataBase<DataPlayers, DataPlayer>.List?.TryCast<Il2CppSystem.Collections.Generic.List<DataPlayer>>();
			int num2 = 0;
			while (list2 != null && num2 < list2.Count)
			{
				DataPlayer dataPlayer = list2[num2];
				if (dataPlayer != null)
				{
					dictionary[dataPlayer.Pointer] = "p:" + dataPlayer.Id;
				}
				num2++;
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static string Fnv(string s)
	{
		ulong num = 14695981039346656037uL;
		foreach (char c in s)
		{
			num ^= c;
			num *= 1099511628211L;
		}
		return num.ToString("X16");
	}

	private static void Fingerprint(StringBuilder sb, object v, int depth, System.Collections.Generic.HashSet<object> seen)
	{
		if (sb.Length > 400000)
		{
			sb.Append('…');
			return;
		}
		if (v == null)
		{
			sb.Append('∅');
			return;
		}
		System.Type type = v.GetType();
		if (!(v is string value))
		{
			if (!(v is float num))
			{
				if (!(v is double num2))
				{
					if (!(v is System.DateTime dateTime))
					{
						if (!(v is System.TimeSpan timeSpan))
						{
							if (!(v is System.IntPtr intPtr))
							{
								if (!(v is Il2CppObjectBase il2CppObjectBase))
								{
									if (!(v is System.Type) && !(v is MemberInfo) && !(v is Assembly) && !(v is Stopwatch) && !(v is Thread) && !(v is Task) && !(v is Regex) && !(v is CultureInfo) && !(v is System.Random) && !(v is Harmony) && !(v is Encoding))
									{
										if (v is ConfigEntryBase configEntryBase)
										{
											sb.Append("cfg:").Append(System.Convert.ToString(configEntryBase.BoxedValue, CultureInfo.InvariantCulture));
											return;
										}
										if (type.IsPrimitive || type.IsEnum || v is decimal)
										{
											sb.Append(System.Convert.ToString(v, CultureInfo.InvariantCulture));
											return;
										}
										if (typeof(UnityEngine.Object).IsAssignableFrom(type))
										{
											sb.Append("unity:").Append(type.Name);
											return;
										}
										if (depth >= 5)
										{
											sb.Append("deep:").Append(type.Name);
											return;
										}
										if (!type.IsValueType && !seen.Add(v))
										{
											sb.Append("seen:").Append(type.Name);
											return;
										}
										if (v is IDictionary dictionary)
										{
											System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
											try
											{
												lock (dictionary.SyncRoot)
												{
													foreach (DictionaryEntry item in dictionary)
													{
														StringBuilder stringBuilder = new StringBuilder();
														Fingerprint(stringBuilder, item.Key, depth + 1, seen);
														stringBuilder.Append('=');
														Fingerprint(stringBuilder, item.Value, depth + 1, seen);
														list.Add(stringBuilder.ToString());
														if (list.Count > 200000)
														{
															break;
														}
													}
												}
											}
											catch (System.Exception ex)
											{
												sb.Append("busy:").Append(ex.GetType().Name);
												return;
											}
											list.Sort(System.StringComparer.Ordinal);
											sb.Append('{').Append(list.Count).Append(':');
											foreach (string item2 in list)
											{
												sb.Append(item2).Append(';');
												if (sb.Length > 400000)
												{
													sb.Append('…');
													break;
												}
											}
											sb.Append('}');
											return;
										}
										if (v is IEnumerable enumerable)
										{
											System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
											try
											{
												foreach (object item3 in enumerable)
												{
													StringBuilder stringBuilder2 = new StringBuilder();
													Fingerprint(stringBuilder2, item3, depth + 1, seen);
													list2.Add(stringBuilder2.ToString());
													if (list2.Count > 200000)
													{
														break;
													}
												}
											}
											catch (System.Exception ex2)
											{
												sb.Append("busy:").Append(ex2.GetType().Name);
												return;
											}
											if (type.Name.IndexOf("Set", System.StringComparison.Ordinal) >= 0 || type.Name.StartsWith("Concurrent", System.StringComparison.Ordinal))
											{
												list2.Sort(System.StringComparer.Ordinal);
											}
											sb.Append('[').Append(list2.Count).Append(':');
											foreach (string item4 in list2)
											{
												sb.Append(item4).Append(',');
												if (sb.Length > 400000)
												{
													sb.Append('…');
													break;
												}
											}
											sb.Append(']');
											return;
										}
										FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
										System.Array.Sort(fields, (FieldInfo a, FieldInfo b) => string.CompareOrdinal(a.Name, b.Name));
										sb.Append(type.Name).Append('(');
										FieldInfo[] array = fields;
										foreach (FieldInfo fieldInfo in array)
										{
											if (!typeof(System.Delegate).IsAssignableFrom(fieldInfo.FieldType))
											{
												sb.Append(fieldInfo.Name).Append('=');
												object value2;
												try
												{
													value2 = fieldInfo.GetValue(v);
												}
												catch
												{
													sb.Append('!');
													continue;
												}
												Fingerprint(sb, value2, depth + 1, seen);
												sb.Append(' ');
											}
										}
										sb.Append(')');
									}
									else
									{
										sb.Append('#').Append(type.Name);
									}
								}
								else
								{
									System.IntPtr pointer;
									try
									{
										pointer = il2CppObjectBase.Pointer;
									}
									catch
									{
										sb.Append("il2?");
										return;
									}
									sb.Append((_ids != null && _ids.TryGetValue(pointer, out var value3)) ? value3 : ("il2:" + type.Name));
								}
							}
							else
							{
								string value5;
								string value4 = ((_ids == null || !_ids.TryGetValue(intPtr, out value5)) ? ((intPtr == System.IntPtr.Zero) ? "0" : "ptr?") : value5);
								sb.Append(value4);
							}
						}
						else
						{
							sb.Append('~').Append(timeSpan.Ticks);
						}
					}
					else
					{
						sb.Append('@').Append(dateTime.Ticks);
					}
				}
				else
				{
					sb.Append(num2.ToString("R", CultureInfo.InvariantCulture));
				}
			}
			else
			{
				sb.Append(num.ToString("R", CultureInfo.InvariantCulture));
			}
		}
		else
		{
			sb.Append('"').Append(value).Append('"');
		}
	}

	private static void FindPerHumanScouting(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		_scoutPerHuman = false;
		_scoutJobsOf.Clear();
		_scoutOthersDay = default(System.DateTime);
		System.Type type = T("ScoutKnow");
		_skJobs = type?.GetField("_jobs", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skScoutFrame = type?.GetField("_scoutFrame", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skMineFrame = type?.GetField("_mineFrame", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skSlot = type?.GetField("_slot", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skJobsDay = M("ScoutKnow.JobsDay/1");
		_skLoad = M("ScoutKnow.Load/0");
		MethodInfo methodInfo = M("ScoutKnow.Save/0");
		_jType = type?.GetNestedType("Job", BindingFlags.Public | BindingFlags.NonPublic);
		_jPlayer = _jType?.GetField("Player");
		_jScout = _jType?.GetField("Scout");
		_jStart = _jType?.GetField("Start");
		_jDue = _jType?.GetField("Due");
		if (_skJobs == null || !typeof(IList).IsAssignableFrom(_skJobs.FieldType) || _skJobsDay == null || _skLoad == null || methodInfo == null || _skSlot == null || _jPlayer == null || _jScout == null || _jStart == null || _jDue == null || StateDir() == null)
		{
			missing.Add("ScoutKnow (per player): scouting trips stay one list for the career");
			_skJobs = null;
			return;
		}
		harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "ScoutSaveAllowed"));
		MethodInfo methodInfo2 = M("ScoutKnow.FirstDay/1");
		_skCareerStart = M("ScoutKnow.CareerStart/0");
		_skOwn = M("ScoutKnow.Own/1");
		_rawDate = M("RawRead.DateField/3");
		if (methodInfo2 != null && _skCareerStart != null && _skOwn != null && _rawDate != null)
		{
			harmony.Patch(methodInfo2, new HarmonyMethod(typeof(Iamgri), "FriendOwnFirstDay"));
		}
		else
		{
			missing.Add("ScoutKnow.FirstDay (friends' own players)");
		}
		MethodInfo methodInfo3 = M("MailScoutJob.Send/2");
		if (methodInfo3 != null)
		{
			harmony.Patch(methodInfo3, null, new HarmonyMethod(typeof(Iamgri), "AfterScoutReport"));
		}
		FindPerHumanReports(type, missing);
	}

	private static void FindPerHumanReports(System.Type t, System.Collections.Generic.List<string> missing)
	{
		_reportsPerHuman = false;
		_reportsOf.Clear();
		_reportsShown = null;
		_skRecs = t?.GetField("_recs", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as IDictionary;
		_recReport = t?.GetNestedType("Rec", BindingFlags.Public | BindingFlags.NonPublic)?.GetField("Report");
		_skRecOf = M("ScoutKnow.RecOf/2");
		if (_skRecs == null || _recReport == null || _recReport.FieldType != typeof(System.DateTime) || _skRecOf == null)
		{
			missing.Add("ScoutKnow reports (per player): one player's scouting report counts for everyone");
			_skRecs = null;
		}
	}

	private static System.Collections.Generic.Dictionary<string, System.DateTime> ScanReports()
	{
		System.Collections.Generic.Dictionary<string, System.DateTime> dictionary = new System.Collections.Generic.Dictionary<string, System.DateTime>(System.StringComparer.Ordinal);
		foreach (DictionaryEntry skRec in _skRecs)
		{
			if (skRec.Value != null && skRec.Key is string key)
			{
				System.DateTime dateTime = (System.DateTime)_recReport.GetValue(skRec.Value);
				if (dateTime != default(System.DateTime))
				{
					dictionary[key] = dateTime;
				}
			}
		}
		return dictionary;
	}

	private static void NoteReports(Human h)
	{
		if (!_reportsPerHuman || h == null || _skRecs == null || _reportsShown != h.TeamId)
		{
			return;
		}
		try
		{
			_reportsOf[h.TeamId] = ScanReports();
		}
		catch (System.Exception ex)
		{
			Complain("scouting reports (leaving)", ex.GetBaseException().Message);
		}
	}

	private static void ShowReports(Human h)
	{
		if (!_reportsPerHuman || h == null || _skRecs == null || _reportsShown == h.TeamId)
		{
			return;
		}
		try
		{
			if (!_reportsOf.TryGetValue(h.TeamId, out var value))
			{
				System.Collections.Generic.Dictionary<string, System.DateTime> dictionary = (_reportsOf[h.TeamId] = new System.Collections.Generic.Dictionary<string, System.DateTime>(System.StringComparer.Ordinal));
				value = dictionary;
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(ScanReports().Keys);
			foreach (string key in value.Keys)
			{
				if (!_skRecs.Contains(key) || (System.DateTime)_recReport.GetValue(_skRecs[key]) == default(System.DateTime))
				{
					list.Add(key);
				}
			}
			foreach (string item in list)
			{
				System.DateTime value2;
				System.DateTime dateTime = (value.TryGetValue(item, out value2) ? value2 : default(System.DateTime));
				object obj = (_skRecs.Contains(item) ? _skRecs[item] : null);
				if (obj == null)
				{
					if (dateTime == default(System.DateTime))
					{
						continue;
					}
					obj = _skRecOf.Invoke(null, new object[2] { item, true });
				}
				if ((System.DateTime)_recReport.GetValue(obj) != dateTime)
				{
					_recReport.SetValue(obj, dateTime);
				}
			}
			_reportsShown = h.TeamId;
		}
		catch (System.Exception ex)
		{
			Complain("scouting reports (entering)", ex.GetBaseException().Message);
		}
	}

	private static void StartPerHumanReports()
	{
		if (_skRecs == null || Session.Anchor == null)
		{
			return;
		}
		System.Collections.Generic.Dictionary<string, System.DateTime> dictionary = ScanReports();
		_reportsOf.Clear();
		_reportsOf[Session.Anchor.TeamId] = dictionary;
		bool hadFile;
		System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>> dictionary2 = ReadReports(out hadFile);
		foreach (Human human in Session.Humans)
		{
			if (!human.IsAnchor)
			{
				System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>> reportsOf = _reportsOf;
				string teamId = human.TeamId;
				System.Collections.Generic.Dictionary<string, System.DateTime> value2;
				System.Collections.Generic.Dictionary<string, System.DateTime> value = ((!hadFile) ? new System.Collections.Generic.Dictionary<string, System.DateTime>(dictionary, System.StringComparer.Ordinal) : (dictionary2.TryGetValue(human.TeamId, out value2) ? value2 : new System.Collections.Generic.Dictionary<string, System.DateTime>(System.StringComparer.Ordinal)));
				reportsOf[teamId] = value;
			}
		}
		_reportsShown = Session.Anchor.TeamId;
		_reportsPerHuman = true;
		MpLog.Event("iamgri", $"scouting reports: each player's own{(hadFile ? "" : " (first time: everyone keeps the career's)")} ({string.Join(", ", Session.Humans.Select((Human h) => h.TeamId + " " + _reportsOf[h.TeamId].Count))})");
	}

	private static string ReportsPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("scoutreports-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".tsv"));
	}

	private static System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>> ReadReports(out bool hadFile)
	{
		System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>> dictionary = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.DateTime>>(System.StringComparer.Ordinal);
		string text = ReportsPath();
		hadFile = text != null && File.Exists(text);
		if (!hadFile)
		{
			return dictionary;
		}
		string[] array = File.ReadAllLines(text);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length == 3 && long.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				if (!dictionary.TryGetValue(array2[0], out var value))
				{
					System.Collections.Generic.Dictionary<string, System.DateTime> dictionary2 = (dictionary[array2[0]] = new System.Collections.Generic.Dictionary<string, System.DateTime>(System.StringComparer.Ordinal));
					value = dictionary2;
				}
				value[array2[1]] = new System.DateTime(result);
			}
		}
		return dictionary;
	}

	private static void SaveHumanReports()
	{
		if (!_reportsPerHuman || !Session.Active)
		{
			return;
		}
		string text = ReportsPath();
		if (text == null)
		{
			return;
		}
		try
		{
			NoteReports(Context.Current);
			StringBuilder stringBuilder = new StringBuilder("#v1\n");
			foreach (Human item in Session.Humans.OrderBy<Human, string>((Human x) => x.TeamId, System.StringComparer.Ordinal))
			{
				if (item.IsAnchor || !_reportsOf.TryGetValue(item.TeamId, out var value))
				{
					continue;
				}
				foreach (System.Collections.Generic.KeyValuePair<string, System.DateTime> item2 in value.OrderBy<System.Collections.Generic.KeyValuePair<string, System.DateTime>, string>((System.Collections.Generic.KeyValuePair<string, System.DateTime> k) => k.Key, System.StringComparer.Ordinal))
				{
					stringBuilder.Append(item.TeamId).Append('\t').Append(item2.Key)
						.Append('\t')
						.Append(item2.Value.Ticks.ToString(CultureInfo.InvariantCulture))
						.Append('\n');
				}
			}
			string text2 = stringBuilder.ToString();
			if (!File.Exists(text) || !(File.ReadAllText(text) == text2))
			{
				File.WriteAllText(text, text2);
			}
		}
		catch (System.Exception ex)
		{
			Complain("scouting reports file", ex.GetBaseException().Message);
		}
	}

	private static bool FriendOwnFirstDay(DataPlayer __0, ref System.DateTime __result)
	{
		if (!Session.Active || __0 == null || Context.Current == null || Context.Current.IsAnchor)
		{
			return true;
		}
		try
		{
			if (!(bool)_skOwn.Invoke(null, new object[1] { __0 }))
			{
				return true;
			}
			System.DateTime dateTime = (System.DateTime)_skCareerStart.Invoke(null, null);
			System.DateTime dateTime2 = default(System.DateTime);
			bool flag = false;
			string[] array = new string[2] { "JoinDate", "<JoinDate>k__BackingField" };
			foreach (string text in array)
			{
				object[] array2 = new object[3] { __0, text, null };
				if ((bool)_rawDate.Invoke(null, array2))
				{
					dateTime2 = (System.DateTime)array2[2];
					flag = true;
					break;
				}
			}
			flag = flag && dateTime2.Year >= 1900;
			__result = ((!flag || dateTime2.Date <= dateTime) ? ((dateTime == System.DateTime.MinValue) ? new System.DateTime(2000, 1, 1) : dateTime).AddDays(-30.0) : dateTime2.Date);
			return false;
		}
		catch
		{
			return true;
		}
	}

	private static void AfterScoutReport(DataPlayer __0)
	{
		if (Session.Active)
		{
			string text = "?";
			try
			{
				text = __0?.Nick ?? "?";
			}
			catch
			{
			}
			MpLog.Event("iamgri-scout-report", text + " to " + (Context.Current?.TeamId ?? "?") + "'s inbox");
		}
	}

	private static bool ScoutSaveAllowed()
	{
		if (_scoutPerHuman && Session.Active && Context.Current != null)
		{
			return Context.Current.IsAnchor;
		}
		return true;
	}

	internal static void LeavingHuman(Human h)
	{
		CoreBuyLeaving(h);
		NoteReports(h);
		PackLeaving(h);
		if (!_scoutPerHuman || h == null || _skJobs == null)
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<object> list = new System.Collections.Generic.List<object>();
			foreach (object item in (IList)_skJobs.GetValue(null))
			{
				list.Add(item);
			}
			_scoutJobsOf[h.TeamId] = list;
		}
		catch (System.Exception ex)
		{
			Complain("scouting list (leaving)", ex.GetBaseException().Message);
		}
	}

	internal static void EnteringHuman(Human h)
	{
		CoreBuyEntering(h);
		ShowReports(h);
		PackEntering(h);
		if (!_scoutPerHuman || h == null || _skJobs == null)
		{
			return;
		}
		try
		{
			IList list = (IList)_skJobs.GetValue(null);
			list.Clear();
			if (_scoutJobsOf.TryGetValue(h.TeamId, out var value))
			{
				foreach (object item in value)
				{
					list.Add(item);
				}
			}
			_skScoutFrame?.SetValue(null, -1);
			_skMineFrame?.SetValue(null, -1);
		}
		catch (System.Exception ex)
		{
			Complain("scouting list (entering)", ex.GetBaseException().Message);
		}
	}

	private static void StartPerHumanScouting()
	{
		if (_skJobs == null || Session.Anchor == null)
		{
			return;
		}
		_scoutPerHuman = false;
		_scoutJobsOf.Clear();
		_reportsPerHuman = false;
		_reportsShown = null;
		try
		{
			using (Context.Enter(Session.Anchor))
			{
				_skSlot.SetValue(null, null);
				_skLoad.Invoke(null, null);
				System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>> dictionary = ReadScoutJobs();
				foreach (Human human in Session.Humans)
				{
					if (!human.IsAnchor)
					{
						_scoutJobsOf[human.TeamId] = (dictionary.TryGetValue(human.TeamId, out var value) ? value : new System.Collections.Generic.List<object>());
					}
				}
				_scoutPerHuman = true;
				try
				{
					StartPerHumanReports();
				}
				catch (System.Exception ex)
				{
					Complain("scouting reports at the session start", ex.GetBaseException().Message);
					_reportsPerHuman = false;
				}
				StartPerHumanPackages();
			}
			MpLog.Event("iamgri", "scouting: each player's own list (" + string.Join(", ", Session.Humans.Select((Human h) => h.TeamId + " " + JobsOf(h).Count)) + ")");
		}
		catch (System.Exception ex2)
		{
			Complain("scouting lists at the session start", ex2.GetBaseException().Message);
			_scoutPerHuman = false;
		}
	}

	private static System.Collections.Generic.List<object> JobsOf(Human h)
	{
		if (h == Context.Current)
		{
			System.Collections.Generic.List<object> list = new System.Collections.Generic.List<object>();
			{
				foreach (object item in (IList)_skJobs.GetValue(null))
				{
					list.Add(item);
				}
				return list;
			}
		}
		if (!_scoutJobsOf.TryGetValue(h.TeamId, out var value))
		{
			return new System.Collections.Generic.List<object>();
		}
		return value;
	}

	private static void ScoutJobsForTheOthers(string tickName)
	{
		if (tickName != "ScoutKnow.Tick" || !_scoutPerHuman || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		System.DateTime date;
		try
		{
			date = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
		}
		catch
		{
			return;
		}
		if (date == _scoutOthersDay)
		{
			return;
		}
		_scoutOthersDay = date;
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor)
			{
				continue;
			}
			try
			{
				using (Context.Enter(human))
				{
					_skJobsDay.Invoke(null, new object[1] { date });
				}
			}
			catch (System.Exception ex)
			{
				Complain("scouting trips for " + human.TeamId, ex.GetBaseException().Message);
			}
		}
	}

	private static string ScoutJobsPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("scoutjobs-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".tsv"));
	}

	internal static void SaveHumanScouting()
	{
		SaveHumanReports();
		SaveHumanPacks();
		if (!_scoutPerHuman || !Session.Active)
		{
			return;
		}
		string text = ScoutJobsPath();
		if (text == null)
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (Human item in Session.Humans.OrderBy<Human, string>((Human x) => x.TeamId, System.StringComparer.Ordinal))
			{
				if (item.IsAnchor)
				{
					continue;
				}
				foreach (object item2 in JobsOf(item))
				{
					list.Add(string.Join("\t", item.TeamId, (string)_jPlayer.GetValue(item2), ((string)_jScout.GetValue(item2)) ?? "-", ((System.DateTime)_jStart.GetValue(item2)).Ticks.ToString(CultureInfo.InvariantCulture), ((System.DateTime)_jDue.GetValue(item2)).Ticks.ToString(CultureInfo.InvariantCulture)));
				}
			}
			string text2 = string.Join("\n", list) + "\n";
			if ((!File.Exists(text) || !(File.ReadAllText(text) == text2)) && (list.Count != 0 || File.Exists(text)))
			{
				File.WriteAllText(text, text2);
			}
		}
		catch (System.Exception ex)
		{
			Complain("scouting lists file", ex.GetBaseException().Message);
		}
	}

	private static System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>> ReadScoutJobs()
	{
		System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>> dictionary = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object>>(System.StringComparer.Ordinal);
		string text = ScoutJobsPath();
		if (text == null || !File.Exists(text))
		{
			return dictionary;
		}
		string[] array = File.ReadAllLines(text);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length == 5 && long.TryParse(array2[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && long.TryParse(array2[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
			{
				object obj = System.Activator.CreateInstance(_jType, nonPublic: true);
				_jPlayer.SetValue(obj, array2[1]);
				_jScout.SetValue(obj, (array2[2] == "-") ? null : array2[2]);
				_jStart.SetValue(obj, new System.DateTime(result));
				_jDue.SetValue(obj, new System.DateTime(result2));
				if (!dictionary.TryGetValue(array2[0], out var value))
				{
					System.Collections.Generic.List<object> list = (dictionary[array2[0]] = new System.Collections.Generic.List<object>());
					value = list;
				}
				value.Add(obj);
			}
		}
		return dictionary;
	}

	private static void FindPerHumanDoubleDays(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("DoubleDays.MeIn/1");
		MethodInfo methodInfo2 = M("DoubleDays.Check/2");
		if (methodInfo == null || methodInfo2 == null || methodInfo.ReturnType != typeof(bool) || methodInfo2.ReturnType != typeof(System.Collections.Generic.List<DataMatch>))
		{
			missing.Add("DoubleDays (per player): only the host's team waits for its own matches");
			return;
		}
		harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "AnyHumanIn"));
		harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(Iamgri), "HumansPlayThemselves"));
	}

	private static bool AnyHumanIn(DataTournament __0, ref bool __result)
	{
		if (!Session.Active || __0 == null)
		{
			return true;
		}
		try
		{
			__result = Session.Humans.Any((Human h) => !string.IsNullOrEmpty(h.TeamId) && __0.IsActiveParticipant(h.TeamId));
		}
		catch
		{
			__result = false;
		}
		return false;
	}

	private static void HumansPlayThemselves(DataTournament __0, ref System.Collections.Generic.List<DataMatch> __result)
	{
		if (!Session.Active || __result == null || __0 == null)
		{
			return;
		}
		try
		{
			foreach (DataMatch item in __result)
			{
				if (item != null && !item.IsMatchOver && (Session.HumanOfMainTeam(item.Team1Id) != null || Session.HumanOfMainTeam(item.Team2Id) != null))
				{
					__result = null;
					return;
				}
			}
			Il2CppSystem.Collections.Generic.List<DataMatch> todayMatches = GlobalValues.TodayMatches;
			foreach (Human human in Session.Humans)
			{
				if (string.IsNullOrEmpty(human.TeamId) || !__0.IsActiveParticipant(human.TeamId))
				{
					continue;
				}
				int num = 0;
				int num2 = 0;
				while (todayMatches != null && num2 < todayMatches.Count)
				{
					DataMatch dataMatch = todayMatches[num2];
					if (dataMatch != null && (dataMatch.Team1Id == human.TeamId || dataMatch.Team2Id == human.TeamId))
					{
						num++;
					}
					num2++;
				}
				if (num >= 6)
				{
					__result = null;
					MpLog.Event("iamgri", $"double days: no second round today for {human.TeamId} ({num} matches today)");
					break;
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("double days for the humans", ex.GetBaseException().Message);
		}
	}

	internal static void HookRngTrace(Harmony harmony)
	{
		if (!RngTracing)
		{
			return;
		}
		_statsRng = T("MatchStats")?.GetField("_rng", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_rngHooked)
		{
			return;
		}
		_rngHooked = true;
		try
		{
			harmony.Patch(AccessTools.Method(typeof(MatchesEngine), "AutoGenerateMatch"), new HarmonyMethod(typeof(Iamgri), "BeforeMatchRng"));
			harmony.Patch(AccessTools.Method(typeof(MatchesEngine), "ApplyFormAfterMap"), new HarmonyMethod(typeof(Iamgri), "AfterMapRng"));
			harmony.Patch(AccessTools.Method(typeof(MatchAIGenerator), "SetSeed"), new HarmonyMethod(typeof(Iamgri), "BeforeGameSeed"));
			MpLog.Event("iamgri", "round generator trace on");
		}
		catch (System.Exception ex)
		{
			MpLog.Event("iamgri", "round generator trace: " + ex.GetBaseException().Message);
		}
	}

	private static string RngWhere()
	{
		string text = ((!Session.Active) ? "solo" : (FirewallPatches.SharedLogicNow ? "shared" : "own"));
		return text + (Context.OnMainThread ? "" : " off-thread");
	}

	private static void BeforeMatchRng(DataMatch __0)
	{
		try
		{
			_rngMatch = (__0?.Team1Id ?? "?") + " v " + (__0?.Team2Id ?? "?");
		}
		catch
		{
			_rngMatch = "?";
		}
		_rngMap = 0;
		MpLog.Event("rng-map", $"{_rngMatch} start [{RngWhere()}] {GameRngState()} {StatsRngState()}");
	}

	private static void AfterMapRng()
	{
		_rngMap++;
		MpLog.Event("rng-map", $"{_rngMatch} map{_rngMap} [{RngWhere()}] {GameRngState()} {StatsRngState()}");
	}

	private static void BeforeGameSeed(int __0)
	{
		string value = ((!Session.Active) ? "solo" : (FirewallPatches.SharedLogicNow ? "shared" : "own"));
		MpLog.Event("rng-seed", $"{__0} [{value}] <- {Callers()}");
	}

	private static string GameRngState()
	{
		try
		{
			Il2CppSystem.Random rng = MatchAIGenerator._rng;
			if (rng == null)
			{
				return "g:none";
			}
			System.IntPtr pointer = rng.Pointer;
			ulong h = 14695981039346656037uL;
			Mix(Marshal.ReadInt32(pointer + 16));
			Mix(Marshal.ReadInt32(pointer + 20));
			System.IntPtr intPtr = Marshal.ReadIntPtr(pointer + 24);
			if (intPtr != System.IntPtr.Zero)
			{
				for (int i = 0; i < 56; i++)
				{
					Mix(Marshal.ReadInt32(intPtr + 32 + 4 * i));
				}
			}
			return "g:" + h.ToString("X16").Substring(0, 8);
			void Mix(int v)
			{
				h ^= (uint)v;
				h *= 1099511628211uL;
			}
		}
		catch (System.Exception ex)
		{
			return "g:!" + ex.GetType().Name;
		}
	}

	private static string StatsRngState()
	{
		ulong h;
		try
		{
			if (_statsRng == null)
			{
				return "s:none";
			}
			if (!(_statsRng.GetValue(null) is System.Random obj))
			{
				return "s:null";
			}
			object? obj2 = Impl?.GetValue(obj);
			h = 14695981039346656037uL;
			Walk(obj2, 0);
			return "s:" + h.ToString("X16").Substring(0, 8);
			void Walk(object obj3, int depth)
			{
				if (obj3 != null && depth <= 2)
				{
					FieldInfo[] fields = obj3.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (FieldInfo fieldInfo in fields)
					{
						object value = fieldInfo.GetValue(obj3);
						if (value != null && !(value is System.Random))
						{
							if (fieldInfo.FieldType.IsPrimitive || value is System.Array)
							{
								Mix(value);
							}
							else if (fieldInfo.FieldType.IsValueType)
							{
								Walk(value, depth + 1);
							}
						}
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			return "s:!" + ex.GetType().Name;
		}
		void Mix(object v)
		{
			if (v is System.Array array)
			{
				{
					foreach (object item in array)
					{
						Mix(item);
					}
					return;
				}
			}
			string text = System.Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
			foreach (char c in text)
			{
				h ^= c;
				h *= 1099511628211uL;
			}
			h ^= 255uL;
			h *= 1099511628211uL;
		}
	}

	internal static void NoteRounds()
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			System.Type type = T("MatchStats");
			if (!(type == null))
			{
				if (_ourWinners == null || _ourWinners.DeclaringType != type)
				{
					_ourWinners = type.GetField("OurWinners", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					_gameWinners = type.GetField("GameWinners", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					_ourWinnersSeen = (_gameWinnersSeen = 0);
				}
				if (!(_ourWinners == null) && !(_gameWinners == null))
				{
					int num = (int)_ourWinners.GetValue(null);
					int num2 = (int)_gameWinners.GetValue(null);
					MpLog.Event("iamgri-rounds", $"maps drawn today: iamgri's model {num - _ourWinnersSeen}, the game's {num2 - _gameWinnersSeen}");
					_ourWinnersSeen = num;
					_gameWinnersSeen = num2;
				}
			}
		}
		catch (System.Exception ex)
		{
			Complain("round counters", ex.GetBaseException().Message);
		}
	}

	internal static string TestPadMapPoints(int target)
	{
		if (!((T("MatchStats")?.GetField("_mapPts", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))?.GetValue(null) is System.Collections.Generic.Dictionary<string, double> dictionary))
		{
			return "no map-points cache";
		}
		lock (dictionary)
		{
			int count = dictionary.Count;
			int num = 0;
			while (dictionary.Count < target)
			{
				dictionary["pad|" + num + "|x"] = 0.0;
				num++;
			}
			return $"map-points cache {count} -> {dictionary.Count}";
		}
	}

	private static void FastOffersWatchOnly()
	{
		if (!Installed || !Session.Active)
		{
			return;
		}
		try
		{
			System.Type type = T("FastOffers");
			if (type == null)
			{
				return;
			}
			if (_foHooks == null || _foHooks.DeclaringType != type)
			{
				_foHooks = type.GetField("_hooks", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (!(_foHooks?.GetValue(null) is IEnumerable enumerable))
			{
				return;
			}
			int num = 0;
			foreach (object item in enumerable)
			{
				FieldInfo fieldInfo = item?.GetType().GetField("Fast", BindingFlags.Instance | BindingFlags.Public);
				if (!(fieldInfo == null) && !(fieldInfo.FieldType != typeof(bool)) && (bool)fieldInfo.GetValue(item))
				{
					fieldInfo.SetValue(item, false);
					num++;
				}
			}
			if (num > 0 || _foSeenFor != type)
			{
				_foSeenFor = type;
				MpLog.Event("iamgri", $"fast offers: {num} check(s) set to the game's own answers for the shared career");
			}
		}
		catch (System.Exception ex)
		{
			Complain("fast offers", ex.GetBaseException().Message);
		}
	}

	private static void FastCountsOff()
	{
		if (!Installed || !Session.Active || KeepFastCounts)
		{
			return;
		}
		try
		{
			System.Type type = T("FastCounts");
			if (type == null)
			{
				return;
			}
			if (_fcOff == null || _fcOff.DeclaringType != type)
			{
				_fcOff = type.GetField("_off", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (_fcOff == null || _fcOff.FieldType != typeof(bool))
			{
				Complain("fast counts", "its switch wasn't found");
				return;
			}
			bool flag = (bool)_fcOff.GetValue(null);
			if (!flag)
			{
				_fcOff.SetValue(null, true);
			}
			if (_fcSeenFor != type)
			{
				_fcSeenFor = type;
				MpLog.Event("iamgri", "fast counts: left to the game for the shared career (" + (flag ? "it was already off" : "switched off") + ")");
			}
		}
		catch (System.Exception ex)
		{
			Complain("fast counts", ex.GetBaseException().Message);
		}
	}

	private static void FindPerHumanPackages(System.Collections.Generic.List<string> missing)
	{
		_packPerHuman = false;
		_packOf.Clear();
		_packShown = null;
		_packOthersDay = default(System.DateTime);
		System.Type type = T("ScoutKnow");
		_skPack = type?.GetField("_pack", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skNext = type?.GetField("_next", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skPays = type?.GetField("_pays", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_skPayMonth = M("ScoutKnow.PayMonth/1");
		if (_skPack?.FieldType != typeof(int) || _skNext?.FieldType != typeof(int) || _skPays == null || !typeof(IList).IsAssignableFrom(_skPays.FieldType) || _skPayMonth == null)
		{
			missing.Add("ScoutKnow package (per player): one package for the career, every player pays it");
			_skPack = null;
		}
	}

	private static PackState CapturePack()
	{
		PackState packState = new PackState
		{
			Pack = (int)_skPack.GetValue(null),
			Next = (int)_skNext.GetValue(null)
		};
		foreach (object item in (IList)_skPays.GetValue(null))
		{
			packState.Pays.Add(item);
		}
		return packState;
	}

	private static void ApplyPack(PackState s)
	{
		_skPack.SetValue(null, s.Pack);
		_skNext.SetValue(null, s.Next);
		IList list = (IList)_skPays.GetValue(null);
		list.Clear();
		foreach (object pay in s.Pays)
		{
			list.Add(pay);
		}
	}

	private static void PackLeaving(Human h)
	{
		if (!_packPerHuman || h == null || _packShown != h.TeamId)
		{
			return;
		}
		try
		{
			_packOf[h.TeamId] = CapturePack();
		}
		catch (System.Exception ex)
		{
			Complain("scouting package (leaving)", ex.GetBaseException().Message);
		}
	}

	private static void PackEntering(Human h)
	{
		if (!_packPerHuman || h == null || _packShown == h.TeamId)
		{
			return;
		}
		try
		{
			if (!_packOf.TryGetValue(h.TeamId, out var value))
			{
				System.Collections.Generic.Dictionary<string, PackState> packOf = _packOf;
				string teamId = h.TeamId;
				value = (packOf[teamId] = new PackState
				{
					Pack = 0,
					Next = -1
				});
			}
			ApplyPack(value);
			_packShown = h.TeamId;
		}
		catch (System.Exception ex)
		{
			Complain("scouting package (entering)", ex.GetBaseException().Message);
		}
	}

	private static void StartPerHumanPackages()
	{
		if (_skPack == null || Session.Anchor == null)
		{
			return;
		}
		_packPerHuman = false;
		_packOf.Clear();
		try
		{
			PackState packState = CapturePack();
			bool hadFile;
			System.Collections.Generic.Dictionary<string, PackState> dictionary = ReadPacks(out hadFile);
			foreach (Human human in Session.Humans)
			{
				if (!human.IsAnchor)
				{
					if (hadFile)
					{
						_packOf[human.TeamId] = (dictionary.TryGetValue(human.TeamId, out var value) ? value : new PackState
						{
							Pack = 0,
							Next = -1
						});
					}
					else
					{
						PackState packState2 = new PackState
						{
							Pack = packState.Pack,
							Next = ((packState.Pack <= 0) ? (-1) : 0)
						};
						packState2.Pays.AddRange(packState.Pays);
						_packOf[human.TeamId] = packState2;
					}
				}
			}
			if (!hadFile && packState.Pack > 0)
			{
				_skNext.SetValue(null, 0);
				try
				{
					T("ScoutKnow")?.GetField("_dirty", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, true);
				}
				catch
				{
				}
			}
			_packShown = Session.Anchor.TeamId;
			_packPerHuman = true;
			MpLog.Event("iamgri", "scouting package: each player's own" + (hadFile ? "" : " (first time: the career's package to the month's end, then none until each picks)") + " (" + string.Join(", ", Session.Humans.Select((Human h) => h.TeamId + " " + (h.IsAnchor ? ((int)_skPack.GetValue(null) + "/" + (int)_skNext.GetValue(null)) : (_packOf[h.TeamId].Pack + "/" + _packOf[h.TeamId].Next)))) + ")");
			if (!hadFile)
			{
				SaveHumanPacks();
			}
		}
		catch (System.Exception ex)
		{
			Complain("scouting packages at the session start", ex.GetBaseException().Message);
			_packPerHuman = false;
		}
	}

	private static void PacksForTheOthers(string tickName)
	{
		if (tickName != "ScoutKnow.Tick" || !_packPerHuman || !Session.Active || Session.Humans.Count < 2)
		{
			return;
		}
		System.DateTime date;
		try
		{
			date = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
		}
		catch
		{
			return;
		}
		if (date == _packOthersDay)
		{
			return;
		}
		_packOthersDay = date;
		foreach (Human human in Session.Humans)
		{
			if (human.IsAnchor)
			{
				continue;
			}
			try
			{
				using (Context.Enter(human))
				{
					_skPayMonth.Invoke(null, new object[1] { date });
				}
			}
			catch (System.Exception ex)
			{
				Complain("scouting package fee for " + human.TeamId, ex.GetBaseException().Message);
			}
		}
	}

	internal static string TestSetPack(int pack)
	{
		MethodInfo methodInfo = M("ScoutKnow.SetPack/1");
		if (methodInfo == null)
		{
			return "no SetPack";
		}
		Human current = Context.Current;
		int? value = Context.Club(current)?.TotalBudget;
		string value2 = methodInfo.Invoke(null, new object[1] { pack }) as string;
		return $"{current?.TeamId} picked package {pack}: \"{value2}\"; club money {value} -> {Context.Club(current)?.TotalBudget}";
	}

	internal static string TestPackState()
	{
		if (_skPack == null)
		{
			return "no package fields";
		}
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		foreach (Human human in Session.Humans)
		{
			PackState value2;
			string value = ((!(human.TeamId == _packShown)) ? ((!_packOf.TryGetValue(human.TeamId, out value2)) ? "?" : (value2.Pack + "/" + value2.Next + " pays " + value2.Pays.Count)) : ((int)_skPack.GetValue(null) + "/" + (int)_skNext.GetValue(null) + " pays " + ((IList)_skPays.GetValue(null)).Count));
			list.Add($"{human.TeamId} {value} money {Context.Club(human)?.TotalBudget}");
		}
		return string.Join("; ", list);
	}

	private static string PacksPath()
	{
		string currentSlot = SlotController.CurrentSlot;
		string text = StateDir();
		if (string.IsNullOrEmpty(currentSlot) || text == null)
		{
			return null;
		}
		return Path.Combine(text, string.Concat("scoutpack-humans-", string.Concat(currentSlot.Split(Path.GetInvalidFileNameChars())), ".tsv"));
	}

	private static (System.DateTime Day, int Amount, int Pack) PayOf(object o)
	{
		System.Type type = o.GetType();
		return (Day: (System.DateTime)type.GetField("Item1").GetValue(o), Amount: (int)type.GetField("Item2").GetValue(o), Pack: (int)type.GetField("Item3").GetValue(o));
	}

	private static void SaveHumanPacks()
	{
		if (!_packPerHuman || !Session.Active)
		{
			return;
		}
		string text = PacksPath();
		if (text == null)
		{
			return;
		}
		try
		{
			PackLeaving(Context.Current);
			StringBuilder stringBuilder = new StringBuilder("#v1\n");
			foreach (Human item in Session.Humans.OrderBy<Human, string>((Human x) => x.TeamId, System.StringComparer.Ordinal))
			{
				if (!item.IsAnchor && _packOf.TryGetValue(item.TeamId, out var value))
				{
					System.Collections.Generic.IEnumerable<string> values = value.Pays.Skip(System.Math.Max(0, value.Pays.Count - 36)).Select(PayOf).Select(delegate((System.DateTime Day, int Amount, int Pack) p)
					{
						string[] array = new string[5];
						(System.DateTime, int, int) tuple = p;
						array[0] = tuple.Item1.Ticks.ToString(CultureInfo.InvariantCulture);
						array[1] = ":";
						tuple = p;
						array[2] = tuple.Item2.ToString(CultureInfo.InvariantCulture);
						array[3] = ":";
						tuple = p;
						array[4] = tuple.Item3.ToString(CultureInfo.InvariantCulture);
						return string.Concat(array);
					});
					stringBuilder.Append(item.TeamId).Append('\t').Append(value.Pack.ToString(CultureInfo.InvariantCulture))
						.Append('\t')
						.Append(value.Next.ToString(CultureInfo.InvariantCulture))
						.Append('\t')
						.Append(string.Join(";", values))
						.Append('\n');
				}
			}
			string text2 = stringBuilder.ToString();
			if (!File.Exists(text) || !(File.ReadAllText(text) == text2))
			{
				File.WriteAllText(text, text2);
			}
		}
		catch (System.Exception ex)
		{
			Complain("scouting packages file", ex.GetBaseException().Message);
		}
	}

	private static System.Collections.Generic.Dictionary<string, PackState> ReadPacks(out bool hadFile)
	{
		System.Collections.Generic.Dictionary<string, PackState> dictionary = new System.Collections.Generic.Dictionary<string, PackState>(System.StringComparer.Ordinal);
		string text = PacksPath();
		hadFile = text != null && File.Exists(text);
		if (!hadFile)
		{
			return dictionary;
		}
		System.Type type = _skPays.FieldType.GetGenericArguments().FirstOrDefault();
		string[] array = File.ReadAllLines(text);
		foreach (string text2 in array)
		{
			if (text2.StartsWith("#", System.StringComparison.Ordinal))
			{
				continue;
			}
			string[] array2 = text2.Split('\t');
			if (array2.Length != 4 || !int.TryParse(array2[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || !int.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
			{
				continue;
			}
			PackState packState = new PackState
			{
				Pack = result,
				Next = result2
			};
			string[] array3 = array2[3].Split(';', System.StringSplitOptions.RemoveEmptyEntries);
			for (int j = 0; j < array3.Length; j++)
			{
				string[] array4 = array3[j].Split(':');
				if (array4.Length == 3 && !(type == null) && long.TryParse(array4[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) && int.TryParse(array4[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4) && int.TryParse(array4[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result5))
				{
					packState.Pays.Add(System.Activator.CreateInstance(type, new System.DateTime(result3), result4, result5));
				}
			}
			dictionary[array2[0]] = packState;
		}
		return dictionary;
	}

	private static void FindSharedTalks(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		TalksForEveryone = false;
		_ttPendingPrep = null;
		_ttBefore = null;
		System.Type type = T("TransferTalks");
		if (type == null)
		{
			return;
		}
		MethodInfo methodInfo = M("AiClauses.Users/1");
		if (methodInfo == null || methodInfo.ReturnType != typeof(bool))
		{
			missing.Add("AiClauses.Users (iamgri's transfer talks may answer bids between managers as an AI club)");
		}
		else
		{
			try
			{
				harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "ManagersClubsAreUsers"));
			}
			catch (System.Exception ex)
			{
				missing.Add("AiClauses.Users (" + ex.GetBaseException().Message + ")");
			}
		}
		_ttPrep = type.GetNestedType("Prep", BindingFlags.Public | BindingFlags.NonPublic);
		_ttSteered = M("TransferTalks.Steered/2");
		MethodInfo methodInfo2 = M("TransferTalks.SentAsBuyer/2");
		MethodInfo methodInfo3 = M("TransferTalks.SentAsSeller/2");
		System.Collections.Generic.List<MethodInfo> list = new MethodInfo[2] { methodInfo2, methodInfo3 }.Where((MethodInfo m) => m != null).ToList();
		if (_ttPrep == null || _ttSteered == null || list.Count < 2 || PrepFields.Any((string f) => _ttPrep.GetField(f) == null))
		{
			missing.Add("TransferTalks (shared): iamgri's transfer talks stay off in a shared career");
			{
				foreach (MethodInfo item in list)
				{
					harmony.Patch(item, new HarmonyMethod(typeof(Iamgri), "TalksOffInASharedCareer"));
				}
				return;
			}
		}
		try
		{
			harmony.Patch(_ttSteered, new HarmonyMethod(typeof(Iamgri), "BeforeTalkSteered"));
			foreach (MethodInfo item2 in list)
			{
				harmony.Patch(item2, new HarmonyMethod(typeof(Iamgri), "BeforeTalkSent"), new HarmonyMethod(typeof(Iamgri), "AfterTalkSent"));
			}
			if (!ActionCapture.Watch(harmony, AccessTools.Method(typeof(Iamgri), "TransferTalkSent")))
			{
				missing.Add("TransferTalks (shared): its action couldn't be watched");
			}
			else
			{
				TalksForEveryone = true;
			}
		}
		catch (System.Exception ex2)
		{
			missing.Add("TransferTalks (shared): " + ex2.GetBaseException().Message);
		}
	}

	private static bool TalksOffInASharedCareer()
	{
		return !Session.Active;
	}

	private static void ManagersClubsAreUsers(string __0, ref bool __result)
	{
		if (__result || !Session.Active || string.IsNullOrEmpty(__0))
		{
			return;
		}
		try
		{
			if (Session.OwnerOfTeam(__0) != null)
			{
				__result = true;
				MpLog.Event("iamgri-talks", "a manager's club (" + __0 + "): iamgri's AI talks left out");
			}
		}
		catch
		{
		}
	}

	private static int[] TalkFieldsOf(ContractOffer o)
	{
		return new int[7]
		{
			o.RoundNumber,
			o.Points,
			o.MaxRejectedPrice,
			(int)o.BuyerUrgency,
			o.ListedPriceAtOffer,
			o.CounterOffer,
			o.IsActiveNegolations ? 1 : 0
		};
	}

	private static void SetTalkFields(ContractOffer o, int[] v)
	{
		o.RoundNumber = v[0];
		o.Points = v[1];
		o.MaxRejectedPrice = v[2];
		o.BuyerUrgency = (BuyerUrgency)v[3];
		o.ListedPriceAtOffer = v[4];
		o.CounterOffer = v[5];
		o.IsActiveNegolations = v[6] != 0;
	}

	private static System.Collections.Generic.IEnumerable<ContractOffer> TalkOffers()
	{
		Il2CppSystem.Collections.Generic.List<ContractOffer>[] array = new Il2CppSystem.Collections.Generic.List<ContractOffer>[2]
		{
			DataOffers.TransferOffers,
			DataOffers.ContractOffers
		};
		Il2CppSystem.Collections.Generic.List<ContractOffer>[] array2 = array;
		foreach (Il2CppSystem.Collections.Generic.List<ContractOffer> list in array2)
		{
			int i2 = 0;
			while (list != null && i2 < list.Count)
			{
				if (list[i2] != null)
				{
					yield return list[i2];
				}
				i2++;
			}
		}
	}

	private static void BeforeTalkSent()
	{
		_ttPendingPrep = null;
		_ttPendingNick = null;
		_ttBefore = null;
		if (!Sharing)
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<(ContractOffer, string, int[])> list = new System.Collections.Generic.List<(ContractOffer, string, int[])>();
			foreach (ContractOffer item2 in TalkOffers())
			{
				string item = null;
				try
				{
					item = item2.Id;
				}
				catch
				{
				}
				list.Add((item2, item, TalkFieldsOf(item2)));
			}
			_ttBefore = list;
		}
		catch (System.Exception ex)
		{
			Complain("transfer talks (before)", ex.GetBaseException().Message);
		}
	}

	private static bool BeforeTalkSteered(object __0, string __1)
	{
		if (!TalksForEveryone || !Session.Active || _ttApplying || _ttBefore == null)
		{
			return true;
		}
		_ttPendingPrep = __0;
		_ttPendingNick = __1;
		return false;
	}

	private static void AfterTalkSent()
	{
		System.Collections.Generic.List<(ContractOffer, string, int[])> ttBefore = _ttBefore;
		object prep = _ttPendingPrep;
		string ttPendingNick = _ttPendingNick;
		_ttBefore = null;
		_ttPendingPrep = null;
		_ttPendingNick = null;
		if (ttBefore == null)
		{
			return;
		}
		try
		{
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (var item4 in ttBefore)
			{
				ContractOffer item = item4.Item1;
				string item2 = item4.Item2;
				int[] item3 = item4.Item3;
				int[] array = TalkFieldsOf(item);
				if (((System.ReadOnlySpan<int>)array).SequenceEqual((System.ReadOnlySpan<int>)item3))
				{
					continue;
				}
				SetTalkFields(item, item3);
				if (string.IsNullOrEmpty(item2))
				{
					MpLog.Event("iamgri-talks", "an offer without an id was changed: left as the game made it");
					continue;
				}
				list.Add(item2 + "=" + string.Join(",", array.Select((int v) => v.ToString(CultureInfo.InvariantCulture))));
			}
			string text = "";
			if (prep != null)
			{
				text = string.Join("\t", PrepFields.Select((string f) => TalkText(_ttPrep.GetField(f).GetValue(prep))));
			}
			if (list.Count != 0 || text.Length != 0)
			{
				TransferTalkSent(string.Join(";", list), text, ttPendingNick ?? "");
			}
		}
		catch (System.Exception ex)
		{
			Complain("transfer talks (sharing)", ex.GetBaseException().Message);
		}
	}

	private static string TalkText(object v)
	{
		if (v != null)
		{
			if (!(v is bool))
			{
				if (!(v is System.Enum value))
				{
					if (v is System.IFormattable formattable)
					{
						return formattable.ToString(null, CultureInfo.InvariantCulture);
					}
					return v.ToString();
				}
				return System.Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
			}
			if (!(bool)v)
			{
				return "0";
			}
			return "1";
		}
		return "";
	}

	private static object TalkValue(string s, System.Type t)
	{
		if (t == typeof(string))
		{
			return s;
		}
		if (t == typeof(bool))
		{
			return s == "1";
		}
		if (t.IsEnum)
		{
			return System.Enum.ToObject(t, long.Parse(s, CultureInfo.InvariantCulture));
		}
		return System.Convert.ChangeType(s, t, CultureInfo.InvariantCulture);
	}

	public static void TransferTalkSent(string offers, string prep, string nick)
	{
		if (!TalksForEveryone)
		{
			return;
		}
		int num = 0;
		string[] array = offers.Split(';', System.StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			int num2 = text.LastIndexOf('=');
			if (num2 <= 0)
			{
				continue;
			}
			string id = text.Substring(0, num2);
			int[] array2 = (from x in text.Substring(num2 + 1).Split(',')
				select int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
			ContractOffer contractOffer = TalkOffers().FirstOrDefault(delegate(ContractOffer x)
			{
				try
				{
					return x.Id == id;
				}
				catch
				{
					return false;
				}
			});
			if (contractOffer == null || array2.Length < 7)
			{
				MpLog.Event("iamgri-talks", "offer not found on this PC: " + id);
				continue;
			}
			SetTalkFields(contractOffer, array2);
			num++;
		}
		if (prep.Length > 0)
		{
			string[] array3 = prep.Split('\t');
			object obj = System.Activator.CreateInstance(_ttPrep, nonPublic: true);
			for (int num3 = 0; num3 < PrepFields.Length && num3 < array3.Length; num3++)
			{
				FieldInfo field = _ttPrep.GetField(PrepFields[num3]);
				field.SetValue(obj, TalkValue(array3[num3], field.FieldType));
			}
			_ttApplying = true;
			try
			{
				_ttSteered.Invoke(null, new object[2] { obj, nick });
			}
			finally
			{
				_ttApplying = false;
			}
		}
		MpLog.Event("iamgri-talks", $"{nick}: {num} offer(s) as iamgri answered" + ((prep.Length > 0) ? ", its next step noted" : ""));
	}

	private static void TraceChecks(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		Post(AccessTools.Method(typeof(SellingTeamWillingnessCalculator), "GetMinAskingPrice"), "CheckAsk", "GetMinAskingPrice", -10000);
		Post(AccessTools.Method(typeof(TransferMarketMath), "AITeamCanAfford"), "CheckAfford", "AITeamCanAfford", -10000);
		Post(AccessTools.Method(typeof(WillingnessCalculator), "Calculate"), "CheckWilling", "WillingnessCalculator.Calculate", -10000);
		Post(AccessTools.Method(typeof(AiCandidateSelection), "ExceedsAwperCap"), "CheckAwpers", "ExceedsAwperCap", -10000);
		Post(M("AiIdentity.Takes/2"), "CheckTakes", "AiIdentity.Takes");
		Post(M("Negotiations.Will/3"), "CheckWill", "Negotiations.Will");
		MpLog.Event("iamgri", "check trace on");
		void Post(MethodBase m, string name, string what, int priority = 400)
		{
			if (m == null)
			{
				missing.Add(what + " (check trace)");
				return;
			}
			try
			{
				harmony.Patch(m, null, new HarmonyMethod(typeof(Iamgri), name)
				{
					priority = priority
				});
			}
			catch (System.Exception ex)
			{
				missing.Add(what + " (check trace): " + ex.GetBaseException().Message);
			}
		}
	}

	private static string Id(object o)
	{
		try
		{
			if (o is DataPlayer { Id: var id })
			{
				return id;
			}
			if (o is DataTeam { Id: var id2 })
			{
				return id2;
			}
		}
		catch
		{
		}
		return "?";
	}

	private static void CheckAsk(DataPlayer __0, DataTeam __1, int __result)
	{
		if (CheckNow)
		{
			MpLog.Event("iamgri-check", $"ask {Id(__0)}|{Id(__1)}={__result} screen={_screenAsk}");
		}
	}

	private static void CheckAfford(DataTeam __0, DataPlayer __1, bool __result)
	{
		if (CheckNow)
		{
			MpLog.Event("iamgri-check", $"afford {Id(__1)}|{Id(__0)}={__result}");
		}
	}

	private static void CheckWilling(DataPlayer __0, DataTeam __1, float __result)
	{
		if (CheckNow)
		{
			MpLog.Event("iamgri-check", $"willing {Id(__0)}|{Id(__1)}={__result.ToString("0.#####", CultureInfo.InvariantCulture)}");
		}
	}

	private static void CheckAwpers(DataTeam __0, DataPlayer __1, bool __result)
	{
		if (CheckNow)
		{
			MpLog.Event("iamgri-check", $"awpers {Id(__1)}|{Id(__0)}={__result}");
		}
	}

	private static void CheckTakes(DataPlayer __0, DataTeam __1, bool __result)
	{
		if (CheckNow)
		{
			MpLog.Event("iamgri-check", $"takes {Id(__0)}|{Id(__1)}={__result}");
		}
	}

	private static void CheckWill(DataPlayer __0, DataTeam __1, object __result)
	{
		if (CheckNow)
		{
			string text = null;
			try
			{
				text = __result?.GetType().GetField("Item2")?.GetValue(__result) as string;
			}
			catch
			{
			}
			MpLog.Event("iamgri-check", $"will {Id(__0)}|{Id(__1)}={((text == null) ? "yes" : ("no: " + text))}");
		}
	}

	private static void FindFormatStages(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		MethodInfo methodInfo = M("Formats.Shaped/2");
		_fmtEnsureInit = M("Formats.EnsureInitialised/1");
		if (methodInfo == null || _fmtEnsureInit == null || methodInfo.ReturnType != typeof(bool))
		{
			_fmtEnsureInit = null;
			missing.Add("Formats.Shaped (an event's format can depend on who opened its page)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Iamgri), "BeforeFormatShaped"));
		}
		catch (System.Exception ex)
		{
			_fmtEnsureInit = null;
			missing.Add("Formats.Shaped (" + ex.GetBaseException().Message + ")");
		}
	}

	internal static void ForgetFormatStages()
	{
		_stagesReady.Clear();
	}

	private static void BeforeFormatShaped(DataTournament __0)
	{
		if (_fmtEnsureInit == null || __0 == null || !Session.Active || !Context.OnMainThread)
		{
			return;
		}
		try
		{
			string id = __0.Id;
			if (string.IsNullOrEmpty(id))
			{
				return;
			}
			System.IntPtr intPtr = System.IntPtr.Zero;
			Il2CppSystem.Collections.Generic.List<Stage> stages = __0.Stages;
			if (stages != null && stages.Count > 0 && stages[0] != null)
			{
				intPtr = stages[0].Pointer;
			}
			if (!(intPtr == System.IntPtr.Zero) && (!_stagesReady.TryGetValue(id, out var value) || !(value == intPtr)))
			{
				_stagesReady[id] = intPtr;
				object obj = _fmtEnsureInit.Invoke(null, new object[1] { __0 });
				bool flag = default(bool);
				int num;
				if (obj is bool)
				{
					flag = (bool)obj;
					num = 1;
				}
				else
				{
					num = 0;
				}
				if (((uint)num & (flag ? 1u : 0u)) != 0)
				{
					_stagesInitialised++;
					MpLog.Event("format-stages", __0.Name + ": stages initialised before its format was read" + (FirewallPatches.SharedLogicNow ? " (shared work)" : " (a page)"));
				}
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Format stages", ex);
		}
	}

	private static bool MajorBound()
	{
		if (!_majorLooked)
		{
			_majorLooked = true;
			System.Type type = T("Invites");
			System.Type type2 = type?.GetNestedType("Rec", BindingFlags.Public | BindingFlags.NonPublic);
			System.Type? obj = type?.GetNestedType("Ev", BindingFlags.Public | BindingFlags.NonPublic);
			_recOrder = type2?.GetField("Order", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_recStage = type2?.GetField("Stage", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evMajor = obj?.GetField("Major", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evName = obj?.GetField("Name", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evLan = obj?.GetField("Lan", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_invAdd = M("Invites.Add/4");
			_invClash = M("Invites.Clash/2");
			_invFill = M("Invites.Fill/3");
			_invFillOpen = M("Invites.FillOpen/2");
			_invEntered = M("Invites.Entered/1");
			_invLoad = M("Invites.Load/1");
		}
		if (OfflineEventsBound() && _recOrder != null && _recStage != null && _evMajor != null && _evName != null && _evLan != null && _invAdd != null && _invClash != null && _invFill != null && _invFillOpen != null && _invEntered != null)
		{
			return _invLoad != null;
		}
		return false;
	}

	private static object NextMajorEv(System.DateTime today)
	{
		object result = null;
		System.DateTime dateTime = System.DateTime.MaxValue;
		if (!(_invEvents.Invoke(null, null) is IList list))
		{
			return null;
		}
		bool flag = default(bool);
		foreach (object item in list)
		{
			int num;
			if (item != null)
			{
				object value = _evMajor.GetValue(item);
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (flag ? 1u : 0u)) != 0 && System.Convert.ToInt32(_evState.GetValue(item)) == 0)
			{
				System.DateTime dateTime2 = (System.DateTime)_evStart.GetValue(item);
				if (dateTime2 >= today && dateTime2 < dateTime)
				{
					result = item;
					dateTime = dateTime2;
				}
			}
		}
		return result;
	}

	internal static MajorView NextMajor()
	{
		try
		{
			if (!Installed || !MajorBound())
			{
				return null;
			}
			object obj = NextMajorEv(((System.DateTime)_invToday.Invoke(null, null)).Date);
			if (obj == null)
			{
				return null;
			}
			MajorView majorView = new MajorView();
			majorView.Id = (string)_evId.GetValue(obj);
			majorView.Name = (string)_evName.GetValue(obj);
			majorView.Start = (System.DateTime)_evStart.GetValue(obj);
			majorView.Close = (System.DateTime)_evCloseDay.GetValue(obj);
			majorView.Entered = (int)_invEntered.Invoke(null, new object[1] { _evT.GetValue(obj) }) > 0;
			MajorView majorView2 = majorView;
			object obj2 = ((_invRecs.GetValue(null) is IDictionary dictionary && dictionary.Contains(majorView2.Id)) ? dictionary[majorView2.Id] : null);
			if (obj2 != null && _recSt.GetValue(obj2) is IDictionary dictionary2 && _recStage.GetValue(obj2) is IDictionary dictionary3)
			{
				foreach (DictionaryEntry item in dictionary2)
				{
					if (item.Key is string key && item.Value is char c && (c == 'A' || c == 'R' || c == 'Q'))
					{
						majorView2.Stage[key] = ((!dictionary3.Contains(key) || !(dictionary3[key] is int num)) ? 1 : num);
					}
				}
			}
			return majorView2;
		}
		catch (System.Exception ex)
		{
			Complain("the next Major", ex.GetBaseException().Message);
			return null;
		}
	}

	internal static string SeatInMajor(string team)
	{
		if (!Installed || !MajorBound())
		{
			return "iamgri's invitations weren't found";
		}
		if (DataBase<DataTeams, DataTeam>.Get(team) == null)
		{
			return "no club " + team;
		}
		System.DateTime date = ((System.DateTime)_invToday.Invoke(null, null)).Date;
		_invLoad.Invoke(null, new object[1] { date });
		object obj = NextMajorEv(date);
		if (obj == null)
		{
			return "there's no Major ahead";
		}
		string text = (string)_evId.GetValue(obj);
		string text2 = (string)_evName.GetValue(obj);
		if ((int)_invEntered.Invoke(null, new object[1] { _evT.GetValue(obj) }) > 0 || date >= (System.DateTime)_evCloseDay.GetValue(obj))
		{
			return text2 + "'s field is already in the game (its registration closed): too late to change it";
		}
		if (!(_invRecs.GetValue(null) is IDictionary dictionary) || !dictionary.Contains(text))
		{
			return text2 + " has no invitations yet";
		}
		object obj2 = dictionary[text];
		IDictionary st = (IDictionary)_recSt.GetValue(obj2);
		IDictionary stage = (IDictionary)_recStage.GetValue(obj2);
		System.Collections.Generic.List<string> list = ((IEnumerable)_recOrder.GetValue(obj2)).Cast<string>().ToList();
		if (st.Contains(team) && st[team] is char c && (c == 'A' || c == 'R' || c == 'Q'))
		{
			return NewTeam.Shown(team) + " is already in " + text2;
		}
		System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
		if (_invEvents.Invoke(null, null) is IList list3)
		{
			foreach (object item in list3)
			{
				if (item == null || item == obj || !(bool)_invClash.Invoke(null, new object[2] { item, obj }))
				{
					continue;
				}
				string text3 = (string)_evId.GetValue(item);
				if (!dictionary.Contains(text3))
				{
					continue;
				}
				object obj3 = dictionary[text3];
				IDictionary dictionary2 = (IDictionary)_recSt.GetValue(obj3);
				if (!dictionary2.Contains(team) || !(dictionary2[team] is char c2) || (c2 != 'A' && c2 != 'R' && c2 != 'Q'))
				{
					continue;
				}
				string text4 = (string)_evName.GetValue(item);
				if ((int)_invEntered.Invoke(null, new object[1] { _evT.GetValue(item) }) > 0)
				{
					list2.Add(text4 + " (already under way in the game: left as it is, so iamgri may drop the club from the Major at its registration)");
					continue;
				}
				bool flag = (bool)_evOpen.GetValue(item);
				_invAdd.Invoke(null, new object[4]
				{
					date,
					text3,
					team,
					flag ? 'W' : 'D'
				});
				if (flag)
				{
					_invFillOpen.Invoke(null, new object[2] { item, date });
				}
				else
				{
					_invFill.Invoke(null, new object[3] { item, date, false });
				}
				list2.Add(text4);
			}
		}
		System.Collections.Generic.Dictionary<string, int> place = new System.Collections.Generic.Dictionary<string, int>(System.StringComparer.Ordinal);
		System.Collections.Generic.Dictionary<int, int> dictionary3 = new System.Collections.Generic.Dictionary<int, int>
		{
			[1] = Holders(1).Count,
			[2] = Holders(2).Count,
			[3] = Holders(3).Count
		};
		int num = PlaceOf(team);
		int num2 = 1;
		for (int num3 = 3; num3 >= 1; num3--)
		{
			System.Collections.Generic.List<string> list4 = Holders(num3);
			if (list4.Count > 0 && num < ((System.Collections.Generic.IEnumerable<string>)list4).Max((System.Func<string, int>)PlaceOf))
			{
				num2 = num3;
				break;
			}
		}
		_invAdd.Invoke(null, new object[4] { date, text, team, 'A' });
		_invAdd.Invoke(null, new object[4]
		{
			date,
			text,
			team,
			(char)(48 + num2)
		});
		list = ((IEnumerable)_recOrder.GetValue(obj2)).Cast<string>().ToList();
		System.Collections.Generic.List<string> list5 = new System.Collections.Generic.List<string>();
		for (int num4 = num2; num4 >= 1; num4--)
		{
			System.Collections.Generic.List<string> list6 = Holders(num4);
			if (list6.Count <= dictionary3[num4])
			{
				break;
			}
			string text5 = (from id in list6
				where id != team && Session.OwnerOfTeam(id) == null && !AbsentClubs.Holds(id)
				orderby PlaceOf(id) descending, id
				select id).FirstOrDefault();
			if (text5 == null)
			{
				break;
			}
			if (num4 > 1)
			{
				_invAdd.Invoke(null, new object[4]
				{
					date,
					text,
					text5,
					(char)(48 + num4 - 1)
				});
				list5.Add($"{NewTeam.Shown(text5)} Stage {num4} -> {num4 - 1}");
			}
			else
			{
				_invAdd.Invoke(null, new object[4] { date, text, text5, 'X' });
				list5.Add(NewTeam.Shown(text5) + " out");
			}
		}
		return $"{NewTeam.Shown(team)} (VRS #{((num == int.MaxValue) ? "-" : num.ToString())}) into {text2}, Stage {num2}" + ((list5.Count > 0) ? ("; " + string.Join("; ", list5)) : "") + ((list2.Count > 0) ? ("; withdrawn from the clashing " + string.Join(", ", list2)) : "");
		System.Collections.Generic.List<string> Holders(int s)
		{
			return list.Where((string id) => st.Contains(id) && st[id] is char c3 && (c3 == 'A' || c3 == 'R' || c3 == 'Q') && ((!stage.Contains(id) || !(stage[id] is int num5)) ? 1 : num5) == s).ToList();
		}
		int PlaceOf(string id)
		{
			if (!place.TryGetValue(id, out var value))
			{
				value = int.MaxValue;
				try
				{
					DataTeam dataTeam = DataBase<DataTeams, DataTeam>.Get(id);
					int num5 = ((dataTeam != null) ? DataTeams.GetERSPlace(dataTeam) : 0);
					if (num5 > 0)
					{
						value = num5;
					}
				}
				catch
				{
				}
				place[id] = value;
			}
			return value;
		}
	}

	private static void ForgetOfflineEvents()
	{
		_offlineInvSeen = -1L;
		_invAnswer = (_invSignUp = (_invEvents = null));
		_invRecs = (_recSt = (_evT = (_evId = (_evStart = (_evEnd = (_evState = null))))));
		_evOpen = (_evCloseDay = (_evPreClose = null));
		_asOfflineTeam = null;
		_asOfflineTeamObj = null;
	}

	private static void BindOfflineEvents(System.Type invites, System.Collections.Generic.List<string> missing)
	{
		try
		{
			_invAnswer = M("Invites.Answer/2");
			_invSignUp = M("Invites.SignUp/3");
			_invEvents = M("Invites.Events/0");
			_invRecs = invites.GetField("_recs", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			System.Type? nestedType = invites.GetNestedType("Rec", BindingFlags.Public | BindingFlags.NonPublic);
			System.Type nestedType2 = invites.GetNestedType("Ev", BindingFlags.Public | BindingFlags.NonPublic);
			_recSt = nestedType?.GetField("St", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evT = nestedType2?.GetField("T", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evId = nestedType2?.GetField("Id", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evStart = nestedType2?.GetField("Start", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evEnd = nestedType2?.GetField("End", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evState = nestedType2?.GetField("State", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evOpen = nestedType2?.GetProperty("Open", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evCloseDay = nestedType2?.GetProperty("CloseDay", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_evPreClose = nestedType2?.GetProperty("PreClose", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}
		catch (System.Exception ex)
		{
			MpLog.Info("Offline clubs' events: " + ex.GetBaseException().Message);
		}
		if (!OfflineEventsBound())
		{
			missing.Add("Invites (offline friends' clubs' events)");
			ForgetOfflineEvents();
		}
	}

	private static bool OfflineEventsBound()
	{
		if (_invAnswer != null && _invSignUp != null && _invEvents != null && _invRecs != null && _recSt != null && _evT != null && _evId != null && _evStart != null && _evEnd != null && _evState != null && _evOpen != null && _evCloseDay != null && _evPreClose != null && _invDay != null)
		{
			return _invToday != null;
		}
		return false;
	}

	private static void EventsForOfflineClubs()
	{
		if (!AbsentClubs.Any || !OfflineEventsBound())
		{
			return;
		}
		try
		{
			long num = (long)_invDay.GetValue(null);
			if (num == -1 || num == _offlineInvSeen)
			{
				return;
			}
			_offlineInvSeen = num;
			System.DateTime date = ((System.DateTime)_invToday.Invoke(null, null)).Date;
			foreach (string mainTeam in AbsentClubs.MainTeams)
			{
				EventsFor(mainTeam, date);
			}
		}
		catch (System.Exception ex)
		{
			Complain("events for the offline friends' clubs", ex.GetBaseException().Message);
		}
	}

	private static void EventsFor(string team, System.DateTime today)
	{
		DataTeam dataTeam = DataBase<DataTeams, DataTeam>.Get(team);
		if (dataTeam == null)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		try
		{
			num4 = DataTeams.GetERSPlace(dataTeam);
		}
		catch
		{
		}
		if (num4 <= 0)
		{
			num4 = int.MaxValue;
		}
		_asOfflineTeam = team;
		_asOfflineTeamObj = dataTeam;
		try
		{
			System.Collections.Generic.List<OfflineEv> source = ReadOfflineEvents();
			foreach (OfflineEv item in (from e in source
				where StatusOf(e.Id, team) == 'P'
				orderby e.End, e.Start
				select e).ThenBy<OfflineEv, string>((OfflineEv e) => e.Id, System.StringComparer.Ordinal).ToList())
			{
				_invAnswer.Invoke(null, new object[2] { item.T, true });
				if (StatusOf(item.Id, team) == 'A')
				{
					num++;
				}
			}
			System.DateTime horizon = today.AddDays(60.0);
			foreach (OfflineEv item2 in (from e in source
				where e.Open && e.State == 0 && e.PreClose && today < e.Close && e.Close <= today.AddDays(7.0) && e.Start <= horizon
				orderby e.End, e.Start
				select e).ThenBy<OfflineEv, string>((OfflineEv e) => e.Id, System.StringComparer.Ordinal).ToList())
			{
				char c = StatusOf(item2.Id, team);
				if (c == '\0' || c == 'W' || c == 'Z')
				{
					if (!InBand(item2.T, num4))
					{
						num3++;
					}
					else if (_invSignUp.Invoke(null, new object[3] { item2.T, true, false }) == null)
					{
						num2++;
					}
				}
			}
		}
		finally
		{
			_asOfflineTeam = null;
			_asOfflineTeamObj = null;
		}
		if (num + num2 > 0)
		{
			MpLog.Event("absent-events", $"{team}: {num} invitation(s) accepted, {num2} event(s) signed up for");
		}
		if (num3 > 0 && _offlineBandSaid.Add(team + "|" + today.Ticks))
		{
			MpLog.Event("absent-events", $"{team} (VRS #{((num4 == int.MaxValue) ? "-" : num4.ToString())}): {num3} open event(s) left out, outside the tier's ranking band");
		}
	}

	private static bool InBand(DataTournament t, int place)
	{
		int tier;
		try
		{
			tier = (int)t.Tier;
		}
		catch
		{
			return true;
		}
		if (tier != 1 && tier != 3 && tier != 4)
		{
			return true;
		}
		if (!_bandLooked)
		{
			_bandLooked = true;
			_invSkip = M("Invites.Skip/1");
			_invMaxRank = M("Invites.MaxRank/1");
			if (_invSkip == null || _invMaxRank == null)
			{
				MpLog.Info("Offline clubs' events: iamgri's Invites.Skip/MaxRank not found; the bands are the mod's copy of 4.1.1's.");
			}
		}
		int num;
		int num2;
		try
		{
			object obj2 = System.Enum.ToObject(typeof(TournamentType), tier);
			num = ((_invSkip != null) ? ((int)_invSkip.Invoke(null, new object[1] { obj2 })) : (tier switch
			{
				3 => 24, 
				1 => 8, 
				_ => 100, 
			}));
			num2 = ((_invMaxRank != null) ? ((int)_invMaxRank.Invoke(null, new object[1] { obj2 })) : (tier switch
			{
				3 => 200, 
				1 => 64, 
				_ => int.MaxValue, 
			}));
		}
		catch
		{
			return true;
		}
		if (place > num)
		{
			return place <= num2;
		}
		return false;
	}

	private static System.Collections.Generic.List<OfflineEv> ReadOfflineEvents()
	{
		System.Collections.Generic.List<OfflineEv> list = new System.Collections.Generic.List<OfflineEv>();
		if (!(_invEvents.Invoke(null, null) is IList list2))
		{
			return list;
		}
		foreach (object item in list2)
		{
			if (item != null && _evT.GetValue(item) is DataTournament t && _evId.GetValue(item) is string id)
			{
				list.Add(new OfflineEv
				{
					T = t,
					Id = id,
					Start = (System.DateTime)_evStart.GetValue(item),
					End = (System.DateTime)_evEnd.GetValue(item),
					State = System.Convert.ToInt32(_evState.GetValue(item)),
					Open = (bool)_evOpen.GetValue(item),
					Close = (System.DateTime)_evCloseDay.GetValue(item),
					PreClose = (bool)_evPreClose.GetValue(item)
				});
			}
		}
		return list;
	}

	private static char StatusOf(string tourId, string team)
	{
		if (!(_invRecs.GetValue(null) is IDictionary dictionary) || !dictionary.Contains(tourId))
		{
			return '\0';
		}
		object obj = dictionary[tourId];
		if (obj == null || !(_recSt.GetValue(obj) is IDictionary dictionary2) || !dictionary2.Contains(team))
		{
			return '\0';
		}
		object obj2 = dictionary2[team];
		if (obj2 is char)
		{
			return (char)obj2;
		}
		return '\0';
	}

	private static void ForgetPreContracts()
	{
		_pcDeal = (_pcAiPass = (_pcDrop = (_pcLoadRecs = (_pcSaveRecs = null))));
		_pcRecs = (_pcRecPlayer = (_pcRecBuyer = (_pcRecSeller = null)));
	}

	private static void FindPreContracts(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		ForgetPreContracts();
		System.Type type = T("PreContracts");
		if (type == null)
		{
			missing.Add("PreContracts");
			return;
		}
		_pcDeal = M("PreContracts.Deal/5");
		if (_pcDeal == null)
		{
			missing.Add("PreContracts.Deal (managers' players stay open to AI pre-contracts)");
		}
		else
		{
			try
			{
				harmony.Patch(_pcDeal, new HarmonyMethod(typeof(Iamgri), "NoAiPreContractOnManagers")
				{
					priority = 800
				});
			}
			catch (System.Exception ex)
			{
				missing.Add("PreContracts.Deal (" + ex.GetBaseException().Message + ")");
				_pcDeal = null;
			}
		}
		_pcAiPass = M("PreContracts.AiPass/0");
		if (_pcAiPass == null)
		{
			missing.Add("PreContracts.AiPass (iamgri's AI pre-contracts see the managers' clubs)");
		}
		else
		{
			try
			{
				harmony.Patch(
					_pcAiPass,
					prefix: new HarmonyMethod(typeof(Iamgri), "BeforeAiPreContracts"),
					finalizer: new HarmonyMethod(typeof(Iamgri), "AfterAiPreContracts"));
			}
			catch (System.Exception ex2)
			{
				missing.Add("PreContracts.AiPass (" + ex2.GetBaseException().Message + ")");
				_pcAiPass = null;
			}
		}
		_pcDrop = M("PreContracts.Drop/1");
		_pcLoadRecs = M("PreContracts.LoadRecs/0");
		_pcSaveRecs = M("PreContracts.SaveRecs/0");
		_pcRecs = type.GetField("_recs", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		System.Type? nestedType = type.GetNestedType("Rec", BindingFlags.Public | BindingFlags.NonPublic);
		_pcRecPlayer = nestedType?.GetField("Player", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_pcRecBuyer = nestedType?.GetField("Buyer", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_pcRecSeller = nestedType?.GetField("Seller", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (_pcDrop == null || _pcLoadRecs == null || _pcSaveRecs == null || _pcRecs == null || _pcRecPlayer == null || _pcRecBuyer == null || _pcRecSeller == null)
		{
			missing.Add("PreContracts records (old AI pre-contracts on managers' players aren't cancelled)");
			_pcDrop = null;
		}
	}

	private static bool ManagersClub(string teamId)
	{
		if (string.IsNullOrEmpty(teamId) || !Session.Active)
		{
			return false;
		}
		if (Session.OwnerOfTeam(teamId) == null)
		{
			return AbsentClubs.Holds(teamId);
		}
		return true;
	}

	private static bool ManagersClubOrAcademy(DataTeam team)
	{
		if (team == null)
		{
			return false;
		}
		if (ManagersClub(team.Id))
		{
			return true;
		}
		try
		{
			if (team.IsAcademy)
			{
				DataTeam owner = DataTeam.ResolveOwningClub(team);
				return ManagersClub(owner?.Id);
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool NoAiPreContractOnManagers(object[] __args, ref bool __result)
	{
		if (!Session.Active || __args == null || __args.Length < 3)
		{
			return true;
		}
		DataTeam buyer = __args[1] as DataTeam;
		DataTeam seller = __args[2] as DataTeam;
		bool buyerIsHuman = ManagersClubOrAcademy(buyer);
		if (!buyerIsHuman && !ManagersClubOrAcademy(seller))
		{
			return true;
		}
		MpLog.Event("precontract-refused", (__args[0] as DataUser)?.Id + " " + seller?.Id + " -> " + buyer?.Id + (buyerIsHuman ? " (the buyer is a manager's club)" : ""));
		__result = false;
		return false;
	}

	private static void BeforeAiPreContracts(out bool __state)
	{
		__state = false;
		if (Session.Active && FirewallPatches.SharedLogicNow && Context.OnMainThread && !HumanClubsAside.Active)
		{
			HumanClubsAside.Forget();
			HumanClubsAside.Set(aside: true);
			__state = HumanClubsAside.Active;
		}
	}

	private static System.Exception AfterAiPreContracts(System.Exception __exception, bool __state)
	{
		if (__state)
		{
			HumanClubsAside.Set(aside: false);
		}
		return __exception;
	}

	internal static void CancelAiPreContractsOnManagers()
	{
		if (!Session.Active || _pcDrop == null)
		{
			return;
		}
		try
		{
			_pcLoadRecs.Invoke(null, null);
			if (!(_pcRecs.GetValue(null) is IDictionary { Count: not 0 } dictionary))
			{
				return;
			}
			System.Collections.Generic.List<(string, string, string, object)> list = new System.Collections.Generic.List<(string, string, string, object)>();
			foreach (DictionaryEntry item6 in dictionary)
			{
				object value = item6.Value;
				if (value != null)
				{
					string text = _pcRecPlayer.GetValue(value) as string;
					string text2 = _pcRecBuyer.GetValue(value) as string;
					string text3 = _pcRecSeller.GetValue(value) as string;
					if (text != null && ManagersClub(text3) && !ManagersClub(text2))
					{
						list.Add((text, text2, text3, value));
					}
				}
			}
			list.Sort(((string Player, string Buyer, string Seller, object Rec) a, (string Player, string Buyer, string Seller, object Rec) b) => string.CompareOrdinal(a.Player, b.Player));
			System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
			foreach (var item7 in list)
			{
				string item = item7.Item1;
				string item2 = item7.Item2;
				string item3 = item7.Item3;
				object item4 = item7.Item4;
				DataPlayer dataPlayer = DataBase<DataPlayers, DataPlayer>.Get(item);
				if (dataPlayer == null || dataPlayer.TeamId != item3)
				{
					continue;
				}
				int num = 0;
				Il2CppSystem.Collections.Generic.List<ContractOffer> contractTransfers = DataOffers.ContractTransfers;
				for (int num2 = ((contractTransfers != null) ? (contractTransfers.Count - 1) : (-1)); num2 >= 0; num2--)
				{
					ContractOffer contractOffer = contractTransfers[num2];
					if (contractOffer != null && contractOffer.UserId == item && contractOffer.TeamInput == item2 && contractOffer.TransferPrice == 0 && contractOffer.IsActiveNegolations)
					{
						contractTransfers.RemoveAt(num2);
						num++;
					}
				}
				_pcDrop.Invoke(null, new object[1] { item4 });
				string item5 = dataPlayer.Nick + " (" + NewTeam.Shown(item3) + " -> " + NewTeam.Shown(item2) + ")";
				list2.Add(item5);
				MpLog.Event("precontract-cancelled", $"{item} {item3} -> {item2}; {num} pending move(s) removed");
			}
			if (list2.Count > 0)
			{
				_pcSaveRecs.Invoke(null, null);
				try
				{
					AiMarketRules._liveTransfers = null;
					AiMarketRules._returningLoanees = null;
					AiMarketRules.InvalidateFrozenArrivalSellerCache();
					DataOffers._busyUsers = null;
				}
				catch (System.Exception ex)
				{
					MpLog.Info("Pre-contracts: resetting the transfer indexes - " + ex.GetBaseException().Message);
				}
				MpGame.Notice("Cancelled " + list2.Count + " AI pre-contract(s) with managers' players, which shared careers don't allow: " + string.Join(", ", list2) + ".");
			}
		}
		catch (System.Exception ex2)
		{
			Complain("cancelling AI pre-contracts with managers' players", ex2.GetBaseException().Message);
		}
	}

	private static void FindRenewalTerms(Harmony harmony, System.Collections.Generic.List<string> missing)
	{
		System.Type type = T("ContractTerms");
		System.Type type2 = type?.GetNestedType("Terms", BindingFlags.Public | BindingFlags.NonPublic);
		_ctKept = type?.GetField("_kept", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctLock = type?.GetField("_lk", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctDirty = type?.GetField("_dirty", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctTermsId = type2?.GetField("Id", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctTermsPlayer = type2?.GetField("Player", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctTermsTo = type2?.GetField("To", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		_ctLoad = M("ContractTerms.Load/0");
		_ctSave = M("ContractTerms.Save/0");
		_homeMyTeam = M("HomeData.MyTeamId/0");
		MethodInfo methodInfo = AccessTools.Method(typeof(ContractEngine), "AddToTransfer");
		if (_ctKept == null || _ctLock == null || _ctDirty == null || _ctTermsId == null || _ctTermsPlayer == null || _ctTermsTo == null || _ctTermsTo.FieldType != typeof(System.DateTime) || _ctLoad == null || _ctSave == null || _homeMyTeam == null || methodInfo == null)
		{
			_ctKept = null;
			missing.Add("ContractTerms (a renewal without a release clause keeps the old one)");
			return;
		}
		try
		{
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Iamgri), "AfterRenewalSigned")
			{
				priority = 0
			});
		}
		catch (System.Exception ex)
		{
			_ctKept = null;
			missing.Add("ContractTerms renewals (" + ex.GetBaseException().Message + ")");
		}
	}

	private static void AfterRenewalSigned(ContractOffer __0)
	{
		if (!Session.Active || __0 == null || _ctKept == null)
		{
			return;
		}
		try
		{
			if (__0.TypeContract != TypeContract.FULLTIME)
			{
				return;
			}
			DataPlayer dataPlayer = __0.User?.TryCast<DataPlayer>();
			if (dataPlayer == null)
			{
				return;
			}
			string text = _homeMyTeam.Invoke(null, null) as string;
			string text2 = OwningClubOf(__0.TeamInput);
			if (text == null || text2 != text || OwningClubOf(dataPlayer.TeamId) != text2)
			{
				return;
			}
			string id = dataPlayer.Id;
			string id2 = __0.Id;
			System.DateTime dateTime = new System.DateTime(GlobalValues.CurrentDate.Ticks).Date;
			try
			{
				System.DateTime date = new System.DateTime(__0.TransferDate.Ticks).Date;
				if (date > dateTime)
				{
					dateTime = date;
				}
			}
			catch
			{
			}
			_ctLoad.Invoke(null, null);
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			lock (_ctLock.GetValue(null))
			{
				if (!(_ctKept.GetValue(null) is IDictionary dictionary))
				{
					return;
				}
				foreach (DictionaryEntry item in dictionary)
				{
					object value = item.Value;
					if (value != null && !(_ctTermsPlayer.GetValue(value) as string != id) && !(_ctTermsId.GetValue(value) as string == id2))
					{
						System.DateTime dateTime2 = (System.DateTime)_ctTermsTo.GetValue(value);
						if (!(dateTime2 <= dateTime))
						{
							_ctTermsTo.SetValue(value, dateTime);
							list.Add((_ctTermsId.GetValue(value) as string) + " (to " + dateTime2.ToString("yyyy-MM-dd") + ")");
						}
					}
				}
				if (list.Count > 0)
				{
					_ctDirty.SetValue(null, true);
				}
			}
			if (list.Count > 0)
			{
				_ctSave.Invoke(null, null);
				MpLog.Event("renewal-terms", $"{dataPlayer.Nick}: the old contract's clause and bonuses end {dateTime:yyyy-MM-dd} - {string.Join(", ", list)}");
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Renewal terms", ex);
		}
	}

	private static string OwningClubOf(string teamId)
	{
		if (string.IsNullOrEmpty(teamId))
		{
			return null;
		}
		DataTeam dataTeam = DataBase<DataTeams, DataTeam>.Get(teamId);
		if (dataTeam != null && dataTeam.IsAcademy)
		{
			return DataTeam.ResolveOwningClub(dataTeam)?.Id;
		}
		return teamId;
	}
}
