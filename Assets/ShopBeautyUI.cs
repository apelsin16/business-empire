using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вкладка «Краса»: набори прикрас і власні вивіски. Приміряти можна до покупки
public class ShopBeautyUI
{
    private const string MODEL        = "food_restaurant"; // на цьому бізнесі все приміряють
    private const float  SIDE         = 32f;
    private const float  TILE_ART     = 142f;
    private const float  TILE_BORDER  = 8f;
    private const float  ACTION_WIDTH = 240f;

    private readonly Transform _list;
    private readonly Action _rebuild;
    private readonly BusinessState _model;
    private readonly List<Image> _tiles = new List<Image>();

    private ShopItem _shown = Shop.Sets[0]; // null: приміряємо вивіску
    private string _typed = "";
    private BusinessArt _art;
    private TMP_Text _note;
    private RectTransform _action;

    public ShopBeautyUI(Transform list, Action rebuild)
    {
        _list    = list;
        _rebuild = rebuild;
        foreach (var branch in GameManager.Instance.branches)
            foreach (var business in branch.Businesses)
                if (business.data.businessName == MODEL) _model = business;

        // Починаємо з того, що вже прикрашає вулицю
        var active = Array.Find(Shop.Sets, set => set.id == OurShop.State.activeSet);
        if (active != null) _shown = active;
    }

    static Shop OurShop => GameManager.Instance.Shop;

    public void Build()
    {
        if (_shown == null && OurShop.Owns(Shop.OwnSigns)) _shown = Shop.Sets[0]; // вивіску вже куплено

        BuildPreview();

        UIFactory.Title(_list, 41).text = Loc.T("shop_sets");
        _tiles.Clear();
        for (int i = 0; i < Shop.Sets.Length; i += 2)
        {
            var line = UIFactory.Line(_list);
            BuildTile(line, Shop.Sets[i]);
            BuildTile(line, Shop.Sets[i + 1]);
        }
        if (OurShop.CanBuyAllSets)
            ShopScreenUI.BuyButton(_list, Shop.AllSets, Loc.T("shop_sets"),
                Loc.T("shop_buy_sets", Payments.Price(Shop.AllSets)), _rebuild).SetStyle(Theme.Quiet);

        BuildSigns();
        ShowPreview();
    }

    // ---- Приміряння ----

    void BuildPreview()
    {
        const float below = 210f; // підпис і кнопка під малюнком
        var card = UIFactory.Create("Preview", _list, typeof(Image), typeof(LayoutElement));
        UIFactory.Round(card.GetComponent<Image>(), Theme.Card, BusinessCard.RADIUS);
        card.GetComponent<LayoutElement>().preferredHeight = BusinessArt.Height + below;
        _art = BusinessCard.BuildArt(card);

        _note = UIFactory.Text(card, 31);
        UIFactory.Top(_note.rectTransform, BusinessArt.Height + 14, 50, SIDE, SIDE);
        _note.color = Theme.Muted;
        UIFactory.ShrinkToFit(_note, 22);

        _action = UIFactory.Line(card);
        UIFactory.Top(_action, BusinessArt.Height + 72, 110, SIDE, SIDE);
    }

    void ShowPreview()
    {
        string sign = _shown == null && _typed.Length > 0 ? _typed : _model.signName;
        _art.ShowPreview(_model.data, sign, _shown?.id);
        for (int i = 0; i < _tiles.Count; i++)
            _tiles[i].color = Shop.Sets[i] == _shown ? Theme.Accent : Theme.Card;

        UIFactory.Clear(_action);
        if (_shown == null)
        {
            _note.text = Loc.T("shop_sign_preview");
            ShopScreenUI.BuyButton(_action, Shop.OwnSigns, Loc.T("shop_own_signs"),
                Loc.T("shop_buy_signs", Payments.Price(Shop.OwnSigns)), _rebuild);
            return;
        }

        _note.text = Loc.T(_shown.id == Shop.WEDDING ? "shop_set_wedding_only" : "shop_set_everywhere");
        string name = Loc.T(_shown.id);
        if (!OurShop.Owns(_shown))
        {
            ShopScreenUI.BuyButton(_action, _shown, name,
                Loc.T("shop_buy_named", name, Payments.Price(_shown)), _rebuild);
            return;
        }

        bool active = OurShop.State.activeSet == _shown.id;
        var use = UIFactory.Button(_action, () =>
        {
            GameManager.Instance.UseSet(active ? null : _shown);
            _rebuild();
        });
        use.SetFont(Theme.Bold, 36);
        use.SetStyle(active ? Theme.Quiet : Theme.Spend);
        UIFactory.SetLabel(use, Loc.T(active ? "shop_set_off" : "shop_set_on"));
    }

