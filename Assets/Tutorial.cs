using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Навчання: тато-гусак проводить екранами й підсвічує те, про що розповідає.
// Показується один раз, повторити можна з налаштувань
public class Tutorial : MonoBehaviour
{
    private const float SIDE        = 32f;
    private const float GUIDE_SIZE  = 190f;
    private const float GAP         = 24f;
    private const float FRAME       = 12f; // підсвічене місце трохи більше за сам елемент

    private readonly struct Step
    {
        public readonly int screen;
        public readonly string target; // ім'я об'єкта на цьому екрані
        public readonly string textKey;

        public Step(int screen, string target, string textKey)
        {
            this.screen  = screen;
            this.target  = target;
            this.textKey = textKey;
        }
    }

    private static readonly Step[] Steps =
    {
        new Step(MainUI.BUSINESS_SCREEN, "BusinessCard",          "tutorial_business"),
        new Step(MainUI.BUSINESS_SCREEN, BusinessCard.COLLECT,    "tutorial_collect"),
        new Step(MainUI.BUSINESS_SCREEN, BusinessCard.HURRY,      "tutorial_tap"),
        new Step(MainUI.BUSINESS_SCREEN, BusinessCard.CUSTOMERS,  "tutorial_customers"),
        new Step(MainUI.BUSINESS_SCREEN, ExpensesUI.NAME,         "tutorial_expenses"),
        new Step(MainUI.MANAGERS_SCREEN, "Row",                   "tutorial_managers"),
        new Step(MainUI.FINANCES_SCREEN, OwnAccountUI.NAME,       "tutorial_account"),
        new Step(MainUI.FINANCES_SCREEN, FinancesScreenUI.ACCOUNTS, "tutorial_accounts"),
        new Step(MainUI.BUSINESS_SCREEN, "AllBranches",           "tutorial_branches"),
    };

    private BottomNavUI _nav;
    private RectTransform _rect;
    private RectTransform _target;
    private RectTransform _panel;
    private readonly RectTransform[] _shades = new RectTransform[4];
    private TMP_Text _text;
    private GameButton _skip;
    private GameButton _next;
    private int _step;

    public static void Show(Transform parent, BottomNavUI nav)
    {
        var rect = UIFactory.Create("Tutorial", parent, typeof(Image));
        UIFactory.Stretch(rect);
        rect.GetComponent<Image>().color = Color.clear; // поки йде навчання, гра під ним не натискається

        var tutorial = rect.gameObject.AddComponent<Tutorial>();
        tutorial._rect = rect;
        tutorial._nav  = nav;
        tutorial.Build();
        tutorial.ShowStep(0);
    }

    void Build()
    {
        for (int i = 0; i < _shades.Length; i++)
        {
            _shades[i] = UIFactory.Create("Shade", transform, typeof(Image));
            _shades[i].GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.16f, 0.7f);
        }

        _panel = UIFactory.Card(transform);
        _panel.anchorMin = new Vector2(0, 0.5f);
        _panel.anchorMax = new Vector2(1, 0.5f);
        _panel.sizeDelta = new Vector2(-2 * SIDE, 0);
        _panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var line  = UIFactory.Line(_panel);
        var guide = UIFactory.Create("Guide", line, typeof(Image), typeof(LayoutElement));
        guide.GetComponent<Image>().sprite         = Theme.Icon("guide");
        guide.GetComponent<Image>().preserveAspect = true;
        var size = guide.GetComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = size.preferredHeight = GUIDE_SIZE;
        _text = UIFactory.Text(line, 34);

        var buttons = UIFactory.Line(_panel);
        _skip = UIFactory.Button(buttons, Finish);
        _skip.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(_skip, Loc.T("tutorial_skip"));
        _next = UIFactory.Button(buttons, () =>
        {
            if (_step + 1 < Steps.Length) ShowStep(_step + 1);
            else Finish();
        });
        _next.SetFont(Theme.Bold, 36);
    }

    void ShowStep(int index)
    {
        _step = index;
        var step   = Steps[index];
        var screen = _nav.ShowScreen(step.screen);
        foreach (var scroll in screen.GetComponentsInChildren<ScrollRect>())
            if (scroll.vertical) scroll.verticalNormalizedPosition = 1;
        _target = System.Array.Find(screen.GetComponentsInChildren<RectTransform>(), r => r.name == step.target);

        bool last = index == Steps.Length - 1;
        _text.text = Text(step.textKey);
        _skip.gameObject.SetActive(!last);
        UIFactory.SetLabel(_next, last
            ? Loc.T("tutorial_finish")
            : $"{Loc.T("tutorial_next")} {index + 1}/{Steps.Length}");

        Canvas.ForceUpdateCanvases(); // щойно відкритий екран ще не розставив елементи
        Place();
    }

    static string Text(string key)
    {
        var gm = GameManager.Instance;
        switch (key)
        {
            case "tutorial_business": return Loc.T(key, Loc.T(gm.currentBranch.Businesses[0].data.businessName));
            case "tutorial_customers": return Loc.T(key, Loc.Customers(gm.currentBranch.Businesses[0].OpensNextAt));
            case "tutorial_account":  return Loc.T(key, OwnAccount.TAXES * 100);
            case "tutorial_branches": return Loc.T(key, Loc.Dollars(gm.NextBranchCost));
            default:                  return Loc.T(key);
        }
    }

    void LateUpdate() => Place();

    // Затемнюємо все навколо підсвіченого, а пояснення ставимо з того боку, де більше місця
    void Place()
    {
        var area = _rect.rect;
        var hole = _target != null && _target.gameObject.activeInHierarchy
            ? LocalRect(_target)
            : new Rect(area.center, Vector2.zero);

        float left = area.xMin - MainUI.BLEED, right = area.xMax + MainUI.BLEED;
        float low  = area.yMin - MainUI.BLEED, high  = area.yMax + MainUI.BLEED;
        SetRect(_shades[0], left, hole.yMax, right, high);
        SetRect(_shades[1], left, low, right, hole.yMin);
        SetRect(_shades[2], left, hole.yMin, hole.xMin, hole.yMax);
        SetRect(_shades[3], hole.xMax, hole.yMin, right, hole.yMax);

        float half   = _panel.rect.height / 2;
        bool  above  = area.yMax - hole.yMax > hole.yMin - area.yMin;
        float y      = above ? hole.yMax + GAP + half : hole.yMin - GAP - half;
        _panel.anchoredPosition = new Vector2(0, Mathf.Clamp(y, area.yMin + GAP + half, area.yMax - GAP - half));
    }

    Rect LocalRect(RectTransform target)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = _rect.InverseTransformPoint(corners[0]);
        Vector2 max = _rect.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x - FRAME, min.y - FRAME, max.x + FRAME, max.y + FRAME);
    }

    static void SetRect(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2((xMin + xMax) / 2, (yMin + yMax) / 2);
        rect.sizeDelta        = new Vector2(Mathf.Max(0, xMax - xMin), Mathf.Max(0, yMax - yMin));
    }

    void Finish()
    {
        GameManager.Instance.FinishTutorial();
        _nav.ShowScreen(MainUI.BUSINESS_SCREEN);
        Destroy(gameObject);
    }
}
