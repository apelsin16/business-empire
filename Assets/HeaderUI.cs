using TMPro;
using UnityEngine;

public class HeaderUI : MonoBehaviour
{
    [Header("Гроші і алмази")]
    public TMP_Text moneyText;
    public TMP_Text diamondsText;

    [Header("Stats bar")]
    public TMP_Text incomePerTapText;
    public TMP_Text cashText;
    public TMP_Text forbesText;

    void Start()
    {
        if (GameManager.Instance == null) return;

        // Підписуємось на події — оновлюємось тільки при змінах
        GameManager.Instance.OnMoneyChanged    += RefreshAll;
        GameManager.Instance.OnDiamondsChanged += RefreshDiamonds;
        GameManager.Instance.OnBranchChanged   += RefreshAll;

        // Перший рендер
        RefreshAll();
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnMoneyChanged    -= RefreshAll;
        GameManager.Instance.OnDiamondsChanged -= RefreshDiamonds;
        GameManager.Instance.OnBranchChanged   -= RefreshAll;
    }

    void RefreshAll()
    {
        RefreshMoney();
        RefreshDiamonds();
        RefreshStatsBar();
    }

    void RefreshMoney()
    {
        if (moneyText != null)
            moneyText.text = $"{Loc.T("total")}: {Loc.Money(GameManager.Instance.GetTotalAssets())}";

        // Каса теж залежить від грошей гілки
        if (cashText != null && GameManager.Instance.currentBranch != null)
            cashText.text = $"{FormatMoney(GameManager.Instance.currentBranch.branchMoney)} грн";
    }

    void RefreshDiamonds()
    {
        if (diamondsText != null)
            diamondsText.text = $"{Loc.T("diamonds")}: {GameManager.Instance.diamonds}";
    }

    void RefreshStatsBar()
    {
        if (incomePerTapText != null)
            incomePerTapText.text = $"{FormatMoney(GameManager.Instance.GetIncomePerTap())} грн/тап";

        if (cashText != null && GameManager.Instance.currentBranch != null)
            cashText.text = $"{FormatMoney(GameManager.Instance.currentBranch.branchMoney)} грн";

        if (forbesText != null)
            forbesText.text = $"Forbes: #{GameManager.Instance.forbesRank}";
    }

    public static string FormatMoney(double amount)
    {
        if (amount >= 1_000_000_000) return $"{amount / 1_000_000_000:F1}B";
        if (amount >= 1_000_000)     return $"{amount / 1_000_000:F1}M";
        if (amount >= 1_000)         return $"{amount / 1_000:F1}K";
        return $"{amount:F0}";
    }
}
