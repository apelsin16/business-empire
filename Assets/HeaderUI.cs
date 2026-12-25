using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Шапка: гроші відкритої гілки, усі гроші разом, алмази і місце у Forbes
public class HeaderUI : MonoBehaviour
{
    public const float HEIGHT = 162f;

    private const float SIDE = 36f;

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

        var top = Row(12, 42);
        _branchText = Text(top, 32, 0, Theme.OnInk);
        var icon = UIFactory.Create("Diamond", top, typeof(Image), typeof(LayoutElement));
        icon.GetComponent<Image>().sprite = Theme.Icon("diamond");
        icon.GetComponent<Image>().preserveAspect = true;
        icon.GetComponent<LayoutElement>().preferredWidth = 32;
        _diamondsText = Text(top, 32, UIFactory.AUTO, Color.white);
        _forbesText   = Text(top, 32, UIFactory.AUTO, Color.white);

        var bottom = Row(58, 88);
        _moneyText = Text(bottom, 77, 0, Theme.Money);
        _moneyText.font = Theme.Bold;
        _totalText = Text(bottom, 32, UIFactory.AUTO, Theme.OnInk);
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
        UIFactory.Top(row, top, height, SIDE, SIDE);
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
        _totalText.text    = $"{Loc.T("total")} {Loc.Money(gm.GetTotalAssets())}";
        _diamondsText.text = gm.diamonds.ToString();
        _forbesText.text   = $"  Forbes #{gm.forbesRank}";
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
