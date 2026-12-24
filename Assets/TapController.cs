using UnityEngine;
using UnityEngine.UI;

public class TapController : MonoBehaviour
{
    [Header("Налаштування")]
    [Tooltip("Множник доходу за натискання (1 = базовий дохід гілки)")]
    public float tapMultiplier = 1f;

    private double Income => GameManager.Instance.GetIncomePerTap() * tapMultiplier;

    void Start()
    {
        GameManager.Instance.OnMoneyChanged += RefreshLabel;
        RefreshLabel();
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= RefreshLabel;
    }

    // Сума залежить від гілки, відкритих бізнесів і синергій
    void RefreshLabel() =>
        UIFactory.SetLabel(GetComponent<Button>(), Loc.T("earn_per_tap", Loc.Money(Income)));

    // Підключається до OnClick великої кнопки внизу. Тап заробляє нові гроші,
    // каси бізнесів він не чіпає
    public void CollectRevenue()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.currentBranch != null)
            gm.currentBranch.AddMoney(Income);
        else
            gm.AddMoney(Income);
    }
}
