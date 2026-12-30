using System;
using UnityEngine;

// Рядок над картками бізнесів: по скільки клієнтів залучати
public class BuyModeBar : MonoBehaviour
{
    public  const float HEIGHT = 112f;
    private const float GAP    = 14f;
    private const float LABEL_WIDTH = 280f;

    private readonly GameButton[] _buttons = new GameButton[BuyMode.Modes.Length];

    public static GameObject Create(Transform parent, float top)
    {
        var bar = UIFactory.Line(parent);
        UIFactory.Top(bar, top + GAP, HEIGHT - GAP, UIFactory.LIST_PADDING, UIFactory.LIST_PADDING);
        bar.gameObject.AddComponent<BuyModeBar>();
        return bar.gameObject;
    }

    void Awake()
    {
        var label = UIFactory.Text(transform, 32, LABEL_WIDTH);
        UIFactory.ShrinkToFit(label, 24);
        label.text = Loc.T("buy_mode");

        for (int i = 0; i < _buttons.Length; i++)
        {
            int mode = BuyMode.Modes[i];
            _buttons[i] = UIFactory.Button(transform, () => Choose(mode));
            _buttons[i].SetFont(Theme.Bold, 36);
            UIFactory.SetLabel(_buttons[i], mode == BuyMode.ALL_MONEY ? Loc.T("buy_max") : "×" + mode);
        }
        Refresh();
    }

    void Choose(int mode)
    {
        BuyMode.Choose(mode);
        Refresh();
    }

    void Refresh()
    {
        int current = Array.IndexOf(BuyMode.Modes, BuyMode.Current);
        for (int i = 0; i < _buttons.Length; i++)
            _buttons[i].SetStyle(i == current ? Theme.Spend : Theme.Quiet);
    }
}
