using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Рядок над картками бізнесів: скільки гілка винна за місяць і коли платити. Кнопка показує все по пунктах
public class ExpensesUI : MonoBehaviour
{
    public const string NAME = "Expenses"; // за нею рядок шукає навчання

    private const float HEIGHT       = 150f;
    private const float BUTTON_WIDTH = 250f;

    private Branch _branch;
    private TMP_Text _title;
    private TMP_Text _caption;
    private GameButton _button;
    private long _shownMinute = -1;

    public static GameObject Create(Transform list, Branch branch)
    {
        var rect = UIFactory.Row(list, HEIGHT);
        rect.name = NAME;
        var row = rect.gameObject.AddComponent<ExpensesUI>();
        row._branch = branch;
        row.Build();
        row.Refresh();
        return rect.gameObject;
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    void Update()
    {
        if (GameManager.Now / 60 != _shownMinute) Refresh();
    }

    void Build()
    {
        _caption = UIFactory.Caption(transform, "");
        _title   = _caption.transform.parent.GetComponentInChildren<TMP_Text>();
        UIFactory.ShrinkToFit(_caption, 22);
        _button = UIFactory.Button(transform, () => ExpensesPopup.Show(_branch), BUTTON_WIDTH);
    }

    void Refresh()
    {
        _shownMinute = GameManager.Now / 60;
        var expenses = _branch.Expenses;
        bool debt = expenses.HasDebt;
        int month = GameManager.Instance.MonthsPassed;
        double due = expenses.Due(month);
        bool withTax = expenses.MonthsToTax(month) == 1;
        double lacking = GameManager.Instance.IsMonthEnding ? due - _branch.branchMoney : 0;
        _title.text = debt
            ? Loc.T("expenses_debt", Loc.Money(expenses.TotalDebt))
            : Loc.T("expenses_due", Loc.Money(due));
        _title.color = debt ? Theme.Alert : Theme.Ink;
        // Дохід упав: скільки від нього лишилося, видно одразу
        _caption.text = expenses.WorkFactor < 1
            ? Loc.T("expenses_slow", (1 - expenses.WorkFactor) * 100)
            : lacking > 0 && !_branch.KeepsReserve ? Loc.T("expenses_lacking", Loc.Money(lacking))
            : _branch.KeepsReserve ? Loc.T("expenses_free", Loc.Money(_branch.FreeMoney), Loc.Duration(GameManager.Instance.SecondsToPayday))
            : Loc.T(withTax ? "expenses_when_tax" : "expenses_when", Loc.Duration(GameManager.Instance.SecondsToPayday));
        _caption.color = expenses.WorkFactor < 1 || lacking > 0 && !_branch.KeepsReserve ? Theme.Alert : Theme.Muted;
        _button.SetStyle(debt ? Theme.Danger : Theme.Quiet);
        UIFactory.SetLabel(_button, Loc.T(debt ? "expenses_settle" : "expenses_details"));
    }
}
