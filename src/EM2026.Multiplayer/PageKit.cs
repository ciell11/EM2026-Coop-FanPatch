using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class PageKit
{
	private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	internal static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private static MethodInfo _dress;

	private static MethodInfo _addText;

	private static Assembly _kitAsm;

	internal static uint Text => 4109761535u;

	internal static uint PanelBg => Theme("PanelBg", 370878463u);

	internal static uint PageBg => Theme("Page", 252909311u);

	internal static uint Line => Theme("Line", 3031039780u);

	internal static uint Soft => Theme("SoftText", 2846999295u);

	internal static uint Dim => Theme("DimText", 2139660031u);

	internal static uint Good => Theme("Good", 1876141567u);

	internal static uint Bad => Theme("Bad", 3766123263u);

	internal static uint Gold => Theme("Gold", 3871898367u);

	internal static uint PillGood => Theme("PillGood", 782134271u);

	internal static uint PillBad => Theme("PillBad", 3293007871u);

	internal static uint PillMid => Theme("PillMid", 3031039800u);

	internal static uint HeadBg => Theme("HeadBg", 56u);

	internal static uint Well => Theme("Well", 337979135u);

	internal static uint Accent
	{
		get
		{
			try
			{
				Type type = Iamgri.CoreType("ButtonSkin");
				object obj = type?.GetProperty("Accent", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) ?? type?.GetField("Accent", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
				if (obj is uint)
				{
					return (uint)obj;
				}
			}
			catch
			{
			}
			return 2358312959u;
		}
	}

	internal static Transform ScrollPage(GameObject root)
	{
		Image image = root.AddComponent<Image>();
		image.color = C(PageBg);
		image.raycastTarget = true;
		GameObject gameObject = MpUi.Child(root.transform, "Scroll");
		MpUi.Fill(gameObject);
		gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
		ScrollRect scrollRect = gameObject.AddComponent<ScrollRect>();
		GameObject gameObject2 = MpUi.Child(gameObject.transform, "View");
		MpUi.Fill(gameObject2, 0f, 16f);
		gameObject2.AddComponent<RectMask2D>();
		GameObject gameObject3 = MpUi.Child(gameObject2.transform, "Content");
		RectTransform component = gameObject3.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.pivot = new Vector2(0.5f, 1f);
		component.anchoredPosition = Vector2.zero;
		component.sizeDelta = Vector2.zero;
		VerticalLayoutGroup verticalLayoutGroup = gameObject3.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 14f;
		verticalLayoutGroup.padding = new RectOffset(10, 10, 6, 28);
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		gameObject3.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		scrollRect.content = component;
		scrollRect.viewport = gameObject2.GetComponent<RectTransform>();
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.inertia = false;
		scrollRect.scrollSensitivity = 40f;
		ScrollBar(gameObject, scrollRect);
		return gameObject3.transform;
	}

	private static void ScrollBar(GameObject scroll, ScrollRect sr)
	{
		try
		{
			GameObject gameObject = MpUi.Child(scroll.transform, "Bar");
			RectTransform component = gameObject.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(1f, 0f);
			component.anchorMax = new Vector2(1f, 1f);
			component.pivot = new Vector2(1f, 0.5f);
			component.sizeDelta = new Vector2(6f, -12f);
			component.anchoredPosition = new Vector2(-2f, 0f);
			gameObject.AddComponent<Image>().color = C((Line & 0xFFFFFF00u) | 0x18);
			GameObject gameObject2 = MpUi.Child(gameObject.transform, "Area");
			MpUi.Fill(gameObject2);
			GameObject gameObject3 = MpUi.Child(gameObject2.transform, "Handle");
			MpUi.Fill(gameObject3);
			Image image = gameObject3.AddComponent<Image>();
			image.color = C((Soft & 0xFFFFFF00u) | 0x70);
			Scrollbar scrollbar = gameObject.AddComponent<Scrollbar>();
			scrollbar.handleRect = gameObject3.GetComponent<RectTransform>();
			scrollbar.targetGraphic = image;
			scrollbar.direction = Scrollbar.Direction.BottomToTop;
			sr.verticalScrollbar = scrollbar;
			sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		}
		catch
		{
		}
	}

	internal static void Tabs(Transform parent, IEnumerable<(string Label, bool On, Action Click)> tabs, string caption = null)
	{
		GameObject gameObject = MpUi.Child(parent, "Tabs");
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 8f;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = true;
		Fixed(gameObject, -1f, 40f);
		foreach (var tab in tabs)
		{
			string item = tab.Label;
			bool item2 = tab.On;
			Action item3 = tab.Click;
			GameObject gameObject2 = MpUi.Child(gameObject.transform, "Tab");
			Fixed(gameObject2, Math.Max(110f, 10.5f * (float)item.Length + 46f), 40f);
			Dress(Bg(gameObject2), item2 ? Well : 0u, item2 ? 1u : 0u, 10f);
			Clickable(gameObject2, item3);
			Txt(gameObject2, item, 16f, item2, TextAlignmentOptions.Center, item2 ? Text : Soft);
		}
		MpUi.Child(gameObject.transform, "Gap").AddComponent<LayoutElement>().flexibleWidth = 1f;
		if (!string.IsNullOrEmpty(caption))
		{
			GameObject gameObject3 = MpUi.Child(gameObject.transform, "Caption");
			Fixed(gameObject3, 700f, 40f);
			Place(Txt(gameObject3, caption, 14f, bold: false, TextAlignmentOptions.MidlineRight, Soft), 0f, 0f, 0f, 0f, -1f);
		}
	}

	internal static void Clickable(GameObject go, Action click)
	{
		if (click != null)
		{
			Image image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
			image.color = new Color(0f, 0f, 0f, 0f);
			Button button = go.AddComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.None;
			button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(click));
		}
	}

	internal static void Stat(Transform parent, string label, string corner, string value, string sub, float valueSize = 34f)
	{
		GameObject gameObject = MpUi.Child(parent, "Stat");
		Fixed(gameObject, -1f, 118f);
		Dress(Bg(gameObject), PanelBg, 1u, 14f);
		Place(Txt(gameObject, label, 13f, bold: true, TextAlignmentOptions.TopLeft, Soft, 3f), 22f, 16f, 22f, 0f, 22f);
		Place(Txt(gameObject, corner, 14f, bold: true, TextAlignmentOptions.TopRight, Soft), 22f, 15f, 22f, 0f, 22f);
		Place(Txt(gameObject, value, valueSize, bold: true, TextAlignmentOptions.MidlineLeft, Text), 22f, 40f, 22f, 0f, 46f);
		Place(Txt(gameObject, sub, 14f, bold: false, TextAlignmentOptions.TopLeft, Dim), 22f, 86f, 22f, 0f, 22f);
	}

	internal static Transform HRow(Transform parent, string name)
	{
		GameObject gameObject = MpUi.Child(parent, name);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 14f;
		horizontalLayoutGroup.childAlignment = TextAnchor.UpperLeft;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = true;
		return gameObject.transform;
	}

	internal static Transform Card(Transform parent, string title, string caption, float width)
	{
		GameObject gameObject = MpUi.Child(parent, "Card");
		Dress(Bg(gameObject), PanelBg, 1u, 14f);
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.padding = new RectOffset(22, 22, 14, 18);
		verticalLayoutGroup.spacing = 2f;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		if (width > 0f)
		{
			layoutElement.preferredWidth = width;
			layoutElement.minWidth = width;
			layoutElement.flexibleWidth = 0f;
		}
		else
		{
			layoutElement.minWidth = 300f;
			layoutElement.flexibleWidth = 1f;
		}
		GameObject gameObject2 = MpUi.Child(gameObject.transform, "Title");
		Fixed(gameObject2, -1f, 44f);
		Place(Txt(gameObject2, title, 21f, bold: true, TextAlignmentOptions.MidlineLeft, Text), 0f, 0f, 0f, 0f, -1f);
		if (!string.IsNullOrEmpty(caption))
		{
			Place(Txt(gameObject2, caption, 14f, bold: false, TextAlignmentOptions.MidlineRight, Soft), 0f, 0f, 0f, 0f, -1f);
		}
		return gameObject.transform;
	}

	internal static void Head(Transform card, params (string Text, float Width)[] cols)
	{
		HeadSort(card, null, cols);
	}

	internal static void HeadSort(Transform card, Action<int> sort, params (string Text, float Width)[] cols)
	{
		GameObject gameObject = Row(card, 34f, line: false);
		Dress(Bg(gameObject), HeadBg, 0u, 8f);
		for (int i = 0; i < cols.Length; i++)
		{
			(string Text, float Width) tuple = cols[i];
			string item = tuple.Text;
			float item2 = tuple.Width;
			GameObject go = Cell(gameObject, item, item2, 12f, bold: true, Soft, TextAlignmentOptions.MidlineLeft, 2f);
			if (sort != null && !string.IsNullOrEmpty(item))
			{
				int col = i;
				Clickable(go, delegate
				{
					sort(col);
				});
			}
		}
	}

	internal static GameObject Row(Transform card, float height, bool line = true)
	{
		GameObject gameObject = MpUi.Child(card, "Row");
		Fixed(gameObject, -1f, height);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 12f;
		horizontalLayoutGroup.padding = new RectOffset(12, 12, 0, 0);
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = true;
		if (line)
		{
			GameObject gameObject2 = MpUi.Child(gameObject.transform, "Line");
			gameObject2.AddComponent<LayoutElement>().ignoreLayout = true;
			RectTransform component = gameObject2.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(0f, 0f);
			component.anchorMax = new Vector2(1f, 0f);
			component.pivot = new Vector2(0.5f, 0f);
			component.sizeDelta = new Vector2(0f, 1f);
			component.anchoredPosition = Vector2.zero;
			Image image = gameObject2.AddComponent<Image>();
			image.color = C(Line);
			image.raycastTarget = false;
		}
		return gameObject;
	}

	internal static GameObject Cell(GameObject row, string text, float width, float size, bool bold, uint colour, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float spacing = 0f)
	{
		GameObject gameObject = Slot(row, width);
		Place(Txt(gameObject, text, size, bold, align, colour, spacing), 0f, 0f, 0f, 0f, -1f);
		return gameObject;
	}

	internal static GameObject Slot(GameObject row, float width)
	{
		GameObject gameObject = MpUi.Child(row.transform, "Cell");
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		if (width > 0f)
		{
			layoutElement.preferredWidth = width;
			layoutElement.minWidth = width;
			layoutElement.flexibleWidth = 0f;
			return gameObject;
		}
		layoutElement.minWidth = 120f;
		layoutElement.flexibleWidth = 1f;
		return gameObject;
	}

	internal static void Pill(GameObject row, string text, float width, uint fill)
	{
		PillIn(Slot(row, width), text, fill, 0f, 0f);
	}

	internal static void PillIn(GameObject cell, string text, uint fill, float x, float w)
	{
		GameObject gameObject = MpUi.Child(cell.transform, "Shape");
		RectTransform component = gameObject.GetComponent<RectTransform>();
		if (w > 0f)
		{
			component.anchorMin = new Vector2(0f, 0.5f);
			component.anchorMax = new Vector2(0f, 0.5f);
			component.pivot = new Vector2(0f, 0.5f);
			component.sizeDelta = new Vector2(w, 26f);
			component.anchoredPosition = new Vector2(x, 0f);
		}
		else
		{
			component.anchorMin = new Vector2(0f, 0.5f);
			component.anchorMax = new Vector2(1f, 0.5f);
			component.pivot = new Vector2(0.5f, 0.5f);
			component.sizeDelta = new Vector2(0f, 26f);
			component.anchoredPosition = Vector2.zero;
		}
		Dress(gameObject, fill, 0u, 8f);
		Place(Txt(gameObject, text, 14f, bold: true, TextAlignmentOptions.Center, Text), 0f, 0f, 0f, 0f, -1f);
	}

	internal static GameObject Btn(GameObject row, string text, float width, Action click, bool accent = false)
	{
		GameObject gameObject = MpUi.Child(Slot(row, width).transform, "Btn");
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0.5f);
		component.anchorMax = new Vector2(1f, 0.5f);
		component.pivot = new Vector2(0.5f, 0.5f);
		component.sizeDelta = new Vector2(0f, 30f);
		component.anchoredPosition = Vector2.zero;
		Dress(Bg(gameObject), (click == null) ? ((Well & 0xFFFFFF00u) | 0x60) : (accent ? ((Accent & 0xFFFFFF00u) | 0xC0) : Well), (click != null) ? 1u : 0u, 8f);
		Clickable(gameObject, click);
		Place(Txt(gameObject, text, 14f, bold: true, TextAlignmentOptions.Center, (click == null) ? Dim : Text), 0f, 0f, 0f, 0f, -1f);
		return gameObject;
	}

	internal static void Bar(GameObject row, double share, float width)
	{
		GameObject gameObject = Slot(row, width);
		float num = width - 52f;
		GameObject gameObject2 = MpUi.Child(gameObject.transform, "Track");
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0.5f);
		component.anchorMax = new Vector2(0f, 0.5f);
		component.pivot = new Vector2(0f, 0.5f);
		component.sizeDelta = new Vector2(num, 6f);
		component.anchoredPosition = Vector2.zero;
		Dress(gameObject2, Well, 0u, 3f);
		GameObject gameObject3 = MpUi.Child(gameObject.transform, "Fill");
		RectTransform component2 = gameObject3.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0.5f);
		component2.anchorMax = new Vector2(0f, 0.5f);
		component2.pivot = new Vector2(0f, 0.5f);
		component2.sizeDelta = new Vector2(Math.Max(6f, num * (float)Math.Max(0.0, Math.Min(1.0, share))), 6f);
		component2.anchoredPosition = Vector2.zero;
		Dress(gameObject3, Accent, 0u, 3f);
		Place(Txt(gameObject, Math.Round(share * 100.0).ToString("0", Inv) + "%", 15f, bold: false, TextAlignmentOptions.MidlineRight, Text), 0f, 0f, 0f, 0f, -1f);
	}

	internal static void Note(Transform card, string text, uint colour)
	{
		GameObject gameObject = MpUi.Child(card, "Note");
		float height = 22f * (float)Math.Max(1, (int)Math.Ceiling((double)text.Length / 150.0)) + 12f;
		Fixed(gameObject, -1f, height);
		TMP_Text tMP_Text = Txt(gameObject, text, 15f, bold: false, TextAlignmentOptions.TopLeft, colour);
		if (tMP_Text != null)
		{
			tMP_Text.enableWordWrapping = true;
			tMP_Text.overflowMode = TextOverflowModes.Overflow;
		}
		Place(tMP_Text, 0f, 6f, 0f, 0f, -1f);
	}

	internal static void Fixed(GameObject go, float width, float height)
	{
		LayoutElement layoutElement = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
		if (width > 0f)
		{
			layoutElement.preferredWidth = width;
			layoutElement.minWidth = width;
		}
		else
		{
			layoutElement.flexibleWidth = 1f;
		}
		layoutElement.preferredHeight = height;
		layoutElement.minHeight = height;
		layoutElement.flexibleHeight = 0f;
	}

	internal static GameObject Bg(GameObject go)
	{
		GameObject gameObject = MpUi.Child(go.transform, "Bg");
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		gameObject.transform.SetAsFirstSibling();
		MpUi.Fill(gameObject);
		return gameObject;
	}

	internal static void Place(TMP_Text t, float left, float top, float right, float bottom, float height)
	{
		if (!(t == null))
		{
			RectTransform rectTransform = t.rectTransform;
			if (height < 0f)
			{
				rectTransform.anchorMin = Vector2.zero;
				rectTransform.anchorMax = Vector2.one;
				rectTransform.pivot = new Vector2(0.5f, 0.5f);
				rectTransform.offsetMin = new Vector2(left, bottom);
				rectTransform.offsetMax = new Vector2(0f - right, 0f - top);
			}
			else
			{
				rectTransform.anchorMin = new Vector2(0f, 1f);
				rectTransform.anchorMax = new Vector2(1f, 1f);
				rectTransform.pivot = new Vector2(0.5f, 1f);
				rectTransform.offsetMin = new Vector2(left, 0f - top - height);
				rectTransform.offsetMax = new Vector2(0f - right, 0f - top);
			}
		}
	}

	private static void LookUpKit()
	{
		Assembly currentAsm = Iamgri.CoreType("UiKit")?.Assembly;
		if (currentAsm != null && currentAsm == _kitAsm && (_dress != null || _addText != null))
		{
			return;
		}
		if (currentAsm == null && _kitAsm != null)
		{
			return;
		}
		_kitAsm = currentAsm;
		_dress = null;
		_addText = null;
		try
		{
			_dress = Iamgri.CoreType("Cards")?.GetMethod("Dress", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
			{
				typeof(GameObject),
				typeof(uint),
				typeof(uint),
				typeof(float)
			}, null);
			_addText = Iamgri.CoreType("UiKit")?.GetMethod("AddText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[6]
			{
				typeof(GameObject),
				typeof(string),
				typeof(float),
				typeof(bool),
				typeof(TextAlignmentOptions),
				typeof(uint)
			}, null);
		}
		catch
		{
		}
		if (currentAsm != null && (_dress == null || _addText == null))
		{
			MpLog.Info("Pages: iamgri's UI kit not found (" + ((_dress == null) ? "Cards.Dress " : "") + ((_addText == null) ? "UiKit.AddText" : "") + "); plain panels and text instead.");
		}
	}

	internal static Image Dress(GameObject go, uint fill, uint line, float radius)
	{
		LookUpKit();
		if (_dress != null)
		{
			try
			{
				return _dress.Invoke(null, new object[4] { go, fill, line, radius }) as Image;
			}
			catch (Exception ex)
			{
				_dress = null;
				MpLog.Info("Pages: Cards.Dress - " + ex.GetBaseException().Message);
			}
		}
		Image obj = go.GetComponent<Image>() ?? go.AddComponent<Image>();
		obj.color = C(fill);
		obj.raycastTarget = false;
		return obj;
	}

	internal static TMP_Text Txt(GameObject parent, string text, float size, bool bold, TextAlignmentOptions align, uint colour, float spacing = 0f)
	{
		LookUpKit();
		GameObject gameObject = MpUi.Child(parent.transform, "T");
		TMP_Text tMP_Text = null;
		if (_addText != null)
		{
			try
			{
				tMP_Text = _addText.Invoke(null, new object[6]
				{
					gameObject,
					text ?? "",
					size,
					bold,
					align,
					colour
				}) as TMP_Text;
			}
			catch (Exception ex)
			{
				_addText = null;
				MpLog.Info("Pages: UiKit.AddText - " + ex.GetBaseException().Message);
			}
		}
		if (tMP_Text == null)
		{
			TextMeshProUGUI textMeshProUGUI = gameObject.GetComponent<TextMeshProUGUI>() ?? gameObject.AddComponent<TextMeshProUGUI>();
			if (MpUi.Font != null)
			{
				textMeshProUGUI.font = MpUi.Font;
			}
			textMeshProUGUI.fontSize = size;
			textMeshProUGUI.fontStyle = (bold ? FontStyles.Bold : FontStyles.Normal);
			textMeshProUGUI.alignment = align;
			textMeshProUGUI.enableWordWrapping = false;
			textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
			textMeshProUGUI.richText = true;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.text = text ?? "";
			textMeshProUGUI.color = C(colour);
			tMP_Text = textMeshProUGUI;
		}
		if (spacing != 0f)
		{
			tMP_Text.characterSpacing = spacing;
		}
		return tMP_Text;
	}

	private static uint Theme(string name, uint fallback)
	{
		try
		{
			Type type = Iamgri.CoreType("Theme");
			object obj = type?.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) ?? type?.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
			if (obj is uint)
			{
				return (uint)obj;
			}
		}
		catch
		{
		}
		return fallback;
	}

	internal static Color C(uint rgba)
	{
		return new Color((float)((rgba >> 24) & 0xFF) / 255f, (float)((rgba >> 16) & 0xFF) / 255f, (float)((rgba >> 8) & 0xFF) / 255f, (float)(rgba & 0xFF) / 255f);
	}

	internal static string Hex(uint rgba)
	{
		return (rgba >> 8).ToString("X6", Inv);
	}

	internal static string Money(long v)
	{
		double num = Math.Abs((double)v);
		string text = ((num >= 1000000.0) ? ((num / 1000000.0).ToString((num >= 10000000.0) ? "0.0" : "0.00", Inv) + "M") : ((!(num >= 1000.0)) ? num.ToString("0", Inv) : ((num / 1000.0).ToString((num >= 100000.0) ? "0" : "0.#", Inv) + "K")));
		return ((v < 0) ? "-$" : "$") + text;
	}

	internal static string Day(DateTime d)
	{
		return d.ToString("d MMM yyyy", Inv);
	}

	internal static string Range(DateTime a, DateTime b)
	{
		if (a.Date == b.Date)
		{
			return a.ToString("d MMM yyyy", Inv);
		}
		if (a.Month == b.Month && a.Year == b.Year)
		{
			return a.Day.ToString(Inv) + "–" + b.ToString("d MMM yyyy", Inv);
		}
		if (a.Year == b.Year)
		{
			return a.ToString("d MMM", Inv) + "–" + b.ToString("d MMM yyyy", Inv);
		}
		return a.ToString("d MMM yy", Inv) + "–" + b.ToString("d MMM yy", Inv);
	}

	internal static Texture2D Icon(int size, Func<float, float, float, float> alpha)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
		texture2D.wrapMode = TextureWrapMode.Clamp;
		float arg = 1.2f / (float)size;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float arg2 = ((float)j + 0.5f) / (float)size;
				float arg3 = 1f - ((float)i + 0.5f) / (float)size;
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, alpha(arg2, arg3, arg)));
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	internal static float CoreIcon(float x, float y, float aa)
	{
		float val = Figure(x, y, 0.5f, 0.3f, 0.135f, 0.27f, 0.25f, aa);
		float num = Math.Max(Figure(x, y, 0.21f, 0.39f, 0.105f, 0.19f, 0.19f, aa), Figure(x, y, 0.79f, 0.39f, 0.105f, 0.19f, 0.19f, aa));
		float num2 = Figure(x, y, 0.5f, 0.3f, 0.185f, 0.32f, 0.3f, aa);
		return Math.Max(val, num * (1f - num2));
	}

	internal static float PodiumIcon(float x, float y, float aa)
	{
		float val = Box(x, y, 0.38f, 0.32f, 0.62f, 0.86f, aa);
		float val2 = Box(x, y, 0.1f, 0.5f, 0.35f, 0.86f, aa);
		float val3 = Box(x, y, 0.65f, 0.62f, 0.9f, 0.86f, aa);
		float num = (float)Math.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.18f) * (y - 0.18f)) - 0.075f;
		return Math.Max(val2: Math.Max(val3, Math.Max(0f, Math.Min(1f, 0.5f - num / aa))), val1: Math.Max(val, val2));
	}

	private static float Box(float x, float y, float x0, float y0, float x1, float y1, float aa)
	{
		float num = Math.Min(Math.Min(x - x0, x1 - x), Math.Min(y - y0, y1 - y));
		return Math.Max(0f, Math.Min(1f, num / aa + 0.5f));
	}

	private static float Figure(float x, float y, float cx, float headY, float headR, float bodyRx, float bodyRy, float aa)
	{
		float num = (float)Math.Sqrt((x - cx) * (x - cx) + (y - headY) * (y - headY)) - headR;
		float val = Math.Max(0f, Math.Min(1f, 0.5f - num / aa));
		float val2 = 0f;
		if (y <= 0.84f)
		{
			float num2 = (x - cx) / bodyRx;
			float num3 = (y - 0.84f) / bodyRy;
			float num4 = ((float)Math.Sqrt(num2 * num2 + num3 * num3) - 1f) * Math.Min(bodyRx, bodyRy);
			val2 = Math.Max(0f, Math.Min(1f, 0.5f - num4 / aa));
			float val3 = Math.Max(0f, Math.Min(1f, (0.84f - y) / aa + 0.5f));
			val2 = Math.Min(val2, val3);
		}
		return Math.Max(val, val2);
	}
}
