using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Картка "Власний рахунок" у "Фінансах": вивід з гілки з податками й обмін на долари
public class OwnAccountUI : MonoBehaviour
{
    public const string NAME = "OwnAccount"; // за нею картку шукає навчання

    private Branch[] _branches;
    private List<GameButton> _shareButtons;
    private TMP_Text _goal; // на що гравець збирає долари
    private TMP_Text _hryvnias;
    private TMP_Text _dollars;
    private GameButton _fromButton;
    private TMP_Text _amountText;
    private TMP_Text _incomeTaxText;
    private TMP_Text _militaryTaxText;
    private TMP_Text _receivedText;
    private TMP_Text _owed; // гілка лишиться без грошей на рахунки й податки
    private GameButton _withdraw;
    private GameButton _exchange;

    private int _from;
    private int _share = FinancesScreenUI.Shares.Length - 1;

    private double Amount => System.Math.Floor(_branches[_from].FreeMoney * FinancesScreenUI.Shares[_share]);

    public static void Create(Transform list, Branch[] branches)
    {
        var card = UIFactory.Card(list);
        card.name = NAME;
        var view = card.gameObject.AddComponent<OwnAccountUI>();
        view._branches = branches;
        view._from     = Mathf.Max(0, System.Array.IndexOf(branches, GameManager.Instance.currentBranch));
        view.Build();
        view.Refresh();
    }

    void OnEnable()
    {
        GameManager.Instance.OnMoneyChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh;
    }

    void Build()
    {
        UIFactory.Title(transform, 41).text = Loc.T("own_title");
        _goal = UIFactory.Text(transform, 32);
        _goal.color = Theme.Accent;
        _dollars  = UIFactory.Pair(transform, 38, Loc.T("own_dollars"), true);
        _dollars.color = Theme.Positive;
        _hryvnias = UIFactory.Pair(transform, 34, Loc.T("own_hryvnias"), true);

        _fromButton = UIFactory.Button(transform, NextBranch);
        _fromButton.SetStyle(Theme.Quiet);
        _shareButtons = FinancesScreenUI.BuildShares(transform, share => { _share = share; Refresh(); });

        _amountText      = UIFactory.Pair(transform, 32, Loc.T("transfer_amount"));
        _incomeTaxText   = UIFactory.Pair(transform, 32, Loc.T("own_income_tax", OwnAccount.INCOME_TAX * 100));
        _militaryTaxText = UIFactory.Pair(transform, 32, Loc.T("own_military_tax", OwnAccount.MILITARY_TAX * 100));
        _receivedText    = UIFactory.Pair(transform, 38, Loc.T("own_received"), true);
        _receivedText.color = Theme.Positive;

        _owed = UIFactory.Text(transform, 30);
        _owed.color = Theme.Alert;

        _withdraw = UIFactory.Button(transform, () => GameManager.Instance.Withdraw(_branches[_from], Amount));
        _withdraw.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(_withdraw, Loc.T("own_withdraw"));

        _exchange = UIFactory.Button(transform, () => GameManager.Instance.BuyDollars());
        _exchange.SetStyle(Theme.Earn);
        _exchange.SetFont(Theme.Bold, 34);
    }

    void NextBranch()
    {
        _from = (_from + 1) % _branches.Length;
        Refresh();
    }

    void Refresh()
    {
        if (_exchange == null) return; // OnEnable спрацьовує ще до Build

        var gm = GameManager.Instance;
        _dollars.text  = Loc.Dollars(gm.dollars);
        _hryvnias.text = Loc.Money(gm.personalMoney);

        double missing = gm.Elections.Missing(gm.OpenBranchCount, gm.dollars, GameManager.Now);
        _goal.gameObject.SetActive(missing > 0);
        if (missing > 0) _goal.text = ElectionTexts.T("call_missing", Loc.Dollars(missing));

        UIFactory.SetLabel(_fromButton, $"<size=80%>{Loc.T("transfer_from")}</size>\n{_branches[_from].GetLocalizedName()}");
        FinancesScreenUI.ShowShare(_shareButtons, _share);

        double amount = Amount;
        _amountText.text      = Loc.Money(amount);
        _incomeTaxText.text   = "-" + Loc.Money(OwnAccount.GetIncomeTax(amount));
        _militaryTaxText.text = "-" + Loc.Money(OwnAccount.GetMilitaryTax(amount));
        _receivedText.text    = Loc.Money(OwnAccount.GetReceived(amount));
        _withdraw.interactable = amount > 0;

        double owed = _branches[_from].Expenses.Owed;
        bool keeps   = _branches[_from].KeepsReserve && owed > 0;
        bool lacking = !keeps && amount > 0 && _branches[_from].branchMoney - amount < owed;
        _owed.gameObject.SetActive(lacking || keeps);
        _owed.color = keeps ? Theme.Muted : Theme.Alert;
        if (keeps) _owed.text = Loc.T("own_reserved", Loc.Money(owed));
        if (lacking) _owed.text = Loc.T("own_owed", Loc.Money(owed));

        UIFactory.SetLabel(_exchange, $"{Loc.T("own_exchange", Loc.Dollars(gm.personalMoney / OwnAccount.DOLLAR_RATE))}" +
            $"\n<size=80%>{Loc.T("own_rate", Loc.Money(OwnAccount.DOLLAR_RATE))}</size>");
        _exchange.interactable = gm.personalMoney > 0;
    }
}
