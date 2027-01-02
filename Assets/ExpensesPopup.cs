using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вікно "Рахунки": за що платить гілка, борги з кнопками й підсумок минулого місяця
public class ExpensesPopup : MonoBehaviour
{
    private const float LINE_HEIGHT = 92f;
    private const float PAY_WIDTH   = 250f;

    private class Line
    {
        public Expense expense;
        public GameObject root;
        public TMP_Text note;
        public TMP_Text amount;
        public GameButton pay;
    }

    private readonly List<Line> _lines = new List<Line>();
    private Branch _branch;
    private TMP_Text _about;
    private TMP_Text _last;
    private GameButton _payAll;

    public static void Show(Branch branch)
    {
        var panel = UIFactory.PopupFitted("ExpensesPopup", out var root);
        if (panel == null) return;
        panel.sizeDelta = new Vector2(840, 0); // ширше за звичайне вікно: назва, сума й кнопка в одному рядку
        panel.GetComponent<VerticalLayoutGroup>().spacing = 16;
        var popup = root.AddComponent<ExpensesPopup>();
        popup._branch = branch;
        popup.Build(panel, root);
        popup.Refresh();
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    // "Пальне", "Ремонт плит і холодильників": закупи й ремонт у кожної гілки свої
    static string Name(Branch branch, Expense expense)
    {
        string key = "expense_" + expense.ToString().ToLowerInvariant();
        return expense == Expense.Supplies || expense == Expense.Upkeep
            ? Loc.T(key + branch.data.branchNameKey.Replace("branch", ""))
            : Loc.T(key);
    }

    void Build(RectTransform panel, GameObject root)
    {
        UIFactory.PopupTitle(panel, Loc.T("expenses_title", _branch.GetLocalizedName()));
        _about = UIFactory.Text(panel, 30);
        _about.alignment = TextAlignmentOptions.Center;

        for (int i = 0; i < Expenses.COUNT; i++) _lines.Add(BuildLine(panel, (Expense)i));

        var rule = UIFactory.Text(panel, 28);
        rule.text      = Loc.T("expenses_margin", _branch.ActualMargin * 100, Expenses.MIN_MARGIN * 100) + "\n" + Loc.T("profit_rule", Loc.Money(Expenses.MEDIUM_INCOME));
        rule.color     = Theme.Muted;
        rule.alignment = TextAlignmentOptions.Center;

        _last = UIFactory.Text(panel, 30);
        _last.color     = Theme.Muted;
        _last.alignment = TextAlignmentOptions.Center;

        _payAll = UIFactory.Button(panel, () => GameManager.Instance.PayDebts(_branch));
        _payAll.SetStyle(Theme.Danger);
        _payAll.SetFont(Theme.Bold, 36);
        var close = UIFactory.Button(panel, () => Destroy(root));
        close.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(close, Loc.T("close"));
    }

    Line BuildLine(Transform panel, Expense expense)
    {
        var row = UIFactory.Line(panel);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = LINE_HEIGHT;
        var line = new Line { expense = expense, root = row.gameObject };
        line.note   = UIFactory.Caption(row, Name(_branch, expense));
        line.amount = UIFactory.Title(row, 36, UIFactory.AUTO);
        line.pay    = UIFactory.Button(row, () => GameManager.Instance.PayDebt(_branch, expense), PAY_WIDTH);
        line.pay.SetStyle(Theme.Danger);
        UIFactory.ShrinkToFit(line.note, 20);
        return line;
    }

    // "7% виручки" або "18% прибутку, сплата через 7 місяців"
    string ShareText(Expense expense)
    {
        double share = Expenses.Share(expense, _branch.Margin) * 100;
        if (expense != Expense.Profit) return Loc.T("expense_share", share);
        int months = _branch.Expenses.MonthsToTax(GameManager.Instance.MonthsPassed);
        return months == 1 ? Loc.T("profit_now", share) : Loc.T("profit_later", share, Loc.Months(months));
    }

    void Refresh()
    {
        var expenses = _branch.Expenses;
        var state    = expenses.State;
        bool debt    = expenses.HasDebt;

        _about.text  = debt
            ? Loc.T("expenses_debt_text")
            : Loc.T("expenses_text", Loc.Duration(GameManager.Instance.SecondsToPayday));
        _about.color = debt ? Theme.Alert : Theme.Muted;

        foreach (var line in _lines)
        {
            double owed = state.debt[(int)line.expense], bill = state.bill[(int)line.expense];
            bool rare = line.expense == Expense.Rent || line.expense == Expense.Tax;
            line.root.SetActive(!rare || owed + bill > 0); // орендують або володіють не всі

            double loss = 1 - Expenses.WorkFactorOf(line.expense);
            line.note.text  = owed <= 0 ? ShareText(line.expense)
                : loss > 0 ? Loc.T("expense_loss", loss * 100)
                : Loc.T("expense_grows", (Expenses.DEBT_GROWTH - 1) * 100);
            line.note.color = owed > 0 ? Theme.Alert : Theme.Muted;
            line.amount.gameObject.SetActive(owed <= 0);
            line.amount.text = Loc.Money(bill);
            line.pay.gameObject.SetActive(owed > 0);
            line.pay.interactable = _branch.branchMoney >= owed;
            UIFactory.SetLabel(line.pay, $"{Loc.T("expense_pay")}\n{Loc.Money(owed)}");
        }

        _last.gameObject.SetActive(state.lastIncome > 0);
        _last.text = Loc.T("expenses_last", Loc.Money(state.lastIncome), Loc.Money(state.lastCost),
            Loc.Money(state.lastIncome - state.lastCost));

        _payAll.gameObject.SetActive(debt);
        _payAll.interactable = _branch.branchMoney >= expenses.TotalDebt;
        UIFactory.SetLabel(_payAll, Loc.T("expenses_pay_all", Loc.Money(expenses.TotalDebt)));
    }
}
