using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EM2026.Multiplayer;

internal static class StatusBox
{
	private static GameObject _root;

	private static TextMeshProUGUI _text;

	private static string _shown;

	private static bool _broken;

	public static void Show(IList<string> lines)
	{
		if (_broken)
		{
			return;
		}
		try
		{
			if (lines == null || lines.Count == 0)
			{
				if (_root != null && _root.activeSelf)
				{
					_root.SetActive(value: false);
				}
				return;
			}
			if (_root == null)
			{
				Build();
			}
			if (!_root.activeSelf)
			{
				_root.SetActive(value: true);
			}
			string text = string.Join("\n", lines);
			if (!(text == _shown))
			{
				_shown = text;
				_text.text = text;
			}
		}
		catch (Exception ex)
		{
			_broken = true;
			MpLog.Error("Status box", ex);
		}
	}

	private static void Build()
	{
		_root = new GameObject("EM2026 Multiplayer status");
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Canvas canvas = _root.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 30000;
		CanvasScaler canvasScaler = _root.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
		canvasScaler.matchWidthOrHeight = 0.5f;
		GameObject gameObject = new GameObject("Panel");
		gameObject.transform.SetParent(_root.transform, worldPositionStays: false);
		Image image = PageKit.Dress(gameObject, (PageKit.PanelBg & 0xFFFFFF00u) | 0xE0u, 1u, 10f);
		if (image != null)
		{
			image.raycastTarget = false;
		}
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(1f, 0f);
		component.anchorMax = new Vector2(1f, 0f);
		component.pivot = new Vector2(1f, 0f);
		component.anchoredPosition = new Vector2(-14f, 34f);
		component.sizeDelta = new Vector2(540f, 40f);
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.padding.left = 14;
		verticalLayoutGroup.padding.right = 14;
		verticalLayoutGroup.padding.top = 9;
		verticalLayoutGroup.padding.bottom = 9;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		GameObject gameObject2 = new GameObject("Text");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		_text = gameObject2.AddComponent<TextMeshProUGUI>();
		if (MpUi.Font != null)
		{
			_text.font = MpUi.Font;
		}
		_text.fontSize = 15f;
		_text.color = PageKit.C(PageKit.Text);
		_text.richText = false;
		_text.raycastTarget = false;
	}
}
