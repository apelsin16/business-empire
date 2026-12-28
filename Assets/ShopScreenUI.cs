using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Магазин поверх усієї гри: помічники, діаманти, краса
public class ShopScreenUI : MonoBehaviour
{
    public  const int HELPERS  = 0;
    private const int DIAMONDS = 1;
    private const int BEAUTY   = 2;

    private const float TITLE_HEIGHT = 124f;
    private const float TABS_HEIGHT  = 105f;
    private const float SIDE         = 27f;
    private const float GAP          = 14f;
    private const float PRICE_WIDTH  = 150f;

    private static readonly string[] Tabs = { "shop_helpers", "shop_diamonds", "shop_beauty" };

    private static ShopScreenUI _open;

    private readonly Image[] _tabs = new Image[Tabs.Length];
    private readonly TMP_Text[] _tabLabels = new TMP_Text[Tabs.Length];
    private TMP_Text _diamonds;
    private ScrollRect _scroll;
    private RectTransform _list;
    private ShopBeautyUI _beauty;
    private int _tab;

    public static Sprite Picture(string name) => Resources.Load<Sprite>("Shop/" + name);

    public static void Open(int tab)
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null) return;
        if (_open != null) Destroy(_open.gameObject);

        var root = UIFactory.Create("Shop", canvas, typeof(Image));
        UIFactory.Stretch(root);
        root.GetComponent<Image>().color = Theme.Sky;
        _open = root.gameObject.AddComponent<ShopScreenUI>();
        _open.Build();
        _open.Show(tab);
    }

    void Start() => GameManager.Instance.OnDiamondsChanged += Refresh;

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnDiamondsChanged -= Refresh;
    }

    // ---- Побудова ----

    void Build()
    {
        var safe = UIFactory.Create("Safe", transform, typeof(SafeArea));

        var header = UIFactory.Create("Header", safe, typeof(Image));
        UIFactory.Top(header, 0, TITLE_HEIGHT + TABS_HEIGHT);
        header.offsetMin -= new Vector2(MainUI.BLEED, 0);
        header.offsetMax += new Vector2(MainUI.BLEED, MainUI.BLEED);
        header.GetComponent<Image>().color = Theme.Ink;

        BuildTitle(safe);
        BuildTabs(safe);

        var area = UIFactory.Create("List", safe);
        UIFactory.Stretch(area);
        area.offsetMax = new Vector2(0, -TITLE_HEIGHT - TABS_HEIGHT);
        _list   = UIFactory.ScrollList(area);
        _scroll = _list.GetComponentInParent<ScrollRect>();
    }

    void BuildTitle(Transform parent)
    {
        var line = UIFactory.Line(parent);
        UIFactory.Top(line, 14, TITLE_HEIGHT - 28, 36, SIDE);

        var title = UIFactory.Title(line, 62);
        title.color = Theme.Money;
        title.text  = Loc.T("shop_title");

        UIFactory.Picture(line, Theme.Icon("diamond"), 46, 46);
        _diamonds = UIFactory.Title(line, 42, UIFactory.AUTO);
        _diamonds.color = Color.white;

        var close = UIFactory.Create("Close", line, typeof(Image), typeof(Button), typeof(LayoutElement));
        UIFactory.Round(close.GetComponent<Image>(), Theme.Tab, 30);
        close.GetComponent<LayoutElement>().minWidth = TITLE_HEIGHT - 28;
        close.GetComponent<Button>().onClick.AddListener(() => Destroy(gameObject));
        var cross = UIFactory.Create("Cross", close, typeof(Image));
        cross.sizeDelta = new Vector2(42, 42);
        cross.GetComponent<Image>().sprite = Theme.Icon("close");
        cross.GetComponent<Image>().raycastTarget = false;
    }

    void BuildTabs(Transform parent)
    {
        var bar = UIFactory.Line(parent);
        UIFactory.Top(bar, TITLE_HEIGHT, TABS_HEIGHT, SIDE, SIDE);
        bar.GetComponent<HorizontalLayoutGroup>().spacing = GAP;
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i;
            var tab = UIFactory.Create("Tab", bar, typeof(Image), typeof(Button), typeof(LayoutElement));
            Share(tab);
            tab.GetComponent<Button>().onClick.AddListener(() => Show(index));
            _tabs[i] = tab.GetComponent<Image>();
            _tabLabels[i] = UIFactory.Title(tab, 36);
            _tabLabels[i].alignment = TextAlignmentOptions.Center;
            _tabLabels[i].text      = Loc.T(Tabs[i]);
            UIFactory.Stretch(_tabLabels[i].rectTransform);
            UIFactory.ShrinkToFit(_tabLabels[i], 24);
        }
    }

    // Однакова частка рядка для кожного елемента
    public static void Share(RectTransform rect)
    {
        var layout = rect.GetComponent<LayoutElement>();
        if (layout == null) layout = rect.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 0;
        layout.flexibleWidth  = 1;
    }

    void Show(int tab)
    {
        _tab = tab;
        _beauty = null; // інша вкладка починає з початку
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool active = i == tab;
            UIFactory.Round(_tabs[i], active ? Theme.Sky : Theme.Tab, 36, true);
            _tabLabels[i].color = active ? Theme.Ink : Color.white;
        }
        Refresh();
        _scroll.verticalNormalizedPosition = 1;
    }

    void Refresh()
    {
        _diamonds.text = GameManager.Instance.diamonds.ToString();
        UIFactory.Clear(_list);
        if (Payments.IS_TEST) Note(_list, "shop_test_note");
        switch (_tab)
        {
            case HELPERS:  BuildHelpers();  break;
            case DIAMONDS: BuildDiamonds(); break;
            case BEAUTY:
                if (_beauty == null) _beauty = new ShopBeautyUI(_list, Refresh);
                _beauty.Build();
                break;
        }
    }

    static void Note(Transform list, string key)
    {
        var note = UIFactory.Text(list, 30);
        note.alignment = TextAlignmentOptions.Center;
        note.color     = Theme.Muted;
        note.text      = Loc.T(key);
    }

    // Кнопка покупки; після неї екран показує новий стан
    public static GameButton BuyButton(Transform parent, ShopItem item, string name, string label, Action onBought)
    {
        var button = UIFactory.Button(parent, () => Payments.Buy(item, name, () =>
        {
            GameManager.Instance.Deliver(item);
            onBought();
        }));
        button.SetFont(Theme.Bold, 36);
        UIFactory.SetLabel(button, label);
        return button;
    }

    // ---- Помічники ----

    void BuildHelpers()
    {
        BuildHelper(Shop.Kum, 2);
        BuildHelper(Shop.GoldManager, 2);

        UIFactory.Title(_list, 38).text = Loc.T("shop_later");
        BuildLater("global");
        BuildLater("season");

        var restore = UIFactory.Button(_list, Payments.Restore);
        restore.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(restore, Loc.T("shop_restore"));
    }

    void BuildHelper(ShopItem item, int perks)
    {
        string key = "shop_" + item.id;
        var card = UIFactory.Card(_list);
        var line = UIFactory.Line(card);
        line.GetComponent<HorizontalLayoutGroup>().spacing = 28;

        var frame = UIFactory.Create("Portrait", line, typeof(Image), typeof(Mask), typeof(LayoutElement));
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, 32);
        var size = frame.GetComponent<LayoutElement>();
        size.minWidth  = size.preferredWidth = 280;
        size.minHeight = 310;
        var portrait = UIFactory.Create("Image", frame, typeof(Image), typeof(AspectRatioFitter));
        portrait.GetComponent<Image>().sprite = Picture(item.id);
        var fitter = portrait.GetComponent<AspectRatioFitter>();
        fitter.aspectRatio = 1;
        fitter.aspectMode  = AspectRatioFitter.AspectMode.EnvelopeParent;

        var texts = Stack(line, 12);
        Share(texts);
        UIFactory.Title(texts, 42).text = Loc.T(key);
        var motto = UIFactory.Text(texts, 31);
        motto.color = Theme.Muted;
        motto.text  = Loc.T(key + "_motto");
        for (int i = 1; i <= perks; i++)
        {
            var perk  = UIFactory.Line(texts);
            perk.GetComponent<HorizontalLayoutGroup>().spacing = 14;
            var check = UIFactory.Picture(perk, Theme.Icon("check"), 34, 34);
            check.color = Theme.Positive;
            UIFactory.Text(perk, 31).text = Loc.T(key + "_perk" + i);
        }

        if (GameManager.Instance.Shop.Owns(item)) Owned(card);
        else BuyButton(card, item, Loc.T(key), Loc.T("shop_buy_forever", Payments.Price(item)), Refresh);
    }

    public static RectTransform Stack(Transform parent, float spacing)
    {
        var stack  = UIFactory.Create("Stack", parent, typeof(VerticalLayoutGroup));
        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment         = TextAnchor.MiddleLeft;
        layout.childForceExpandHeight = false;
        return stack;
    }

    public static void Owned(Transform card)
    {
        var owned = UIFactory.Title(card, 36, 0, 70);
        owned.alignment = TextAlignmentOptions.Center;
        owned.color     = Theme.Positive;
        owned.text      = Loc.T("shop_owned");
    }

    void BuildLater(string name)
    {
        var row = UIFactory.Row(_list, 142);
        UIFactory.Round(row.GetComponent<Image>(), Theme.Locked, 40);
        UIFactory.Picture(row, Picture(name), 130, 0);
        UIFactory.Caption(row, Loc.T("shop_" + name)).text = Loc.T($"shop_{name}_text");
    }

    // ---- Діаманти ----

    void BuildDiamonds()
    {
        var gm = GameManager.Instance;

        var free = UIFactory.Card(_list);
        var left = UIFactory.Pair(free, 38, Loc.T("shop_free"));
        left.fontSize = 31;
        left.color    = Theme.Muted;
        left.text     = Loc.T("shop_videos_left", gm.Shop.VideosLeft, Shop.VIDEOS_PER_DAY);
        var watch = UIFactory.Button(free, () => Payments.ShowVideo(gm.RewardVideo));
        watch.SetStyle(Theme.Earn);
        watch.SetFont(Theme.Bold, 36);
        watch.SetContent(Loc.T("shop_watch", Shop.VIDEO_REWARD), Theme.Icon("diamond"), false);
        watch.interactable = gm.Shop.VideosLeft > 0;

        var packs = UIFactory.Line(_list);
        foreach (var item in Shop.Diamonds) BuildPack(packs, item);

        UIFactory.Title(_list, 41).text = Loc.T("shop_spend");
        BuildUse("coins",  "double", Shop.DOUBLE_COST);
        BuildUse("fine",   "cancel", Shop.CANCEL_COST);
        BuildUse("wrench", "fix",    Shop.CANCEL_COST);
        BuildStory();
        Note(_list, "shop_diamonds_note");
    }

    void BuildPack(Transform parent, ShopItem item)
    {
        var card = UIFactory.Card(parent);
        Share(card);
        var layout = card.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 20, 20);
        layout.spacing = 10;

        UIFactory.Picture(card, Picture(item.id), 0, 160);
        var amount = UIFactory.Title(card, 50);
        amount.alignment = TextAlignmentOptions.Center;
        amount.text      = item.diamonds.ToString();

        // Знижка проти найменшого пакета
        var small  = Shop.Diamonds[0];
        int saving = Mathf.RoundToInt((1 - (float)item.price * small.diamonds / (item.diamonds * small.price)) * 100);
        var note = UIFactory.Text(card, 30, 0, 40);
        note.alignment = TextAlignmentOptions.Center;
        note.color     = Theme.Positive;
        note.text      = saving > 0 ? Loc.T("shop_saving", saving) : Loc.T("shop_handful");
        UIFactory.ShrinkToFit(note, 20);

        BuyButton(card, item, Loc.T("shop_pack", item.diamonds), Payments.Price(item), () => { });
    }

    RectTransform BuildUse(string picture, string key, int cost)
    {
        var row = UIFactory.Row(_list, 150);
        UIFactory.Picture(row, Picture(picture), 130, 0);
        UIFactory.Caption(row, Loc.T("shop_use_" + key)).text = Loc.T($"shop_use_{key}_text");
        if (cost > 0)
        {
            var price = UIFactory.Title(row, 42, UIFactory.AUTO);
            price.text = cost.ToString();
            UIFactory.Picture(row, Theme.Icon("diamond"), 42, 42);
        }
        return row;
    }

    // Єдине, що замовляють просто тут: решту пропонують вікна, коли вона потрібна
    void BuildStory()
    {
        var gm  = GameManager.Instance;
        var row = BuildUse("tv", "story", 0);
        row.GetComponent<LayoutElement>().preferredHeight = 190;
        row.GetComponentsInChildren<TMP_Text>()[1].text = Loc.T("shop_use_story_text", gm.currentBranch.GetLocalizedName());

        var order = UIFactory.Button(row, () =>
        {
            if (!gm.OrderStory()) return;
            Refresh();
            Toast.Show(Loc.T("shop_story_done", gm.currentBranch.GetLocalizedName()));
        }, PRICE_WIDTH);
        order.SetFont(Theme.Bold, 38);
        if (gm.Shop.StoryAvailable) order.SetContent(Shop.STORY_COST.ToString(), Theme.Icon("diamond"), false);
        else UIFactory.SetLabel(order, Loc.T("shop_tomorrow"));
        order.interactable = gm.Shop.StoryAvailable && gm.diamonds >= Shop.STORY_COST;
    }
}
