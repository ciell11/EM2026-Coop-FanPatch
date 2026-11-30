using System;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace EM2026.Multiplayer;

internal static class DayProgress
{
	private static GameObject _canvas;

	private static TMP_Text _status;

	internal static void Show()
	{
		try
		{
			if (_canvas == null)
			{
				_canvas = MpUi.Canvas("EM2026 Shared Day Progress", 28000);
				GameObject panel = MpUi.Panel(MpUi.Shade(_canvas.transform).transform, "Day");
				MpUi.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 88f));
				_status = MpUi.Label(panel.transform, "", 20f, TextAlignmentOptions.Center);
				MpUi.Fill(_status.gameObject, 18f, 18f, 10f, 10f);
			}
			DateTime nextDay = new DateTime(GlobalValues.CurrentDate.Ticks).AddDays(1.0);
			string text = "Переход к следующему дню…\n" + nextDay.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
			if (_status != null && _status.text != text)
			{
				_status.text = text;
			}
			if (!_canvas.activeSelf)
			{
				_canvas.SetActive(true);
			}
		}
		catch
		{
		}
	}

	internal static void Hide()
	{
		try
		{
			if (_canvas != null && _canvas.activeSelf)
			{
				_canvas.SetActive(false);
			}
		}
		catch
		{
		}
	}

	internal static void Reset()
	{
		try
		{
			if (_canvas != null)
			{
				UnityEngine.Object.Destroy(_canvas);
			}
		}
		catch
		{
		}
		_canvas = null;
		_status = null;
	}
}
