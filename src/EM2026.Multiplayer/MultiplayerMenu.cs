using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using EM2026.Multiplayer.Net;
using Il2CppInterop.Runtime;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class MultiplayerMenu
{
	private sealed class Career
	{
		public string Slot;

		public string Text;

		public long Saved;
	}

	private static GameObject _canvas;

	private static TextMeshProUGUI _title;

	private static TextMeshProUGUI _info;

	private static Transform _list;

	private static GameObject _listRoot;

	private static GameObject _homeButtons;

	private static GameObject _back;

	private static GameObject _refresh;

	private static GameObject _directBar;

	private static TMP_InputField _directField;

	private static string _directText = "";

	private static GameObject _hostModeBtn;

	private static TextMeshProUGUI _hostModeLabel;

	private static bool _hostTcp;

	private static GameObject _managerBtn;

	private static TextMeshProUGUI _managerBtnLabel;

	private static GameObject _managerBar;

	private static TMP_InputField _managerField;

	private static string _managerText = "";

	private static string _managerReturnView = "home";

	private static string _view;

	private static float _nextButtonCheck;

	private static float _refreshAt;

	private static bool _startJoinChecked;

	public static void Step(bool planActive)
	{
		if (Time.unscaledTime < _nextButtonCheck && _view == null)
		{
			return;
		}
		if (!CareerFiles.MenuReady())
		{
			Hide();
			return;
		}
		if (Time.unscaledTime >= _nextButtonCheck)
		{
			_nextButtonCheck = Time.unscaledTime + 0.5f;
			try
			{
				EnsureButton();
			}
			catch (System.Exception ex)
			{
				MpLog.Error("Multiplayer button", ex);
				_nextButtonCheck = Time.unscaledTime + 30f;
			}
			if (!_startJoinChecked)
			{
				_startJoinChecked = true;
				SteamPresence.Hook();
				ulong? num = SteamPresence.JoinOnStart();
				if (num.HasValue && !planActive)
				{
					MpGame.JoinFriend(num.Value, "your friend");
				}
			}
		}
		if (planActive)
		{
			if (_canvas != null && _canvas.activeSelf)
			{
				ShowBusy();
			}
			return;
		}
		if (_view == "busy")
		{
			Hide();
		}
		if (_view == "join" && Time.unscaledTime >= _refreshAt)
		{
			ShowJoin();
		}
	}

	public static void Hide()
	{
		_view = null;
		if (_canvas != null && _canvas.activeSelf)
		{
			_canvas.SetActive(value: false);
		}
	}

	private static void EnsureButton()
	{
		GameObject gameObject = (UnityEngine.Object.FindAnyObjectByType(Il2CppType.Of<MainMenuInitializer>(), FindObjectsInactive.Exclude)?.TryCast<MainMenuInitializer>())?._loadGame;
		if (gameObject == null)
		{
			return;
		}
		Transform parent = gameObject.transform.parent;
		if (parent.Find("Multiplayer") != null)
		{
			Iamgri.EnsureMenuEntry();
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent);
		gameObject2.name = "Multiplayer";
		gameObject2.transform.SetSiblingIndex(gameObject.transform.GetSiblingIndex() + 1);
		foreach (Component componentsInChild in gameObject2.GetComponentsInChildren<Component>(includeInactive: true))
		{
			if (componentsInChild != null && componentsInChild.GetIl2CppType().Name == "LocalizeStringEvent")
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild);
			}
		}
		TMP_Text componentInChildren = gameObject2.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.text = "Мультиплеер";
		}
		Button component = gameObject2.GetComponent<Button>();
		component.onClick = new Button.ButtonClickedEvent();
		component.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(new System.Action(Open)));
		gameObject2.SetActive(value: true);
		MpLog.Info("Added the Multiplayer button to the main menu.");
	}

	internal static void OpenView(string view)
	{
		Open();
		if (!(_view == "message"))
		{
			if (view == "host")
			{
				ShowHost();
			}
			else if (view == "join")
			{
				ShowJoin();
			}
		}
	}

	public static void Open()
	{
		Build();
		_canvas.SetActive(value: true);
		ShowHome();
	}

	private static void Build()
	{
		if (_canvas != null)
		{
			return;
		}
		_canvas = MpUi.Canvas("EM2026 Multiplayer menu", 29000);
		MpUi.Shade(_canvas.transform);
		GameObject gameObject = MpUi.Panel(_canvas.transform, "Panel");
		MpUi.Place(gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 760f));
		_title = MpUi.Label(gameObject.transform, "Мультиплеер", 38f, TextAlignmentOptions.Center);
		MpUi.Place(_title.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(780f, 60f), new Vector2(0.5f, 1f));
		_info = MpUi.Label(gameObject.transform, "", 20f, TextAlignmentOptions.Top, MpUi.DimText);
		_info.enableWordWrapping = true;
		MpUi.Place(_info.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(760f, 110f), new Vector2(0.5f, 1f));
		_homeButtons = MpUi.Child(gameObject.transform, "Home");
		MpUi.Place(_homeButtons, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(520f, 200f));
		VerticalLayoutGroup verticalLayoutGroup = _homeButtons.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 24f;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandHeight = true;
		MpUi.Button(_homeButtons.transform, "Создать игру (Хост)", ShowHost, primary: true, 28f);
		MpUi.Button(_homeButtons.transform, "Присоединиться к другу", ShowJoin, primary: true, 28f);
		_directBar = MpUi.Child(gameObject.transform, "DirectConnect");
		MpUi.Place(_directBar, new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(780f, 52f), new Vector2(0.5f, 1f));
		_directField = MpUi.Input(_directBar.transform, "SteamID хоста (17 цифр) или IP:порт...", delegate(string s)
		{
			_directText = s ?? "";
		});
		MpUi.Place(_directField.gameObject, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(560f, 48f), new Vector2(0f, 0.5f));
		Button directBtn = MpUi.Button(_directBar.transform, "Подключиться", ConnectDirect, primary: true, 21f);
		MpUi.Place(directBtn.gameObject, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(204f, 48f), new Vector2(1f, 0.5f));
		_directBar.SetActive(value: false);

		_managerBar = MpUi.Child(gameObject.transform, "ManagerBar");
		MpUi.Place(_managerBar, new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(780f, 52f), new Vector2(0.5f, 1f));
		_managerField = MpUi.Input(_managerBar.transform, "Ник или имя вашего менеджера...", delegate(string s)
		{
			_managerText = s ?? "";
		});
		MpUi.Place(_managerField.gameObject, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(430f, 48f), new Vector2(0f, 0.5f));
		Button mgrSave = MpUi.Button(_managerBar.transform, "Сохранить", delegate
		{
			HumanManager.SetManagerName(_managerText);
			ReturnFromManager();
		}, primary: true, 20f);
		MpUi.Place(mgrSave.gameObject, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(160f, 48f), new Vector2(1f, 0.5f));
		Button mgrAuto = MpUi.Button(_managerBar.transform, "Как в Steam", delegate
		{
			HumanManager.SetManagerName("");
			ReturnFromManager();
		}, primary: false, 18f);
		MpUi.Place(mgrAuto.gameObject, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(160f, 48f), new Vector2(1f, 0.5f));
		_managerBar.SetActive(value: false);

		_list = MpUi.ScrollList(gameObject.transform, out _listRoot);
		MpUi.Fill(_listRoot, 40f, 40f, 220f, 110f);
		_back = MpUi.Button(gameObject.transform, "Назад", delegate
		{
			if (_view == "home" || _view == "busy" || _view == "message")
			{
				Hide();
			}
			else if (_view == "manager")
			{
				ReturnFromManager();
			}
			else
			{
				ShowHome();
			}
		}).gameObject;
		MpUi.Place(_back, new Vector2(0f, 0f), new Vector2(40f, 30f), new Vector2(200f, 56f), new Vector2(0f, 0f));
		Button mgrBtn = MpUi.Button(gameObject.transform, "Менеджер", delegate
		{
			_managerReturnView = (_view == "join") ? "join" : "home";
			ShowManager();
		}, primary: false, 19f);
		_managerBtn = mgrBtn.gameObject;
		_managerBtnLabel = mgrBtn.GetComponentInChildren<TextMeshProUGUI>();
		MpUi.Place(_managerBtn, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(320f, 56f), new Vector2(0.5f, 0f));
		_managerBtn.SetActive(value: false);
		_refresh = MpUi.Button(gameObject.transform, "Обновить", ShowJoin).gameObject;
		MpUi.Place(_refresh, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(200f, 56f), new Vector2(1f, 0f));
		Button hostMode = MpUi.Button(gameObject.transform, "Сеть: Steam P2P", delegate
		{
			_hostTcp = !_hostTcp;
			ShowHost();
		}, primary: false, 20f);
		_hostModeBtn = hostMode.gameObject;
		_hostModeLabel = hostMode.GetComponentInChildren<TextMeshProUGUI>();
		MpUi.Place(_hostModeBtn, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(290f, 56f), new Vector2(1f, 0f));
		_hostModeBtn.SetActive(value: false);
	}

	private static void ConnectDirect()
	{
		string raw = (_directText ?? "").Trim();
		if (raw.Length == 0)
		{
			_info.text = "Введите 17-значный SteamID хоста (работает даже если хост в Невидимке) или IP:порт для TCP/Radmin VPN.";
			return;
		}
		if (raw.Length >= 15 && ulong.TryParse(raw, out ulong steamId))
		{
			if (!SteamTransport.Available(out var why, fromMenu: true))
			{
				_info.text = why;
				return;
			}
			string tail = raw.Substring(raw.Length - 4);
			Hide();
			MpGame.JoinFriend(steamId, "Хост (..." + tail + ")");
			return;
		}
		string host = raw;
		int port = MpConfig.Port.Value;
		int colon = raw.LastIndexOf(':');
		if (colon > 0)
		{
			host = raw.Substring(0, colon).Trim();
			if (!int.TryParse(raw.Substring(colon + 1).Trim(), out port) || port < 1 || port > 65535)
			{
				_info.text = "Некорректный порт. Укажите число от 1 до 65535 (например, 26.10.20.30:27315).";
				return;
			}
		}
		if (host.IndexOf('.') >= 0 || string.Equals(host, "localhost", System.StringComparison.OrdinalIgnoreCase))
		{
			Hide();
			MpGame.JoinTcp(host, port, MpConfig.PlayerName.Value);
			return;
		}
		_info.text = "Не удалось распознать адрес. Введите 17-значный SteamID хоста или IP (например, 26.10.20.30:27315).";
	}

	private static void ShowBusy()
	{
		MpGame.MpPlan plan = MpGame.Plan;
		if (plan == null)
		{
			return;
		}
		string text = ((plan.Role == "host") ? "Запуск совместной карьеры." : ("Подключение к " + plan.HostName + "."));
		_info.text = text + " " + (MpGame.ProgressText ?? "Подождите...") + "\nЕсли загрузка зависла на 1–2 минуты, нажмите отмену и попробуйте снова.";
		if (!(_view == "busy"))
		{
			_view = "busy";
			_title.text = "Мультиплеер";
			_homeButtons.SetActive(value: false);
			_directBar.SetActive(value: false);
			_managerBar.SetActive(value: false);
			_managerBtn.SetActive(value: false);
			_hostModeBtn.SetActive(value: false);
			MpUi.Fill(_listRoot, 40f, 40f, 220f, 110f);
			_listRoot.SetActive(value: true);
			_refresh.SetActive(value: false);
			_back.GetComponentInChildren<TextMeshProUGUI>().text = "Закрыть";
			MpUi.Clear(_list);
			MpUi.Row(_list, (plan.Role == "host") ? "Остановить хост" : "Отменить подключение", delegate
			{
				MpGame.CancelPlan("cancelled from the menu");
				ShowHome();
			}, 64f);
		}
	}

	internal static void ShowMessage(string text)
	{
		try
		{
			Build();
			_canvas.SetActive(value: true);
			_view = "message";
			_title.text = "Мультиплеер";
			_info.text = text;
			_homeButtons.SetActive(value: false);
			_directBar.SetActive(value: false);
			_managerBar.SetActive(value: false);
			_managerBtn.SetActive(value: false);
			_hostModeBtn.SetActive(value: false);
			_listRoot.SetActive(value: false);
			_refresh.SetActive(value: false);
			_back.GetComponentInChildren<TextMeshProUGUI>().text = "Закрыть";
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Multiplayer panel message", ex);
		}
	}

	private static void ShowHome()
	{
		if (MpPlugin.DuplicateWarning != null)
		{
			ShowMessage(MpPlugin.DuplicateWarning);
			return;
		}
		if (MpGame.CareerOpenedAlone)
		{
			ShowMessage(MpGame.RestartFirst);
			return;
		}
		_view = "home";
		_title.text = "Мультиплеер";
		_info.text = "Совместная карьера через Steam (2–4 игрока). Каждый управляет своим клубом, день переходит вперёд, когда все нажали «Продолжить».";
		_homeButtons.SetActive(value: true);
		_directBar.SetActive(value: false);
		_managerBar.SetActive(value: false);
		_managerBtn.SetActive(value: true);
		if (_managerBtnLabel != null) _managerBtnLabel.text = HumanManager.ButtonCaption();
		_hostModeBtn.SetActive(value: false);
		_listRoot.SetActive(value: false);
		_refresh.SetActive(value: false);
		_back.GetComponentInChildren<TextMeshProUGUI>().text = "Закрыть";
	}

	private static void ShowHost()
	{
		_view = "host";
		_title.text = "Создать игру (Хост)";
		_info.text = _hostTcp
			? $"Режим TCP (LAN / Radmin VPN, порт {MpConfig.Port.Value}). Друг подключается по вашему IP без Steam."
			: "Режим Steam P2P. Друзья подключаются из списка или по вашему SteamID (работает даже если вы в Невидимке).";
		_homeButtons.SetActive(value: false);
		_directBar.SetActive(value: false);
		_managerBar.SetActive(value: false);
		_managerBtn.SetActive(value: false);
		_hostModeBtn.SetActive(value: true);
		if (_hostModeLabel != null)
		{
			_hostModeLabel.text = _hostTcp ? $"Сеть: TCP (:{MpConfig.Port.Value})" : "Сеть: Steam P2P";
		}
		MpUi.Fill(_listRoot, 40f, 40f, 220f, 110f);
		_listRoot.SetActive(value: true);
		_refresh.SetActive(value: false);
		_back.GetComponentInChildren<TextMeshProUGUI>().text = "Назад";
		MpUi.Clear(_list);
		if (!_hostTcp && !SteamTransport.Available(out var why, fromMenu: true))
		{
			MpUi.Row(_list, why, null, 80f, 19f);
			return;
		}
		System.Collections.Generic.List<Career> list = Careers();
		if (list.Count == 0)
		{
			MpUi.Row(_list, "Сохранений пока нет. Сначала создайте карьеру через «Новая игра».", null);
		}
		int tcpPort = _hostTcp ? MpConfig.Port.Value : 0;
		foreach (Career item in list)
		{
			string slot = item.Slot;
			MpUi.Row(_list, item.Text, delegate
			{
				Hide();
				MpGame.HostCareer(slot, tcpPort);
			}, 64f, 21f);
		}
	}

	private static void ShowJoin()
	{
		_view = "join";
		_refreshAt = Time.unscaledTime + 3f;
		_title.text = "Присоединиться к другу";
		_info.text = "Выберите друга из списка Steam ниже ИЛИ введите его SteamID (работает даже в Невидимке) / IP:порт:";
		_homeButtons.SetActive(value: false);
		_directBar.SetActive(value: true);
		_managerBar.SetActive(value: false);
		_managerBtn.SetActive(value: true);
		if (_managerBtnLabel != null) _managerBtnLabel.text = HumanManager.ButtonCaption();
		_hostModeBtn.SetActive(value: false);
		MpUi.Fill(_listRoot, 40f, 40f, 280f, 110f);
		_listRoot.SetActive(value: true);
		_refresh.SetActive(value: true);
		_back.GetComponentInChildren<TextMeshProUGUI>().text = "Назад";
		MpUi.Clear(_list);
		if (!SteamTransport.Available(out var why, fromMenu: true))
		{
			MpUi.Row(_list, why + " (Либо введите IP:порт выше для подключения через TCP/Radmin VPN.)", null, 80f, 18f);
			return;
		}
		System.Collections.Generic.List<SteamPresence.Host> list = SteamPresence.FriendsHosting();
		if (list.Count == 0)
		{
			MpUi.Row(_list, "В списке Steam-друзей сейчас никто не хостит. Если друг в Невидимке — введите его SteamID в поле выше!", null, 80f, 19f);
		}
		foreach (SteamPresence.Host item in list)
		{
			ulong id = item.Id;
			string name = item.Name;
			MpUi.Row(_list, string.IsNullOrEmpty(item.What) ? name : (name + "   (" + item.What + ")"), delegate
			{
				Hide();
				MpGame.JoinFriend(id, name);
			}, 64f);
		}
	}

	private static void ReturnFromManager()
	{
		if (_managerReturnView == "join")
		{
			ShowJoin();
		}
		else
		{
			ShowHome();
		}
	}

	private static void ShowManager()
	{
		_view = "manager";
		_title.text = "Выбор менеджера";
		_info.text = "Выберите одного из ваших сохранённых менеджеров ниже или введите своё имя. Оно отобразится в вашей шапке клуба, в комнате ожидания и в «Зоне игроков».";
		_homeButtons.SetActive(value: false);
		_directBar.SetActive(value: false);
		_managerBar.SetActive(value: true);
		_managerBtn.SetActive(value: false);
		_hostModeBtn.SetActive(value: false);
		_refresh.SetActive(value: false);
		_back.GetComponentInChildren<TextMeshProUGUI>().text = "Назад";
		_managerText = MpConfig.ManagerName?.Value ?? "";
		if (_managerField != null)
		{
			_managerField.text = _managerText;
		}
		MpUi.Fill(_listRoot, 40f, 40f, 280f, 110f);
		_listRoot.SetActive(value: true);
		MpUi.Clear(_list);
		System.Collections.Generic.List<HumanManager.SavedManager> saved = HumanManager.LoadSavedManagers();
		if (saved.Count == 0)
		{
			MpUi.Row(_list, "Сохранённых профилей менеджеров не найдено — введите свой ник в поле выше и нажмите «Сохранить».", null, 72f, 19f);
			return;
		}
		foreach (HumanManager.SavedManager m in saved)
		{
			string pickNick = m.Nick;
			bool active = string.Equals(MpConfig.ManagerName?.Value?.Trim(), pickNick, System.StringComparison.OrdinalIgnoreCase);
			MpUi.Row(_list, m.Label + (active ? "   (выбран)" : ""), delegate
			{
				HumanManager.SetManagerName(pickNick);
				ReturnFromManager();
			}, 54f, 22f);
		}
	}

	private static System.Collections.Generic.List<Career> Careers()
	{
		System.Collections.Generic.List<Career> list = new System.Collections.Generic.List<Career>();
		try
		{
			Il2CppSystem.Collections.Generic.Dictionary<string, SlotController.SlotMeta> slotMetas = SlotController._slotMetas;
			if (slotMetas == null)
			{
				return list;
			}
			Il2CppSystem.Collections.Generic.Dictionary<string, SlotController.SlotMeta>.Enumerator enumerator = slotMetas.GetEnumerator();
			while (enumerator.MoveNext())
			{
				SlotController.SlotMeta value = enumerator.Current.Value;
				if (value != null)
				{
					Il2CppSystem.DateTime inGameDate = value.InGameDate;
					string text = $"{value.TeamName}   {inGameDate.Day} {CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(inGameDate.Month)} {inGameDate.Year}   ({value.ManagerNick})";
					string text2 = SharedWith(enumerator.Current.Key);
					if (text2 != null)
					{
						text = text + "\nShared with " + text2;
					}
					list.Add(new Career
					{
						Slot = enumerator.Current.Key,
						Text = text,
						Saved = value.SaveTimeUTC.Ticks
					});
				}
			}
		}
		catch (System.Exception ex)
		{
			MpLog.Error("Listing careers", ex);
		}
		list.Sort((Career a, Career b) => b.Saved.CompareTo(a.Saved));
		return list;
	}

	private static string SharedWith(string slot)
	{
		try
		{
			string path = Path.Combine(CareerFiles.SlotFolder(slot), "MP_session.json");
			if (!File.Exists(path))
			{
				return null;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			if (jsonDocument.RootElement.TryGetProperty("Players", out var value) && value.ValueKind == JsonValueKind.Array)
			{
				System.Collections.Generic.List<string> list = (from n in value.EnumerateArray().Select(delegate(JsonElement p)
					{
						JsonElement jsonElement = p;
						JsonElement value3;
						return jsonElement.TryGetProperty("Name", out value3) ? value3.GetString() : null;
					})
					where !string.IsNullOrEmpty(n)
					select n).ToList();
				if (list.Count > 0)
				{
					return string.Join(", ", list);
				}
			}
			if (jsonDocument.RootElement.TryGetProperty("Humans", out var value2))
			{
				return string.Join(", ", value2.EnumerateArray().Select(delegate(JsonElement h)
				{
					JsonElement jsonElement = h;
					return jsonElement.GetString();
				}));
			}
		}
		catch
		{
		}
		return null;
	}
}
