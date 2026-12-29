using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Напис на світлій плашці, який злітає вгору і тане
public class FlyingText : MonoBehaviour
{
    private const float SECONDS = 0.8f;
    private const float RISE    = 130f;
    private const float HEIGHT  = 72f;
    private const float PADDING = 28f;

    private RectTransform _rect;
    private CanvasGroup _group;
    private Vector2 _from;
    private float _time;
    private float _seconds;

    // Місце рахуємо від середини верхнього краю батька
    public static void Show(Transform parent, string message, Vector2 position, float seconds = SECONDS)
    {
        var rect = UIFactory.Create("FlyingText", parent, typeof(Image), typeof(CanvasGroup));
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = position;
        UIFactory.Round(rect.GetComponent<Image>(), Theme.Card, HEIGHT / 2);

        var text = UIFactory.Title(rect, 44);
        UIFactory.Stretch(text.rectTransform);
        text.alignment        = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.text             = message;
        rect.sizeDelta = new Vector2(text.GetPreferredValues(message).x + 2 * PADDING, HEIGHT);

        var flying = rect.gameObject.AddComponent<FlyingText>();
        flying._rect  = rect;
        flying._from  = position;
        flying._seconds = seconds;
        flying._group = rect.GetComponent<CanvasGroup>();
        flying._group.blocksRaycasts = false; // не заважає наступним тапам
    }

    void Update()
    {
        _time += Time.unscaledDeltaTime;
        float progress = _time / _seconds;
        if (progress >= 1) { Destroy(gameObject); return; }

        _group.alpha = 1 - progress * progress;
        _rect.anchoredPosition = _from + Vector2.up * RISE * progress;
    }
}
