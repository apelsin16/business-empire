using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Шапка: гроші відкритої гілки, усі гроші разом, діаманти, місце серед багатіїв і налаштування
public class HeaderUI : MonoBehaviour
{
    public const float HEIGHT = MONTH_TOP + MonthBar.HEIGHT + 12f;

    private const float MONTH_TOP   = 152f;
    private const float GEAR_CENTER = 81f;

    public const string SHOP = "ShopButton";

    private const float SIDE = 36f;
    private const float GEAR = 88f;
    private const float GEAR_GAP = 22f;

    private TMP_Text _branchText;
    private TMP_Text _moneyText;
    private TMP_Text _totalText;
    private TMP_Text _diamondsText;
    private TMP_Text _forbesText;

    void Awake()
    {
        var background = UIFactory.Create("Background", transform, typeof(Image));
        UIFactory.Stretch(background);
        background.offsetMin = new Vector2(-MainUI.BLEED, 0);
        background.offsetMax = new Vector2(MainUI.BLEED, MainUI.BLEED);
        background.GetComponent<Image>().color = Theme.Ink;

        BuildGear();

        var top = Row(12, 42);
        _branchText = Text(top, 32, 0, Theme.OnInk);
        UIFactory.ShrinkToFit(_branchText, 22);
        BuildShopButton(top);
        _forbesText   = Text(top, 32, UIFactory.AUTO, Color.white);

        var bottom = Row(58, 88);
        _moneyText = Text(bottom, 77, 0, Theme.Money);
        _moneyText.font = Theme.Bold;
        UIFactory.ShrinkToFit(_moneyText, 48);
        _totalText = Text(bottom, 32, UIFactory.AUTO, Theme.OnInk);

        MonthBar.Create(transform, MONTH_TOP, SIDE);
    }

    void BuildGear()
    {
        var button = UIFactory.Create("SettingsButton", transform, typeof(Image), typeof(Button));
        button.anchorMin = button.anchorMax = button.pivot = Vector2.one;
        button.anchoredPosition = new Vector2(-SIDE, GEAR / 2 - GEAR_CENTER);
        button.sizeDelta        = new Vector2(GEAR, GEAR);
        UIFactory.Round(button.GetComponent<Image>(), Theme.Tab, 30);
        button.GetComponent<Button>().onClick.AddListener(SettingsPopup.Show);

        var icon = UIFactory.Create("Icon", button, typeof(Image));
        icon.sizeDelta = new Vector2(56, 56);
        icon.GetComponent<Image>().sprite        = Theme.Icon("gear");
        icon.GetComponent<Image>().raycastTarget = false;
    }

    // Лічильник діамантів відкриває магазин
    void BuildShopButton(Transform row)
    {
        var button = UIFactory.Create(SHOP, row, typeof(Image), typeof(HorizontalLayoutGroup), typeof(Button));
        var image  = button.GetComponent<Image>();
        UIFactory.Round(image, Theme.Tab, 21);
        image.raycastPadding = new Vector4(-24, -40, -24, -20); // пальцем легше влучити
        var layout = button.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 0, 0);
        layout.spacing = 10;
        layout.childForceExpandWidth = false;
        button.GetComponent<Button>().onClick.AddListener(() => ShopScreenUI.Open(ShopScreenUI.HELPERS));

        UIFactory.Picture(button, Theme.Icon("diamond"), 32, 32);
        _diamondsText = Text(button, 32, UIFactory.AUTO, Color.white);
        Text(button, 32, UIFactory.AUTO, Theme.Money).text = "+";
    }

    void Start()
    {
        GameManager.Instance.OnMoneyChanged    += Refresh;
        GameManager.Instance.OnDiamondsChanged += Refresh;
        GameManager.Instance.OnBranchChanged   += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnMoneyChanged    -= Refresh;
        GameManager.Instance.OnDiamondsChanged -= Refresh;
        GameManager.Instance.OnBranchChanged   -= Refresh;
    }

    RectTransform Row(float top, float height)
    {
        var row = UIFactory.Create("Row", transform, typeof(HorizontalLayoutGroup));
        UIFactory.Top(row, top, height, SIDE, SIDE + GEAR + GEAR_GAP);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childForceExpandWidth = false;
        return row;
    }

    static TMP_Text Text(Transform row, float size, float width, Color color)
    {
        var text = UIFactory.Text(row, size, width);
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm.currentBranch != null)
        {
            _branchText.text = Loc.T("branch_money", gm.currentBranch.GetLocalizedName());
            _moneyText.text  = Loc.Money(gm.currentBranch.branchMoney);
        }
        _totalText.text    = $"{Loc.T("total")} {Loc.Money(gm.GetTotalMoney())}";
        _diamondsText.text = gm.diamonds.ToString();
        _forbesText.text   = "  " + Loc.T("rich_rank", gm.forbesRank);
    }

    public static string FormatMoney(double amount)
    {
        if (amount >= 1_000_000_000_000) return $"{amount / 1_000_000_000_000:F1}T";
        if (amount >= 1_000_000_000) return $"{amount / 1_000_000_000:F1}B";
        if (amount >= 1_000_000)     return $"{amount / 1_000_000:F1}M";
        if (amount >= 1_000)         return $"{amount / 1_000:F1}K";
        return $"{amount:F0}";
    }
}
