using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class MpUi
{
	public static Color TextColor => PageKit.C(PageKit.Text);

	public static Color DimText => PageKit.C(PageKit.Soft);

	private static TMP_FontAsset _font;

	private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

	public static TMP_FontAsset Font
	{
		get
		{
			if (_font != null)
			{
				return _font;
			}
			TMP_FontAsset fallback = null;
			foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
			{
				TMP_FontAsset asset = item.TryCast<TMP_FontAsset>();
				if (asset == null)
				{
					continue;
				}
				string n = asset.name ?? "";
				// Prefer iamgri's Inter / Montserrat fonts so multiplayer modals match the skin seamlessly.
				if (n.IndexOf("Inter", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) < 0)
				{
					_font = asset;
					return _font;
				}
				if (n.IndexOf("Montserrat", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) < 0 && fallback == null)
				{
					fallback = asset;
				}
				else if (n == "mainFont" && fallback == null)
				{
					fallback = asset;
				}
				else if (fallback == null)
				{
					fallback = asset;
				}
			}
			_font = fallback;
			return _font;
		}
	}

	public static Sprite Sprite(string name)
	{
		if (Sprites.TryGetValue(name, out var value) && value != null)
		{
			return value;
		}
		value = null;
		foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
		{
			if (item.name == name)
			{
				value = item.TryCast<Sprite>();
				break;
			}
		}
		if (value != null)
		{
			Sprites[name] = value;
		}
		return value;
	}

	public static GameObject Canvas(string name, int order)
	{
		GameObject gameObject = new GameObject(name);
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = order;
		CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
		canvasScaler.matchWidthOrHeight = 0.5f;
		gameObject.AddComponent<GraphicRaycaster>();
		return gameObject;
	}

	public static GameObject Child(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.AddComponent<RectTransform>();
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		return gameObject;
	}

	public static RectTransform Place(GameObject go, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
	{
		RectTransform component = go.GetComponent<RectTransform>();
		component.anchorMin = anchor;
		component.anchorMax = anchor;
		component.pivot = pivot ?? anchor;
		component.anchoredPosition = pos;
		component.sizeDelta = size;
		return component;
	}

	public static RectTransform Fill(GameObject go, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
	{
		RectTransform component = go.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(left, bottom);
		component.offsetMax = new Vector2(0f - right, 0f - top);
		return component;
	}

	public static GameObject Panel(Transform parent, string name)
	{
		GameObject gameObject = Child(parent, name);
		// Flat iamgri-style card with rounded corners and crisp 1px border instead of vanilla Popup001_Blue.
		Image bg = PageKit.Dress(gameObject, (PageKit.PanelBg & 0xFFFFFF00u) | 0xF5u, 1u, 14f);
		if (bg != null)
		{
			bg.raycastTarget = true;
		}
		// Subtle top accent strip matching iamgri's active Accent colour.
		GameObject bar = Child(gameObject.transform, "AccentStrip");
		RectTransform brt = bar.GetComponent<RectTransform>();
		brt.anchorMin = new Vector2(0f, 1f);
		brt.anchorMax = new Vector2(1f, 1f);
		brt.pivot = new Vector2(0.5f, 1f);
		brt.anchoredPosition = Vector2.zero;
		brt.sizeDelta = new Vector2(-28f, 3f);
		Image bi = bar.AddComponent<Image>();
		bi.color = PageKit.C((PageKit.Accent & 0xFFFFFF00u) | 0xD8u);
		bi.raycastTarget = false;
		return gameObject;
	}

	public static GameObject Shade(Transform parent)
	{
		GameObject gameObject = Child(parent, "Shade");
		Fill(gameObject);
		gameObject.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.78f);
		return gameObject;
	}

	public static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null)
	{
		TextMeshProUGUI textMeshProUGUI = Child(parent, "Label").AddComponent<TextMeshProUGUI>();
		if (Font != null)
		{
			textMeshProUGUI.font = Font;
		}
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.color = color ?? TextColor;
		textMeshProUGUI.alignment = align;
		textMeshProUGUI.richText = false;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.text = text ?? "";
		return textMeshProUGUI;
	}

	public static Button Button(Transform parent, string text, Action onClick, bool primary = false, float fontSize = 24f)
	{
		GameObject gameObject = Child(parent, "Button " + text);
		uint fill = primary ? ((PageKit.Accent & 0xFFFFFF00u) | 0xD8u) : ((PageKit.Well & 0xFFFFFF00u) | 0xE8u);
		Image image = PageKit.Dress(gameObject, fill, 1u, 10f);
		if (image == null)
		{
			image = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
			image.color = PageKit.C(fill);
		}
		image.raycastTarget = true;
		Button button = gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		Responsive(button, new Color(1.12f, 1.12f, 1.12f, 1f), new Color(0.82f, 0.82f, 0.85f, 1f));
		if (onClick != null)
		{
			button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));
		}
		TextMeshProUGUI lbl = Label(gameObject.transform, text, fontSize, TextAlignmentOptions.Center, PageKit.C(PageKit.Text));
		lbl.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
		Fill(lbl.gameObject, 12f, 12f, 4f, 4f);
		return button;
	}

	private static void Responsive(Selectable s, Color hover, Color pressed)
	{
		ColorBlock colors = s.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = hover;
		colors.pressedColor = pressed;
		colors.selectedColor = Color.white;
		colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.5f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.04f;
		s.colors = colors;
	}

	public static Button Row(Transform list, string text, Action onClick, float height = 48f, float fontSize = 22f)
	{
		GameObject gameObject = Child(list, "Row");
		uint fill = (onClick != null) ? ((PageKit.Well & 0xFFFFFF00u) | 0xB8u) : ((PageKit.Well & 0xFFFFFF00u) | 0x55u);
		Image image = PageKit.Dress(gameObject, fill, (onClick != null) ? 1u : 0u, 8f);
		if (image == null)
		{
			image = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
			image.color = PageKit.C(fill);
		}
		image.raycastTarget = onClick != null;
		Button button = gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = new Color(1.18f, 1.18f, 1.22f, 1f);
		colors.pressedColor = new Color(0.86f, 0.88f, 0.92f, 1f);
		colors.selectedColor = Color.white;
		colors.disabledColor = Color.white;
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.04f;
		button.colors = colors;
		button.interactable = onClick != null;
		if (onClick != null)
		{
			button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));
		}
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = height;
		layoutElement.minHeight = height;
		TextMeshProUGUI lbl = Label(gameObject.transform, text, fontSize, TextAlignmentOptions.MidlineLeft, (onClick != null) ? TextColor : DimText);
		lbl.enableWordWrapping = true;
		Fill(lbl.gameObject, 16f, 14f, 4f, 4f);
		return button;
	}

	public static Transform ScrollList(Transform parent, out GameObject root)
	{
		root = DefaultControls.CreateScrollView(new DefaultControls.Resources());
		root.name = "List";
		root.transform.SetParent(parent, worldPositionStays: false);
		ScrollRect component = root.GetComponent<ScrollRect>();
		component.horizontal = false;
		component.movementType = ScrollRect.MovementType.Clamped;
		component.scrollSensitivity = 36f;
		if (component.horizontalScrollbar != null)
		{
			UnityEngine.Object.Destroy(component.horizontalScrollbar.gameObject);
			component.horizontalScrollbar = null;
		}
		Image component2 = root.GetComponent<Image>();
		if (component2 != null)
		{
			component2.color = PageKit.C((PageKit.PageBg & 0xFFFFFF00u) | 0xB8u);
		}
		Scrollbar verticalScrollbar = component.verticalScrollbar;
		if (verticalScrollbar != null)
		{
			Image component3 = verticalScrollbar.GetComponent<Image>();
			if (component3 != null)
			{
				component3.color = PageKit.C((PageKit.Line & 0xFFFFFF00u) | 0x20u);
			}
			Image image = ((verticalScrollbar.handleRect != null) ? verticalScrollbar.handleRect.GetComponent<Image>() : null);
			if (image != null)
			{
				image.color = PageKit.C((PageKit.Soft & 0xFFFFFF00u) | 0x80u);
			}
		}
		GameObject gameObject = component.content.gameObject;
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 6f;
		verticalLayoutGroup.padding = new RectOffset(8, 8, 8, 8);
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		return gameObject.transform;
	}

	public static TMP_InputField Input(Transform parent, string placeholder, Action<string> onChanged)
	{
		GameObject gameObject = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
		gameObject.name = "Search";
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		TMP_InputField component = gameObject.GetComponent<TMP_InputField>();
		Image component2 = gameObject.GetComponent<Image>();
		if (component2 != null)
		{
			component2.color = PageKit.C((PageKit.Well & 0xFFFFFF00u) | 0xD8u);
		}
		foreach (TextMeshProUGUI componentsInChild in gameObject.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true))
		{
			if (Font != null)
			{
				componentsInChild.font = Font;
			}
			componentsInChild.fontSize = 20f;
			componentsInChild.color = TextColor;
		}
		if (component.placeholder != null)
		{
			TextMeshProUGUI textMeshProUGUI = component.placeholder.TryCast<TextMeshProUGUI>();
			if (textMeshProUGUI != null)
			{
				textMeshProUGUI.color = DimText;
				textMeshProUGUI.text = placeholder;
			}
		}
		if (onChanged != null)
		{
			component.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<string>>(onChanged));
		}
		return component;
	}

	public static void Clear(Transform t)
	{
		for (int num = t.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(t.GetChild(num).gameObject);
		}
	}
}
