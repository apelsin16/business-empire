using TMPro;
using UnityEngine;

// Напис, який злітає вгору і тане
public class FlyingText : MonoBehaviour
{
    private const float SECONDS = 0.8f;
    private const float RISE    = 170f;

    private TMP_Text _text;
    private Vector2 _from;
    private float _time;

    public static void Show(Transform parent, string message, Vector2 position)
    {
        var text = UIFactory.Title(parent, 48);
        text.alignment = TextAlignmentOptions.Center;
        text.text      = message;
        text.rectTransform.sizeDelta        = new Vector2(400, 60);
        text.rectTransform.anchoredPosition = position;

        var flying = text.gameObject.AddComponent<FlyingText>();
        flying._text = text;
        flying._from = position;
    }

    void Update()
    {
        _time += Time.unscaledDeltaTime;
        float progress = _time / SECONDS;
        if (progress >= 1) { Destroy(gameObject); return; }

        _text.alpha = 1 - progress * progress;
        _text.rectTransform.anchoredPosition = _from + Vector2.up * RISE * progress;
    }
}
