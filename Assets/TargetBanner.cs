using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Свято на малюнку бізнесу, коли він досяг цілі: "Дохід ×2" і монети врізнобіч
public class TargetBanner : MonoBehaviour
{
    private const string NAME       = "TargetBanner";
    private const float  SECONDS    = 1.8f;
    private const float  GROW_TIME  = 0.3f;
    private const float  FADE_TIME  = 0.4f;
    private const float  COIN_TIME  = 0.9f;
    private const float  COIN_SIZE  = 34f;
    private const int    COINS      = 16;
    private static readonly Vector2 Size = new Vector2(660, 190);

    private readonly RectTransform[] _coins = new RectTransform[COINS];
    private readonly Vector2[] _flights = new Vector2[COINS];
    private RectTransform _plate;
    private CanvasGroup _group;
    private float _time;

    // Місце рахуємо від середини верхнього краю батька
    public static void Show(Transform parent, string title, string text, float y)
    {
        var previous = parent.Find(NAME);
        if (previous != null) Destroy(previous.gameObject);

        var root = UIFactory.Create(NAME, parent, typeof(CanvasGroup));
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1);
        root.anchoredPosition = new Vector2(0, y);
        root.gameObject.AddComponent<TargetBanner>().Build(title, text);
    }

    void Build(string title, string text)
    {
        _group = GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false; // малюнок під святом далі ловить дотики

        for (int i = 0; i < COINS; i++)
        {
            _coins[i] = UIFactory.Create("Coin", transform, typeof(Image));
            _coins[i].sizeDelta = new Vector2(COIN_SIZE, COIN_SIZE);
            UIFactory.Round(_coins[i].GetComponent<Image>(), Theme.Money, COIN_SIZE / 2);
            float angle = Mathf.PI * 2 * (i + Random.value) / COINS;
            _flights[i] = new Vector2(Mathf.Cos(angle) * Random.Range(350, 500), Mathf.Sin(angle) * Random.Range(120, 210));
        }

        _plate = UIFactory.Create("Plate", transform, typeof(Image));
        _plate.sizeDelta  = Size;
        _plate.localScale = Vector3.zero;
        UIFactory.Round(_plate.GetComponent<Image>(), Theme.Ink, 40);

        AddLine(UIFactory.Title(_plate, 84), title, Theme.Money, 14, 104);
        AddLine(UIFactory.Text(_plate, 36), text, Color.white, 122, 48);
    }

    static void AddLine(TMP_Text line, string text, Color color, float top, float height)
    {
        UIFactory.Top(line.rectTransform, top, height, 30, 30);
        UIFactory.ShrinkToFit(line, 22);
        line.alignment = TextAlignmentOptions.Center;
        line.color     = color;
        line.text      = text;
    }

    void Update()
    {
        _time += Time.unscaledDeltaTime;
        if (_time >= SECONDS) { Destroy(gameObject); return; }

        float grow = Mathf.Clamp01(_time / GROW_TIME);
        _plate.localScale = Vector3.one * (grow + 0.3f * Mathf.Sin(grow * Mathf.PI)); // трохи більша за себе й назад
        _group.alpha = Mathf.Clamp01((SECONDS - _time) / FADE_TIME);

        float flight = Mathf.Clamp01(_time / COIN_TIME);
        float eased  = 1 - (1 - flight) * (1 - flight);
        for (int i = 0; i < COINS; i++)
        {
            _coins[i].anchoredPosition = _flights[i] * eased;
            _coins[i].localScale       = Vector3.one * (1 - flight);
        }
    }
}
