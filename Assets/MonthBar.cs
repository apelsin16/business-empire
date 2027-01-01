using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Шкала місяця в шапці, спільна для всіх гілок: початок, середина, кінець і скільки лишилося до розрахунку.
// Видно на кожному екрані, щоб гравець устиг відкласти гроші на рахунки
public class MonthBar : MonoBehaviour
{
    public const float HEIGHT = 62f;

    private const int   PARTS      = 3;
    private const float TIME_WIDTH = 230f;
    private const float GAP        = 10f;
    private const float LINE       = 14f;

    private static readonly string[] Keys = { "month_start", "month_middle", "month_end" };

    private readonly RectTransform[] _fills = new RectTransform[PARTS];
    private readonly TMP_Text[] _labels = new TMP_Text[PARTS];
    private TMP_Text _time;
    private long _shown = -1;

    public static void Create(Transform header, float top, float side)
    {
        var rect = UIFactory.Create("Month", header);
        UIFactory.Top(rect, top, HEIGHT, side, side);
        rect.gameObject.AddComponent<MonthBar>().Build();
    }

    void Build()
    {
        for (int i = 0; i < PARTS; i++)
        {
            var part = UIFactory.Create("Part", transform);
            part.anchorMin = new Vector2((float)i / PARTS, 0);
            part.anchorMax = new Vector2((float)(i + 1) / PARTS, 1);
            part.offsetMin = new Vector2(-i * TIME_WIDTH / PARTS, 0); // праворуч лишається місце для часу
            part.offsetMax = new Vector2(-(i + 1) * TIME_WIDTH / PARTS - GAP, 0);

            _labels[i] = UIFactory.Text(part, 27);
            UIFactory.Top(_labels[i].rectTransform, 0, 36);
            UIFactory.ShrinkToFit(_labels[i], 18);
            _labels[i].text = Loc.T(Keys[i]);

            _fills[i] = UIFactory.Bar(part, i == PARTS - 1 ? Theme.Warning : Theme.Money, LINE / 2);
            var track = (RectTransform)_fills[i].parent;
            UIFactory.Top(track, 40, LINE);
            track.GetComponent<Image>().color = Theme.Tab;
        }

        _time = UIFactory.Title(transform, 30);
        _time.rectTransform.anchorMin = new Vector2(1, 0);
        _time.rectTransform.anchorMax = Vector2.one;
        _time.rectTransform.offsetMin = new Vector2(-TIME_WIDTH + GAP, 0);
        _time.rectTransform.offsetMax = Vector2.zero;
        _time.alignment = TextAlignmentOptions.MidlineRight;
        UIFactory.ShrinkToFit(_time, 20);
        Refresh();
    }

    void Update()
    {
        if (GameManager.Now != _shown) Refresh();
    }

    void Refresh()
    {
        _shown = GameManager.Now;
        var gm = GameManager.Instance;
        double passed = gm.MonthPart * PARTS;
        bool ending   = gm.IsMonthEnding;
        for (int i = 0; i < PARTS; i++)
        {
            UIFactory.SetFill(_fills[i], passed - i);
            bool now = passed >= i && (passed < i + 1 || i == PARTS - 1);
            _labels[i].color = !now ? Theme.OnInk : ending ? Theme.Warning : Color.white;
            _labels[i].font  = now ? Theme.Bold : Theme.Regular;
        }
        _time.text  = Loc.Duration(gm.SecondsToPayday);
        _time.color = ending ? Theme.Warning : Color.white;
    }
}
