using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EM2026.Multiplayer.Net;
using Il2CppInterop.Runtime;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class WaitingRoom
{
	private sealed class TeamItem
	{
		public string Id;

		public string Name;

		public int Ers;
	}

	private const int MaxTeamsShown = 80;

	private static GameObject _canvas;

	private static GameObject _listRoot;

	private static Image _shade;

	private static TextMeshProUGUI _title;

	private static TextMeshProUGUI _info;

	private static Transform _list;

	private static Button _start;

	private static Button _copyId;

	private static TextMeshProUGUI _copyIdLabel;

	private static float _copiedUntil;

	private static Button _mgrBtn;

	private static TextMeshProUGUI _mgrBtnLabel;

	private static GameObject _mgrBar;

	private static TMP_InputField _mgrField;

	private static string _mgrText = "";

	private static bool _mgrEditing;

	private static TMP_InputField _search;

	private static System.Collections.Generic.IReadOnlyList<string> _taken;

	private static string _note;

	private static string _filter = "";

	private static string _chosen;

	private static bool _picking;

	private static bool _dirty = true;

	private static int _creating;

	private static GameObject _form;

	private static TMP_InputField _newName;

	private static TMP_InputField _newTag;

	private static TextMeshProUGUI _formNote;

	private static int _difficultyAt = 2;

	private static bool _fill = true;

	private static string _newNameText = "";

	private static string _newTagText = "";

	private static System.Collections.Generic.List<TeamItem> _teams;

	private static TextMeshProUGUI _status;

	private static TextMeshProUGUI _startLabel;

	private static bool _starting;

	private static float _startingSince;

	private static float _filterDue = -1f;

	private static string _shown;

	private static readonly Color Amber = new Color(1f, 0.76f, 0.36f, 1f);

	private static readonly Color Green = new Color(0.45f, 0.9f, 0.55f, 1f);

	private static readonly Color Cyan = new Color(0.45f, 0.8f, 1f, 1f);

	private static readonly Color Red = new Color(1f, 0.47f, 0.43f, 1f);

	internal static bool Picking
	{
		get
		{
			if (_picking && _canvas != null)
			{
				return _canvas.activeSelf;
			}
			return false;
		}
	}

	public static void Step(NetSession net, bool started, string gettingReady = null)
	{
		if (started || (net != null && !net.Lobby) || (net == null && gettingReady == null))
		{
			Hide();
			return;
		}
		try
		{
			Build();
			if (!_canvas.activeSelf)
			{
				_canvas.SetActive(value: true);
				_dirty = true;
			}
			if (net == null)
			{
				Pre(gettingReady);
				return;
			}
			if (_filterDue > 0f && Time.unscaledTime >= _filterDue)
			{
				_filterDue = -1f;
				_dirty = true;
			}
			if (_starting && Time.unscaledTime - _startingSince > 120f)
			{
				_starting = false;
				_dirty = true;
			}
			string text = Signature(net);
			if (_dirty || text != _shown)
			{
				_dirty = false;
				_shown = text;
				Rebuild(net);
			}
			if (net.IsHost)
			{
				_start.interactable = net.CanStart && !_starting;
				if (_copyIdLabel != null && _copiedUntil > 0f && Time.unscaledTime >= _copiedUntil)
				{
					_copiedUntil = 0f;
					_copyIdLabel.text = "Скопировать код";
				}
			}
			if (_starting && (net.IsHost || !_picking))
			{
				Status("Загрузка совместной карьеры" + new string('.', 1 + (int)(Time.unscaledTime * 2.5f) % 3), Cyan);
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Waiting room", ex);
			Hide();
		}
	}

	public static void Refresh()
	{
		_dirty = true;
	}

	public static void Starting()
	{
		_starting = true;
		_startingSince = Time.unscaledTime;
		_dirty = true;
	}

	public static void NotStarting()
	{
		_starting = false;
		_dirty = true;
	}

	private static string Signature(NetSession net)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(net.IsHost ? 'h' : 'f').Append(_picking ? 'p' : '-').Append(_starting ? 's' : '-')
			.Append(_mgrEditing ? 'm' : '-')
			.Append(_creating)
			.Append('|')
			.Append(MpConfig.ManagerName?.Value ?? "")
			.Append('|')
			.Append(net.MyTeam)
			.Append('|')
			.Append(_chosen);
		foreach (Seat seat in net.Seats)
		{
			stringBuilder.Append('|').Append(seat.Team).Append(':')
				.Append(seat.Name)
				.Append(':')
				.Append(seat.Here ? '1' : '0');
		}
		return stringBuilder.ToString();
	}

	private static void Status(string text, Color colour)
	{
		if (_status != null && (_status.text != text || _status.color != colour))
		{
			_status.text = text;
			_status.color = colour;
		}
	}

	private static void Pre(string text)
	{
		if (_shown == "pre" && !_dirty)
		{
			_info.text = text;
			return;
		}
		_shown = "pre";
		_dirty = false;
		MpUi.Clear(_list);
		if (_form != null)
		{
			_form.SetActive(value: false);
		}
		_shade.color = new Color(0.02f, 0.03f, 0.05f, 0.92f);
		_title.text = "Совместная карьера";
		Status("Подготовка сессии...", Amber);
		_info.text = text;
		_search.gameObject.SetActive(value: false);
		_listRoot.SetActive(value: false);
		_start.gameObject.SetActive(value: false);
		if (_copyId != null) _copyId.gameObject.SetActive(value: false);
		if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
		if (_mgrBar != null) _mgrBar.SetActive(value: false);
	}

	public static void Failed(string text)
	{
		try
		{
			Build();
			if (!_canvas.activeSelf)
			{
				_canvas.SetActive(value: true);
				_shown = null;
			}
			if (!(_shown == "failed") || !(_info.text == text))
			{
				_shown = "failed";
				_dirty = false;
				_starting = false;
				_picking = false;
				MpUi.Clear(_list);
				if (_form != null)
				{
					_form.SetActive(value: false);
				}
				_shade.color = new Color(0.02f, 0.03f, 0.05f, 0.92f);
				_title.text = "Совместная карьера";
				Status("Не удалось запустить сессию", Red);
				_info.text = text;
				_search.gameObject.SetActive(value: false);
				_listRoot.SetActive(value: false);
				_start.gameObject.SetActive(value: true);
				if (_copyId != null) _copyId.gameObject.SetActive(value: false);
				if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
				if (_mgrBar != null) _mgrBar.SetActive(value: false);
				_start.interactable = true;
				if (_startLabel != null)
				{
					_startLabel.text = "OK";
				}
			}
		}
		catch (Exception ex)
		{
			MpLog.Error("Waiting room", ex);
			MpGame.DismissFailure();
			Hide();
		}
	}

	public static void Picked(string teamId)
	{
		_picking = false;
		_chosen = TeamName(teamId);
		_dirty = true;
	}

	public static void ShowPicker(System.Collections.Generic.IReadOnlyList<string> taken, string note)
	{
		_taken = taken;
		_note = note;
		_picking = true;
		_chosen = null;
		_creating = 0;
		_dirty = true;
	}

	public static void Hide()
	{
		_picking = false;
		_chosen = null;
		_starting = false;
		_mgrEditing = false;
		_shown = null;
		if (_canvas != null && _canvas.activeSelf)
		{
			_canvas.SetActive(value: false);
		}
	}

	private static void Build()
	{
		if (_canvas != null)
		{
			return;
		}
		_canvas = MpUi.Canvas("EM2026 Multiplayer waiting room", 29000);
		_shade = MpUi.Shade(_canvas.transform).GetComponent<Image>();
		GameObject gameObject = MpUi.Panel(_canvas.transform, "Panel");
		MpUi.Place(gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 800f));
		_title = MpUi.Label(gameObject.transform, "Комната ожидания", 38f, TextAlignmentOptions.Center);
		MpUi.Place(_title.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(780f, 56f), new Vector2(0.5f, 1f));
		_status = MpUi.Label(gameObject.transform, "", 26f, TextAlignmentOptions.Center, Amber);
		_status.fontStyle = FontStyles.Bold;
		MpUi.Place(_status.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(780f, 40f), new Vector2(0.5f, 1f));
		_info = MpUi.Label(gameObject.transform, "", 20f, TextAlignmentOptions.Top, MpUi.DimText);
		_info.enableWordWrapping = true;
		MpUi.Place(_info.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(760f, 80f), new Vector2(0.5f, 1f));
		_search = MpUi.Input(gameObject.transform, "Поиск команды...", delegate(string text)
		{
			_filter = text ?? "";
			_filterDue = Time.unscaledTime + 0.15f;
		});
		MpUi.Place(_search.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(760f, 50f), new Vector2(0.5f, 1f));
		_list = MpUi.ScrollList(gameObject.transform, out _listRoot);
		MpUi.Fill(_listRoot, 40f, 40f, 280f, 110f);
		_start = MpUi.Button(gameObject.transform, "Начать", delegate
		{
			if (_shown == "failed")
			{
				MpGame.DismissFailure();
				Hide();
			}
			else if (!_starting && !MpGame.StartWaitingRoom())
			{
				MpGame.Notice("Сессия пока не готова к запуску, попробуйте через секунду.");
			}
		}, primary: true, 28f);
		_startLabel = _start.GetComponentInChildren<TextMeshProUGUI>();
		MpUi.Place(_start.gameObject, new Vector2(0.5f, 0f), new Vector2(140f, 30f), new Vector2(280f, 60f), new Vector2(0.5f, 0f));
		_copyId = MpUi.Button(gameObject.transform, "Скопировать код", delegate
		{
			try
			{
				string code = HostConnectCode();
				if (!string.IsNullOrEmpty(code))
				{
					GUIUtility.systemCopyBuffer = code;
					if (_copyIdLabel != null)
					{
						_copyIdLabel.text = "Скопировано!";
						_copiedUntil = Time.unscaledTime + 2.5f;
					}
				}
			}
			catch
			{
			}
		}, primary: false, 22f);
		_copyIdLabel = _copyId.GetComponentInChildren<TextMeshProUGUI>();
		MpUi.Place(_copyId.gameObject, new Vector2(0.5f, 0f), new Vector2(-150f, 30f), new Vector2(260f, 60f), new Vector2(0.5f, 0f));
		_copyId.gameObject.SetActive(value: false);

		_mgrBtn = MpUi.Button(gameObject.transform, "Менеджер", delegate
		{
			_mgrEditing = !_mgrEditing;
			_mgrText = MpConfig.ManagerName?.Value ?? "";
			if (_mgrField != null) _mgrField.text = _mgrText;
			_dirty = true;
		}, primary: false, 20f);
		_mgrBtnLabel = _mgrBtn.GetComponentInChildren<TextMeshProUGUI>();
		MpUi.Place(_mgrBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(380f, 52f), new Vector2(0.5f, 0f));
		_mgrBtn.gameObject.SetActive(value: false);

		_mgrBar = MpUi.Child(gameObject.transform, "ManagerBar");
		MpUi.Place(_mgrBar, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(760f, 52f), new Vector2(0.5f, 1f));
		_mgrField = MpUi.Input(_mgrBar.transform, "Ник или имя вашего менеджера...", delegate(string s)
		{
			_mgrText = s ?? "";
		});
		MpUi.Place(_mgrField.gameObject, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(410f, 48f), new Vector2(0f, 0.5f));
		Button mgrSave = MpUi.Button(_mgrBar.transform, "Сохранить", delegate
		{
			HumanManager.SetManagerName(_mgrText);
			_mgrEditing = false;
			_dirty = true;
		}, primary: true, 20f);
		MpUi.Place(mgrSave.gameObject, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(160f, 48f), new Vector2(1f, 0.5f));
		Button mgrAuto = MpUi.Button(_mgrBar.transform, "Как в Steam", delegate
		{
			HumanManager.SetManagerName("");
			_mgrEditing = false;
			_dirty = true;
		}, primary: false, 18f);
		MpUi.Place(mgrAuto.gameObject, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(160f, 48f), new Vector2(1f, 0.5f));
		_mgrBar.SetActive(value: false);
	}

	private static string HostConnectCode()
	{
		if (MpGame.Plan != null && MpGame.Plan.Address != null)
		{
			return $"порт {MpGame.Plan.Port}";
		}
		try
		{
			ulong id = SteamTransport.LocalId;
			if (id != 0)
			{
				return id.ToString();
			}
		}
		catch
		{
		}
		return "";
	}

	private static void Rebuild(NetSession net)
	{
		MpUi.Clear(_list);
		if (!net.IsHost && _picking && net.MyTeam != null)
		{
			_picking = false;
		}
		_shade.color = (net.IsHost ? new Color(0f, 0f, 0f, 0.85f) : new Color(0.02f, 0.03f, 0.05f, 1f));
		if (_form != null)
		{
			_form.SetActive(!net.IsHost && _picking && _creating == 1 && !_mgrEditing);
		}
		if (_mgrBar != null)
		{
			_mgrBar.SetActive(value: false);
		}
		if (!net.IsHost && !_starting && _mgrEditing)
		{
			RebuildManagerPicker();
			return;
		}
		if (!net.IsHost && _picking && _creating == 1)
		{
			if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
			RebuildForm();
			return;
		}
		if (!net.IsHost && _picking && _creating == 2)
		{
			if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
			RebuildCountries();
			return;
		}
		if (!net.IsHost && _picking)
		{
			_title.text = "Выберите команду";
			Status("Выберите клуб, которым будете управлять", Cyan);
			_info.text = _note ?? "Занятые команды скрыты. Хост ждёт вашего выбора.";
			_search.gameObject.SetActive(value: true);
			_start.gameObject.SetActive(value: false);
			if (_copyId != null) _copyId.gameObject.SetActive(value: false);
			if (_mgrBtn != null)
			{
				_mgrBtn.gameObject.SetActive(value: true);
				if (_mgrBtnLabel != null) _mgrBtnLabel.text = HumanManager.ButtonCaption();
			}
			MpUi.Fill(_listRoot, 40f, 40f, 280f, 96f);
			_listRoot.SetActive(value: true);
			MpUi.Row(_list, "+  Создать свою команду", delegate
			{
				_creating = 1;
				_dirty = true;
			}, 52f);
			int num = 0;
			foreach (TeamItem item in Teams())
			{
				if ((_taken == null || !_taken.Contains(item.Id)) && (_filter.Length <= 0 || item.Name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0 || item.Id.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0))
				{
					if (++num > 80)
					{
						MpUi.Row(_list, "Найдено слишком много команд: уточните поиск.", null, 40f, 18f);
						break;
					}
					string id = item.Id;
					string name = item.Name;
					MpUi.Row(_list, $"{name}   VRS {item.Ers}", delegate
					{
						MpGame.ChooseTeam(id);
					}, 44f, 22f);
				}
			}
			if (num == 0)
			{
				MpUi.Row(_list, "Команды не найдены.", null, 40f, 18f);
			}
			return;
		}
		_search.gameObject.SetActive(value: false);
		_listRoot.SetActive(value: true);
		MpUi.Fill(_listRoot, 40f, 40f, 215f, (!_starting) ? 110 : 40);
		_title.text = "Комната ожидания";
		int num2 = net.Seats.Count((Seat s) => s.Here) + ((net.Seats.Count > 0 && !net.Seats[0].Here) ? 1 : 0);
		int count = net.Seats.Count;
		if (_starting)
		{
			_start.gameObject.SetActive(value: false);
			if (_copyId != null) _copyId.gameObject.SetActive(value: false);
			if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
			_info.text = "Синхронизация карьеры на всех ПК. Игра может не отвечать до минуты — это нормально, не закрывайте её.";
		}
		else if (net.IsHost)
		{
			_start.gameObject.SetActive(value: true);
			if (_mgrBtn != null) _mgrBtn.gameObject.SetActive(value: false);
			string code = HostConnectCode();
			if (_copyId != null)
			{
				_copyId.gameObject.SetActive(!string.IsNullOrEmpty(code));
			}
			if (_startLabel != null)
			{
				_startLabel.text = ((num2 <= 1) ? "Начать одному" : "Начать");
			}
			if (count > 1 && num2 >= count)
			{
				Status("Все в сборе — можно начинать", Green);
			}
			else
			{
				Status($"Ожидание игроков  —  {num2} из {count} здесь", Amber);
			}
			_info.text = string.IsNullOrEmpty(code)
				? "Друзья подключаются через «Мультиплеер → Присоединиться к другу». Нажмите «Начать», когда все в комнате."
				: $"Код для входа (работает даже в Невидимке): {code}. Друг вставляет его в «Присоединиться к другу» и нажимает «Подключиться».";
		}
		else
		{
			_start.gameObject.SetActive(value: false);
			if (_copyId != null) _copyId.gameObject.SetActive(value: false);
			if (_mgrBtn != null)
			{
				_mgrBtn.gameObject.SetActive(value: true);
				if (_mgrBtnLabel != null) _mgrBtnLabel.text = HumanManager.ButtonCaption();
			}
			if (net.MyTeam == null && _chosen != null)
			{
				Status("Вход за " + _chosen + "...", Amber);
				_info.text = "Хост подтверждает выбор команды.";
			}
			else if (net.MyTeam == null)
			{
				Status("Подключение к хосту...", Amber);
				_info.text = "Ожидаем ответ от хоста.";
			}
			else
			{
				Status("Ожидание запуска от хоста", Green);
				_info.text = $"Ваш клуб: {TeamName(net.MyTeam)}. В комнате {num2} из {count} менеджеров. Ждём, пока хост нажмёт «Начать».";
			}
		}
		for (int num3 = 0; num3 < net.Seats.Count; num3++)
		{
			Seat seat = net.Seats[num3];
			string text = (string.IsNullOrEmpty(seat.Name) ? "" : ("   " + seat.Name));
			bool flag = (net.IsHost && num3 == 0) || (!net.IsHost && seat.Team != null && seat.Team == net.MyTeam);
			string text2 = ((num3 == 0) ? "хост" : (seat.Here ? "в комнате" : "не в сети"));
			if (_starting && (num3 == 0 || seat.Here))
			{
				text2 = "загрузка";
			}
			MpUi.Row(_list, TeamName(seat.Team) + text + (flag ? "  (вы)" : "") + "   —   " + text2, null, 48f, 22f);
		}
	}

	private static void RebuildManagerPicker()
	{
		_title.text = "Выбор менеджера";
		Status("Выберите профиль менеджера или введите ник", Cyan);
		_info.text = "Это имя будет отображаться в шапке вашего клуба вместо стандартного менеджера команды.";
		_search.gameObject.SetActive(value: false);
		_start.gameObject.SetActive(value: false);
		if (_copyId != null) _copyId.gameObject.SetActive(value: false);
		if (_mgrBar != null) _mgrBar.SetActive(value: true);
		if (_mgrBtn != null)
		{
			_mgrBtn.gameObject.SetActive(value: true);
			if (_mgrBtnLabel != null) _mgrBtnLabel.text = "Назад";
		}
		_listRoot.SetActive(value: true);
		MpUi.Fill(_listRoot, 40f, 40f, 280f, 96f);
		System.Collections.Generic.List<HumanManager.SavedManager> saved = HumanManager.LoadSavedManagers();
		if (saved.Count == 0)
		{
			MpUi.Row(_list, "Сохранённых менеджеров пока нет — введите ник в поле выше и нажмите «Сохранить».", null, 64f, 19f);
			return;
		}
		foreach (HumanManager.SavedManager m in saved)
		{
			string pickNick = m.Nick;
			bool active = string.Equals(MpConfig.ManagerName?.Value?.Trim(), pickNick, StringComparison.OrdinalIgnoreCase);
			MpUi.Row(_list, m.Label + (active ? "   (выбран)" : ""), delegate
			{
				HumanManager.SetManagerName(pickNick);
				_mgrEditing = false;
				_dirty = true;
			}, 48f, 22f);
		}
	}

	private static void RebuildForm()
	{
		_title.text = "Создать свою команду";
		Status("Название и тег клуба", Cyan);
		_info.text = "Клуб стартует как новая команда в игре: бюджет по сложности, базовый персонал и 5 свободных агентов (если включено).";
		_search.gameObject.SetActive(value: false);
		_start.gameObject.SetActive(value: false);
		if (_copyId != null) _copyId.gameObject.SetActive(value: false);
		_listRoot.SetActive(value: false);
		if (_form == null)
		{
			_form = MpUi.Child(_title.transform.parent, "New team form");
			MpUi.Fill(_form, 40f, 40f, 215f, 40f);
			_newName = MpUi.Input(_form.transform, "Название команды (от 2 до 24 символов)", delegate(string t)
			{
				_newNameText = t ?? "";
			});
			MpUi.Place(_newName.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(760f, 50f), new Vector2(0.5f, 1f));
			_newTag = MpUi.Input(_form.transform, "Тег (от 2 до 5 символов)", delegate(string t)
			{
				_newTagText = t ?? "";
			});
			MpUi.Place(_newTag.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(760f, 50f), new Vector2(0.5f, 1f));
			Button difficulty = MpUi.Button(_form.transform, "", null, primary: false, 22f);
			MpUi.Place(difficulty.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(760f, 56f), new Vector2(0.5f, 1f));
			Button roster = MpUi.Button(_form.transform, "", null, primary: false, 22f);
			MpUi.Place(roster.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(760f, 56f), new Vector2(0.5f, 1f));
			Action labels = delegate
			{
				difficulty.GetComponentInChildren<TextMeshProUGUI>().text = "Старт: " + NewTeam.Difficulties[_difficultyAt].Label + "   (нажмите для смены)";
				roster.GetComponentInChildren<TextMeshProUGUI>().text = (_fill ? "Состав: 5 свободных агентов со старта" : "Состав: пустой, подпишете сами") + "   (нажмите для смены)";
			};
			difficulty.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>((Action)delegate
			{
				_difficultyAt = (_difficultyAt + 1) % NewTeam.Difficulties.Length;
				labels();
			}));
			roster.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>((Action)delegate
			{
				_fill = !_fill;
				labels();
			}));
			labels();
			_formNote = MpUi.Label(_form.transform, "", 20f, TextAlignmentOptions.Center, new Color(1f, 0.72f, 0.35f, 1f));
			MpUi.Place(_formNote.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -295f), new Vector2(760f, 40f), new Vector2(0.5f, 1f));
			MpUi.Place(MpUi.Button(_form.transform, "Далее: выбрать страну", delegate
			{
				string text = NewTeam.Problem(_newNameText, _newTagText);
				if (text != null)
				{
					_formNote.text = text;
				}
				else
				{
					_formNote.text = "";
					_creating = 2;
					_filter = "";
					_search.text = "";
					_dirty = true;
				}
			}, primary: true).gameObject, new Vector2(0.5f, 0f), new Vector2(170f, 10f), new Vector2(320f, 58f), new Vector2(0.5f, 0f));
			MpUi.Place(MpUi.Button(_form.transform, "Назад к командам", delegate
			{
				_creating = 0;
				_dirty = true;
			}, primary: false, 22f).gameObject, new Vector2(0.5f, 0f), new Vector2(-170f, 10f), new Vector2(320f, 58f), new Vector2(0.5f, 0f));
		}
		_form.SetActive(value: true);
	}

	private static void RebuildCountries()
	{
		_title.text = "Страна команды";
		Status("Выберите страну клуба", Cyan);
		_info.text = _newNameText.Trim() + " [" + _newTagText.Trim() + "]. Свободные агенты на старте будут подбираться преимущественно из этой страны.";
		_search.gameObject.SetActive(value: true);
		_start.gameObject.SetActive(value: false);
		if (_copyId != null) _copyId.gameObject.SetActive(value: false);
		_listRoot.SetActive(value: true);
		MpUi.Fill(_listRoot, 40f, 40f, 280f, 40f);
		MpUi.Row(_list, "<  Назад", delegate
		{
			_creating = 1;
			_filter = "";
			_dirty = true;
		}, 44f, 22f);
		int num = 0;
		foreach (string item in NewTeam.Countries())
		{
			if (_filter.Length <= 0 || item.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				num++;
				string c = item;
				MpUi.Row(_list, c, delegate
				{
					NewTeam.Spec s = new NewTeam.Spec
					{
						Name = _newNameText,
						Tag = _newTagText,
						Country = c,
						Difficulty = NewTeam.Difficulties[_difficultyAt].Difficulty,
						Fill = _fill
					};
					_creating = 0;
					MpGame.ChooseTeam(NewTeam.Encode(s));
				}, 44f, 22f);
			}
		}
		if (num == 0)
		{
			MpUi.Row(_list, "No country matches.", null, 40f, 18f);
		}
	}

	private static System.Collections.Generic.List<TeamItem> Teams()
	{
		if (_teams != null)
		{
			return _teams;
		}
		System.Collections.Generic.List<TeamItem> list = new System.Collections.Generic.List<TeamItem>();
		Il2CppSystem.Collections.Generic.IReadOnlyList<DataTeam> list2 = DataBase<DataTeams, DataTeam>.List;
		int count = list2.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<DataTeam>>().Count;
		for (int i = 0; i < count; i++)
		{
			DataTeam dataTeam = list2[i];
			if (dataTeam != null && !dataTeam.IsAcademy && !string.IsNullOrEmpty(dataTeam.Id))
			{
				list.Add(new TeamItem
				{
					Id = dataTeam.Id,
					Name = (string.IsNullOrEmpty(dataTeam.Name) ? dataTeam.Id : dataTeam.Name),
					Ers = dataTeam.ERS
				});
			}
		}
		list.Sort((TeamItem a, TeamItem b) => (b.Ers != a.Ers) ? b.Ers.CompareTo(a.Ers) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
		return _teams = list;
	}

	private static string TeamName(string id)
	{
		return NewTeam.DisplayName(id) ?? DataBase<DataTeams, DataTeam>.Get(id)?.Name ?? id;
	}

	private static string TeamIdOf(string name)
	{
		return Teams().FirstOrDefault((TeamItem t) => t.Name == name)?.Id;
	}
}
