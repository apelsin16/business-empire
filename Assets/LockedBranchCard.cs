using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Замість карток бізнесів, поки гілку не відкрито: перший бізнес, ціна і кнопка
public class LockedBranchCard : MonoBehaviour
{
    private const float HEIGHT = 590f;
    private const float SIDE   = 32f;

    private Branch _branch;
    private TMP_Text _payer;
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
        string first = "";
        var art = BusinessCard.BuildArt(transform);
        if (_branch.Businesses.Count > 0)
        {
            var data = _branch.Businesses[0].data;
            first = Loc.T(data.businessName);
            if (data.levelSprites != null && data.levelSprites.Length > 0) art.sprite = data.levelSprites[0];
        }

        var title = UIFactory.Title(transform, 41);
        UIFactory.Top(title.rectTransform, 268, 52, SIDE, SIDE);
        UIFactory.ShrinkToFit(title, 28);
        title.text = Loc.T("branch_locked", _branch.GetLocalizedName());

        var text = UIFactory.Text(transform, 32);
        UIFactory.Top(text.rectTransform, 324, 44, SIDE, SIDE);
        UIFactory.ShrinkToFit(text, 24);
        text.text = Loc.T("branch_locked_text", first);

        _payer = UIFactory.Text(transform, 32);
        UIFactory.Top(_payer.rectTransform, 370, 44, SIDE, SIDE);
        UIFactory.ShrinkToFit(_payer, 24);
        _payer.color = Theme.Muted;

        _open = UIFactory.Button(transform, () =>
        {
            if (GameManager.Instance.OpenBranch(_branch)) onOpened();
        });
        UIFactory.Top((RectTransform)_open.transform, 438, 118, SIDE, SIDE);
        _open.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(_open, Loc.T("branch_open", Loc.Money(_branch.data.unlockCost)));
    }

    void Refresh()
    {
        var payer = GameManager.Instance.currentBranch;
        _payer.text = Loc.T("protection_payer", payer.GetLocalizedName(), Loc.Money(payer.branchMoney));
        _open.interactable = payer.branchMoney >= _branch.data.unlockCost;
    }
}
