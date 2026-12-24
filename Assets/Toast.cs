using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Коротке повідомлення, яке зникає саме і не перериває гру
public static class Toast
{
    private const float SECONDS = 4f;

    public static void Show(string message)
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null) return;

        var panel = UIFactory.Create("Toast", canvas, typeof(Image));
        panel.sizeDelta        = new Vector2(780, 130);
        panel.anchoredPosition = new Vector2(0, 250);
        var image = panel.GetComponent<Image>();
        image.color         = new Color(0.15f, 0.45f, 0.25f, 0.95f);
        image.raycastTarget = false;

        var text = UIFactory.Text(panel, 32);
        UIFactory.Stretch(text.rectTransform);
        text.alignment = TextAlignmentOptions.Center;
        text.text      = message;
        Object.Destroy(panel.gameObject, SECONDS);
    }
}
