using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Замість карток бізнесів, поки гілку не відкрито: перший бізнес, ціна і кнопка
public class LockedBranchCard : MonoBehaviour
{
    private const float HEIGHT = BusinessCard.ART_HEIGHT + 344f;
    private const float SIDE   = 32f;

    private Branch _branch;
    private TMP_Text _balance;
    private GameButton _open;

    public static GameObject Create(Transform list, Branch branch, Action onOpened)
    {
        var rect = UIFactory.Create("LockedBranchCard", list, typeof(Image), typeof(LayoutElement));
        UIFactory.Round(rect.GetComponent<Image>(), Theme.Card, BusinessCard.RADIUS);
        rect.GetComponent<LayoutElement>().preferredHeight = HEIGHT;

        var card = rect.gameObject.AddComponent<LockedBranchCard>();
        card._branch = branch;
        card.Build(onOpened);
        card.Refresh();
        return rect.gameObject;
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    void Build(Action onOpened)
    {
        var first = _branch.Businesses[0];
        BusinessCard.BuildArt(transform).Show(first);

        var title = UIFactory.Title(transform, 41);
        UIFactory.Top(title.rectTransform, BusinessCard.ART_HEIGHT + 22, 52, SIDE, SIDE);
        UIFactory.ShrinkToFit(title, 28);
        title.text = Loc.T("branch_locked", _branch.GetLocalizedName());

        var text = UIFactory.Text(transform, 32);
        UIFactory.Top(text.rectTransform, BusinessCard.ART_HEIGHT + 78, 44, SIDE, SIDE);
        UIFactory.ShrinkToFit(text, 24);
        text.text = Loc.T("branch_locked_text", Loc.T(first.data.businessName));

        _balance = UIFactory.Text(transform, 32);
        UIFactory.Top(_balance.rectTransform, BusinessCard.ART_HEIGHT + 124, 44, SIDE, SIDE);
        UIFactory.ShrinkToFit(_balance, 22);
        _balance.color = Theme.Muted;

        _open = UIFactory.Button(transform, () =>
        {
            if (GameManager.Instance.OpenBranch(_branch)) onOpened();
        });
        UIFactory.Top((RectTransform)_open.transform, BusinessCard.ART_HEIGHT + 192, 118, SIDE, SIDE);
        _open.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(_open, Loc.T("branch_open", Loc.Dollars(GameManager.Instance.NextBranchCost)));
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        _balance.text = Loc.T("branch_dollars", Loc.Dollars(gm.dollars));
        _open.interactable = gm.dollars >= gm.NextBranchCost;
    }
}
