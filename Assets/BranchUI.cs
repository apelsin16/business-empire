using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Бізнеси": вкладки гілок, картки бізнесів, сірі схеми, синергії і кнопка заробітку
public class BranchUI : MonoBehaviour
{
    private const float TABS_HEIGHT = 105f;
    private const float SIDE        = 27f;

    private const float TAB_MIN_WIDTH = 210f;
    private const float TAB_PADDING   = 110f; // з місцем для замка в кутку
    private const float ALL_WIDTH     = 150f;

    private const int ALL_BRANCHES = -1; // замість номера гілки: список усіх

    private Branch[] _branches;
    private readonly List<Image> _tabs = new List<Image>();
    private readonly List<TMP_Text> _tabLabels = new List<TMP_Text>();
    private readonly List<GameObject> _locks = new List<GameObject>();
    private readonly List<GameObject> _cards = new List<GameObject>();
    private ScrollRect _tabScroll;
    private Image _allTab;
    private TMP_Text _allLabel;
    private RectTransform _listArea;
    private RectTransform _list;
    private GameObject _buyModes;
    private Transform _synergies;
    private ElectionBanner _elections;

    void Awake()
    {
        _branches = System.Array.FindAll(GameManager.Instance.branches, b => b != null && b.data != null);
        BuildTabs();

        _listArea = UIFactory.Create("List", transform);
        UIFactory.Stretch(_listArea);
        _list = UIFactory.ScrollList(_listArea);
        _buyModes = BuyModeBar.Create(transform, TABS_HEIGHT);
        _elections = ElectionBanner.Create(_list);
        _synergies = SynergiesUI.Create(_list);
        Courier.Create(_listArea, _cards);

        int current = System.Array.IndexOf(_branches, GameManager.Instance.currentBranch);
        ShowBranch(current);
        ScrollToTab(current);
    }

    // Вкладок більше, ніж вміщається: показуємо відкриту посередині
    void ScrollToTab(int index)
    {
        var bar = _tabScroll.content;
        LayoutRebuilder.ForceRebuildLayoutImmediate(bar);
        float width = _tabScroll.viewport.rect.width;
        float x     = _tabs[index].rectTransform.localPosition.x - width / 2;
        bar.anchoredPosition = new Vector2(-Mathf.Clamp(x, 0, Mathf.Max(0, bar.rect.width - width)), 0);
    }

    void BuildTabs()
    {
        var background = UIFactory.Create("Tabs", transform, typeof(Image));
        UIFactory.Top(background, 0, TABS_HEIGHT);
        background.GetComponent<Image>().color = Theme.Ink;
        BuildAllTab(background);

        var view = UIFactory.Create("Scroll", background, typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        UIFactory.Stretch(view);
        view.offsetMax = new Vector2(-ALL_WIDTH - SIDE, 0);
        view.GetComponent<Image>().color = Theme.Ink; // ловить перетягування

        var bar = UIFactory.Create("Content", view, typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = new Vector2(0, 1);
        bar.pivot     = new Vector2(0, 0.5f);
        bar.sizeDelta = Vector2.zero;
        bar.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        _tabScroll = view.GetComponent<ScrollRect>();
        _tabScroll.viewport = view;
        _tabScroll.content  = bar;
        _tabScroll.vertical = false;

        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)SIDE, 14, 0, 0);
        layout.spacing = 14;

        for (int i = 0; i < _branches.Length; i++)
        {
            int index = i;
            var tab = UIFactory.Create("Tab", bar, typeof(Image), typeof(Button), typeof(LayoutElement));
            tab.GetComponent<Button>().onClick.AddListener(() => ShowBranch(index));
            var image = tab.GetComponent<Image>();
            UIFactory.Round(image, Theme.Tab, 32, true);
            _tabs.Add(image);

            var label = UIFactory.Title(tab, 36);
            UIFactory.Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = _branches[i].GetLocalizedName();
            tab.GetComponent<LayoutElement>().preferredWidth =
                Mathf.Max(TAB_MIN_WIDTH, label.GetPreferredValues().x + TAB_PADDING);
            _tabLabels.Add(label);

            var icon = UIFactory.Create("Lock", tab, typeof(Image));
            icon.anchorMin = icon.anchorMax = Vector2.one;
            icon.anchoredPosition = new Vector2(-27, -28);
            icon.sizeDelta        = new Vector2(28, 28);
            icon.GetComponent<Image>().sprite        = Theme.Icon("lock");
            icon.GetComponent<Image>().raycastTarget = false;
            _locks.Add(icon.gameObject);
        }
    }

