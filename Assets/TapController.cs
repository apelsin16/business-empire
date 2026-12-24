using TMPro;
using UnityEngine;

// Велика кнопка внизу: тап заробляє нові гроші, каси бізнесів він не чіпає
public class TapController : MonoBehaviour
{
    private const float SIDE = 27f;

    private GameButton _button;
    private int _taps;

    void Awake()
    {
        _button = UIFactory.Button(transform, Earn);
        UIFactory.Stretch((RectTransform)_button.transform);
        ((RectTransform)_button.transform).offsetMin = new Vector2(SIDE, 19);
        ((RectTransform)_button.transform).offsetMax = new Vector2(-SIDE, -23);
        _button.SetStyle(Theme.Earn);
        _button.SetFont(Theme.Bold, 45);
    }

    void Start()
    {
        GameManager.Instance.OnMoneyChanged  += RefreshLabel;
        GameManager.Instance.OnBranchChanged += RefreshLabel;
        RefreshLabel();
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnMoneyChanged  -= RefreshLabel;
        GameManager.Instance.OnBranchChanged -= RefreshLabel;
    }

    // Сума залежить від гілки, відкритих бізнесів і синергій
    void RefreshLabel() =>
        UIFactory.SetLabel(_button, Loc.T("earn_per_tap", Loc.Money(GameManager.Instance.GetIncomePerTap())));

    void Earn()
    {
        var gm = GameManager.Instance;
        double income = gm.GetIncomePerTap();
        if (income <= 0) return; // усі бізнеси гілки зупинено
        gm.currentBranch.AddMoney(income);

        // Кожна наступна сума трохи збоку, щоб швидкі тапи не зливалися
        float x = (_taps++ * 97) % 300 - 150;
        FlyingText.Show(transform, $"+{HeaderUI.FormatMoney(income)}", new Vector2(x, 100));
    }
}
