using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Фінанси": рахунки гілок і переказ між ними з податком
public class FinancesScreenUI : MonoBehaviour
{
    private static readonly double[] Shares = { 0.1, 0.25, 0.5, 1 };

    private RectTransform _content;
    private Branch[] _branches;
    private readonly List<TMP_Text> _balances = new List<TMP_Text>();
    private GameButton _fromButton;
    private GameButton _toButton;
    private GameButton _transferButton;
    private readonly List<GameButton> _shareButtons = new List<GameButton>();
    private TMP_Text _preview;

    private int _from = 0;
    private int _to = 1;
    private int _share = 1;

    private double Amount => System.Math.Floor(_branches[_from].branchMoney * Shares[_share]);

    void Awake() => _content = UIFactory.ScrollList(transform);

    // Будуємо заново щоразу, коли відкрито нову гілку
    void Build(Branch[] branches)
    {
        _branches = branches;
        foreach (Transform row in _content)
        {
            row.gameObject.SetActive(false); // Destroy спрацює лише в кінці кадру
            Destroy(row.gameObject);
        }
        _balances.Clear();
        _shareButtons.Clear();
        _transferButton = null;

        foreach (var branch in _branches)
            _balances.Add(UIFactory.Text(UIFactory.Row(_content, 90), 34));

        if (_branches.Length < 2) // переказувати нікуди
        {
            UIFactory.Text(UIFactory.Row(_content, 130), 32).text = Loc.T("transfer_locked");
            return;
        }

        var direction = UIFactory.Row(_content, 130);
        _fromButton = UIFactory.Button(direction, () => Switch(ref _from, ref _to));
        _toButton   = UIFactory.Button(direction, () => Switch(ref _to, ref _from));

        _fromButton.SetStyle(Theme.Quiet);
        _toButton.SetStyle(Theme.Quiet);

        var shares = UIFactory.Row(_content, 110);
        for (int i = 0; i < Shares.Length; i++)
        {
            int index = i;
            var button = UIFactory.Button(shares, () => { _share = index; Refresh(); });
            UIFactory.SetLabel(button, $"{Shares[i] * 100:F0}%");
            _shareButtons.Add(button);
        }

        _preview = UIFactory.Text(UIFactory.Row(_content, 200), 32);

        _transferButton = UIFactory.Button(UIFactory.Row(_content, 130),
            () => _branches[_from].TransferTo(_branches[_to], Amount));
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

        for (int i = 0; i < _branches.Length; i++)
            _balances[i].text = $"{_branches[i].GetLocalizedName()}: {Loc.Money(_branches[i].branchMoney)}";

        if (_transferButton == null) return;

        UIFactory.SetLabel(_fromButton, $"{Loc.T("transfer_from")}\n{_branches[_from].GetLocalizedName()}");
        UIFactory.SetLabel(_toButton,   $"{Loc.T("transfer_to")}\n{_branches[_to].GetLocalizedName()}");
        for (int i = 0; i < _shareButtons.Count; i++)
            _shareButtons[i].SetStyle(i == _share ? Theme.Spend : Theme.Quiet);

        double amount   = Amount;
        double factor   = GameManager.Instance.Synergies.TaxFactor;
        double received = TransferTax.GetReceived(amount, factor);
        _preview.text =
            $"{Loc.T("transfer_amount")}: {Loc.Money(amount)}\n" +
            $"{Loc.T("transfer_tax")} {TransferTax.GetRate(amount) * factor * 100:0.#}%: {Loc.Money(amount - received)}\n" +
            $"{Loc.T("transfer_received")}: {Loc.Money(received)}";

        UIFactory.SetLabel(_transferButton, Loc.T("transfer"));
        _transferButton.interactable = amount > 0;
    }
}
