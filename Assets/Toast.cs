using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Коротке повідомлення, яке зникає саме і не перериває гру
public static class Toast
{
    private const float SECONDS = 4f;

    private static GameObject _shown;

    public static void Show(string message)
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null) return;

        if (_shown != null) Object.Destroy(_shown); // нове повідомлення заміняє попереднє
        var panel = UIFactory.Create("Toast", canvas, typeof(Image));
        _shown = panel.gameObject;
        panel.sizeDelta        = new Vector2(780, 160);
        panel.anchoredPosition = new Vector2(0, 250);
        var image = panel.GetComponent<Image>();
        UIFactory.Round(image, Theme.Positive, 40);
        image.raycastTarget = false;

        var text = UIFactory.Text(panel, 32);
        UIFactory.Stretch(text.rectTransform);
        text.margin    = new Vector4(30, 10, 30, 10);
        text.alignment = TextAlignmentOptions.Center;
        text.color     = Color.white;
        text.text      = message;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = 24;
        text.enableAutoSizing = true;
        Object.Destroy(panel.gameObject, SECONDS);
    }
}
