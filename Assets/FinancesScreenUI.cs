using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Фінанси": власний рахунок, рахунки гілок і переказ між ними з податком
public class FinancesScreenUI : MonoBehaviour
{
    public const string ACCOUNTS = "Accounts"; // за нею картку шукає навчання

    public static readonly double[] Shares = { 0.1, 0.25, 0.5, 1 };

    private RectTransform _content;
    private Branch[] _branches;
    private readonly List<TMP_Text> _balances = new List<TMP_Text>();
    private readonly List<RectTransform> _bars = new List<RectTransform>();
    private GameButton _fromButton;
    private GameButton _toButton;
    private GameButton _transferButton;
    private List<GameButton> _shareButtons;
    private TMP_Text _amountText;
    private TMP_Text _taxText;
    private TMP_Text _receivedText;

    private int _from = 0;
    private int _to = 1;
    private int _share = 1;

    private double Amount => System.Math.Floor(_branches[_from].branchMoney * Shares[_share]);

    void Awake() => _content = UIFactory.ScrollList(transform);

    void OnEnable()
    {
        GameManager.Instance.OnMoneyChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh;
    }

    // Будуємо заново щоразу, коли відкрито нову гілку
    void Build(Branch[] branches)
    {
        _branches = branches;
        UIFactory.Clear(_content);
        _balances.Clear();
        _bars.Clear();
        _transferButton = null;

        OwnAccountUI.Create(_content, branches);
        BuildAccounts(UIFactory.Card(_content));
        var transfer = UIFactory.Card(_content);
        UIFactory.Title(transfer, 41).text = Loc.T("transfer_title");
        if (_branches.Length < 2) UIFactory.Text(transfer, 32).text = Loc.T("transfer_locked");
        else BuildTransfer(transfer);
    }

    void BuildAccounts(Transform card)
    {
        card.name = ACCOUNTS;
        UIFactory.Title(card, 41).text = Loc.T("accounts_title");
        foreach (var branch in _branches)
        {
            _balances.Add(UIFactory.Pair(card, 34, branch.GetLocalizedName(), true));
            var fill = UIFactory.Bar(card, Theme.Money, 9);
            fill.parent.gameObject.AddComponent<LayoutElement>().preferredHeight = 18;
            _bars.Add(fill);
        }
    }

    void BuildTransfer(Transform card)
    {
        var direction = UIFactory.Line(card);
        _fromButton = UIFactory.Button(direction, () => Switch(ref _from, ref _to));
        var arrow = UIFactory.Create("Arrow", direction, typeof(Image), typeof(LayoutElement));
        arrow.GetComponent<Image>().sprite         = Theme.Icon("arrow");
        arrow.GetComponent<Image>().color          = Theme.Muted;
        arrow.GetComponent<Image>().preserveAspect = true;
        var arrowSize = arrow.GetComponent<LayoutElement>();
        arrowSize.minWidth = arrowSize.preferredWidth = arrowSize.preferredHeight = 48;
        _toButton = UIFactory.Button(direction, () => Switch(ref _to, ref _from));
        _fromButton.SetStyle(Theme.Quiet);
        _toButton.SetStyle(Theme.Quiet);

        _shareButtons = BuildShares(card, share => { _share = share; Refresh(); });

        _amountText = UIFactory.Pair(card, 32, Loc.T("transfer_amount"));
        _taxText    = UIFactory.Pair(card, 32, Loc.T("transfer_tax"));
        _receivedText = UIFactory.Pair(card, 38, Loc.T("transfer_received"), true);
        _receivedText.color = Theme.Positive;

        _transferButton = UIFactory.Button(card, () => _branches[_from].TransferTo(_branches[_to], Amount));
        _transferButton.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(_transferButton, Loc.T("transfer"));
    }

    // Ряд кнопок 10%…100%: яку частину рахунку взяти
    public static List<GameButton> BuildShares(Transform card, System.Action<int> onChosen)
    {
        var buttons = new List<GameButton>();
        var line = UIFactory.Line(card);
        for (int i = 0; i < Shares.Length; i++)
        {
            int index = i;
            var button = UIFactory.Button(line, () => onChosen(index));
            UIFactory.SetLabel(button, $"{Shares[i] * 100:F0}%");
            buttons.Add(button);
        }
        return buttons;
    }

    public static void ShowShare(List<GameButton> buttons, int chosen)
    {
        for (int i = 0; i < buttons.Count; i++)
            buttons[i].SetStyle(i == chosen ? Theme.Spend : Theme.Quiet);
    }

    // Наступна гілка по колу. Якщо її вже вибрано з іншого боку, сторони міняються місцями
    void Switch(ref int side, ref int other)
    {
        int previous = side;
        side = (side + 1) % _branches.Length;
        if (side == other) other = previous;
        Refresh();
    }

    void Refresh()
    {
        var open = System.Array.FindAll(GameManager.Instance.branches, b => b != null && b.IsOpen);
        if (_branches == null || open.Length != _branches.Length) Build(open);

        double max = 0;
        foreach (var branch in _branches) max = System.Math.Max(max, branch.branchMoney);
        for (int i = 0; i < _branches.Length; i++)
        {
            _balances[i].text = Loc.Money(_branches[i].branchMoney);
            UIFactory.SetFill(_bars[i], max > 0 ? _branches[i].branchMoney / max : 0);
        }

        if (_transferButton == null) return;

        UIFactory.SetLabel(_fromButton, $"<size=80%>{Loc.T("transfer_from")}</size>\n{_branches[_from].GetLocalizedName()}");
        UIFactory.SetLabel(_toButton,   $"<size=80%>{Loc.T("transfer_to")}</size>\n{_branches[_to].GetLocalizedName()}");
        ShowShare(_shareButtons, _share);

        double amount   = Amount;
        double factor   = GameManager.Instance.Synergies.TaxFactor;
        double received = TransferTax.GetReceived(amount, factor);
        _amountText.text   = Loc.Money(amount);
        _taxText.text      = $"{TransferTax.GetRate(amount) * factor * 100:0.#}%   -{Loc.Money(amount - received)}";
        _receivedText.text = Loc.Money(received);
        _transferButton.interactable = amount > 0;
    }
}