    // Завжди на видноті праворуч: на екран вміщаються лише кілька вкладок
    void BuildAllTab(Transform background)
    {
        var tab = UIFactory.Create("AllBranches", background, typeof(Image), typeof(Button));
        tab.anchorMin = new Vector2(1, 0);
        tab.anchorMax = Vector2.one;
        tab.offsetMin = new Vector2(-ALL_WIDTH - SIDE, 0);
        tab.offsetMax = new Vector2(-SIDE, 0);
        tab.GetComponent<Button>().onClick.AddListener(() => ShowBranch(ALL_BRANCHES));
        _allTab = tab.GetComponent<Image>();
        UIFactory.Round(_allTab, Theme.Tab, 32, true);

        _allLabel = UIFactory.Title(tab, 30);
        UIFactory.Stretch(_allLabel.rectTransform);
        _allLabel.alignment = TextAlignmentOptions.Center;
        _allLabel.text = Loc.T("all_branches").Replace(' ', '\n'); // вузька вкладка, два рядки
        UIFactory.ShrinkToFit(_allLabel, 22);
    }

    // Ціль над списком гілок: скільки бізнесів уже легендарні
    GameObject BuildLegendary()
    {
        var (count, total) = GameManager.Instance.GetLegendary();
        var card = UIFactory.Card(_list);
        UIFactory.Title(card, 38).text = Loc.T("legendary_count", count, total);
        var bar = UIFactory.Bar(card, Theme.Money, 14);
        bar.parent.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
        UIFactory.SetFill(bar, total > 0 ? (double)count / total : 0);
        var hint = UIFactory.Text(card, 30);
        hint.color = Theme.Muted;
        hint.text  = Loc.T("legendary_hint");
        return card.gameObject;
    }

    void ShowBranch(int index)
    {
        // Стан бізнесів лишається в Branch, картки створюємо заново
        foreach (var card in _cards)
        {
            card.SetActive(false); // Destroy спрацює лише в кінці кадру
            Destroy(card);
        }
        _cards.Clear();

        bool all   = index == ALL_BRANCHES;
        var branch = all ? null : _branches[index];
        if (all)
        {
            _cards.Add(BuildLegendary());
            for (int i = 0; i < _branches.Length; i++)
            {
                int chosen = i;
                _cards.Add(BranchRow.Create(_list, _branches[i], () =>
                {
                    ShowBranch(chosen);
                    ScrollToTab(chosen);
                }));
            }
        }
        else if (branch.IsOpen)
        {
            _cards.Add(ExpensesUI.Create(_list, branch));
            foreach (var business in branch.Businesses)
                _cards.Add(BusinessCard.Create(_list, branch, business).gameObject);
            _cards.Add(SchemesUI.Create(_list, branch));
        }
        else
            _cards.Add(LockedBranchCard.Create(_list, branch, () => ShowBranch(index)));
        bool open = !all && branch.IsOpen; // лише тоді на екрані є кому залучати клієнтів
        _buyModes.SetActive(open);
        _listArea.offsetMax = new Vector2(0, -TABS_HEIGHT - (open ? BuyModeBar.HEIGHT : 0));
        _elections.SetVisible(!all);
        _synergies.gameObject.SetActive(!all);
        _synergies.SetAsLastSibling();
        _list.anchoredPosition = Vector2.zero;

        _allTab.color   = all ? Theme.Sky : Theme.Tab;
        _allLabel.color = all ? Theme.Ink : Color.white;
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].color      = i == index ? Theme.Sky : Theme.Tab;
            _tabLabels[i].color = i == index ? Theme.Ink : Color.white;
            _locks[i].SetActive(!_branches[i].IsOpen);
            _locks[i].GetComponent<Image>().color = i == index ? Theme.Ink : Theme.OnInk;
        }

        // Тап і шапка мають працювати з гілкою, яку видно. Поки гілка закрита або видно
        // список усіх, лишається попередня
        if (!all && branch.IsOpen) GameManager.Instance.SetCurrentBranch(branch);
    }
}