    void BuildTile(Transform line, ShopItem set)
    {
        var tile = UIFactory.Create("Tile", line, typeof(Image), typeof(Button));
        ShopScreenUI.Share(tile);
        var border = tile.GetComponent<Image>(); // видно лише навколо, коли набір вибрано
        UIFactory.Round(border, Theme.Card, 34);
        _tiles.Add(border);
        tile.GetComponent<Button>().onClick.AddListener(() =>
        {
            _shown = set;
            ShowPreview();
        });
        var outer = tile.gameObject.AddComponent<VerticalLayoutGroup>();
        int pad = (int)TILE_BORDER;
        outer.padding = new RectOffset(pad, pad, pad, pad);

        var inner = UIFactory.Create("Inner", tile, typeof(Image), typeof(VerticalLayoutGroup));
        UIFactory.Round(inner.GetComponent<Image>(), Theme.Card, 28);
        inner.GetComponent<Image>().raycastTarget = false;
        inner.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;

        var frame = UIFactory.Create("Art", inner, typeof(Image), typeof(Mask), typeof(LayoutElement));
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, 28, true);
        frame.GetComponent<Image>().raycastTarget = false;
        frame.GetComponent<LayoutElement>().preferredHeight = TILE_ART;
        BusinessArt.Create(frame).ShowPreview(_model.data, _model.signName, set.id);

        var caption = UIFactory.Line(inner);
        caption.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 8, 12);
        var name = UIFactory.Title(caption, 32, 0, 44);
        UIFactory.ShrinkToFit(name, 20);
        name.text = Loc.T(set.id);
        bool owned = OurShop.Owns(set);
        var price = UIFactory.Title(caption, 30, UIFactory.AUTO);
        price.color = owned ? Theme.Positive : Theme.Ink;
        price.text  = owned ? Loc.T("shop_have") : Payments.Price(set);
    }

    // ---- Власні вивіски ----

    void BuildSigns()
    {
        var card = UIFactory.Card(_list);
        UIFactory.Title(card, 41).text = Loc.T("shop_own_signs");
        var hint = UIFactory.Text(card, 31);
        hint.color = Theme.Muted;

        if (!OurShop.Owns(Shop.OwnSigns))
        {
            hint.text = Loc.T("shop_signs_try");
            var input = UIFactory.Input(card, Loc.T("shop_sign_placeholder"), BusinessNames.MAX_LENGTH);
            input.text = _typed;
            input.onSelect.AddListener(_ => TrySign());
            input.onValueChanged.AddListener(value =>
            {
                _typed = BusinessNames.Clean(value);
                TrySign();
            });
            return;
        }

        hint.text = Loc.T("shop_signs_owned");
        foreach (var branch in GameManager.Instance.branches)
        {
            if (!branch.IsOpen) continue;
            foreach (var business in branch.Businesses)
                if (business.isUnlocked) BuildSignRow(card, business);
        }
    }

    void TrySign()
    {
        _shown = null;
        ShowPreview();
    }

    void BuildSignRow(Transform card, BusinessState business)
    {
        var line = UIFactory.Line(card);
        UIFactory.Caption(line, business.signName).text = Loc.T(business.data.businessName);
        var change = UIFactory.Button(line, () => SignPopup.Show(business, _rebuild), ACTION_WIDTH);
        UIFactory.SetLabel(change, Loc.T("shop_sign_change"));
    }
}
