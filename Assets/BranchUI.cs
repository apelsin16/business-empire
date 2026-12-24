using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Бізнеси": вкладки гілок, картки бізнесів, синергії і кнопка заробітку
public class BranchUI : MonoBehaviour
{
    private const float TABS_HEIGHT = 105f;
    private const float TAP_HEIGHT  = 178f;
    private const float SIDE        = 27f;

    private Branch[] _branches;
    private readonly List<Image> _tabs = new List<Image>();
    private readonly List<TMP_Text> _tabLabels = new List<TMP_Text>();
    private readonly List<GameObject> _cards = new List<GameObject>();
    private RectTransform _list;
    private Transform _synergies;

    void Awake()
    {
        _branches = System.Array.FindAll(GameManager.Instance.branches, b => b != null && b.data != null);
        BuildTabs();

        var listArea = UIFactory.Create("List", transform);
        UIFactory.Stretch(listArea);
        listArea.offsetMin = new Vector2(0, TAP_HEIGHT);
        listArea.offsetMax = new Vector2(0, -TABS_HEIGHT);
        _list = UIFactory.ScrollList(listArea);
        _synergies = SynergiesUI.Create(_list);

        var tapPanel = UIFactory.Create("TapPanel", transform, typeof(Image), typeof(TapController));
        UIFactory.Bottom(tapPanel, 0, TAP_HEIGHT);

        ShowBranch(0);
    }

    void BuildTabs()
    {
        var bar = UIFactory.Create("Tabs", transform, typeof(Image), typeof(HorizontalLayoutGroup));
        UIFactory.Top(bar, 0, TABS_HEIGHT);
        bar.GetComponent<Image>().color = Theme.Ink;
        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)SIDE, (int)SIDE, 0, 0);
        layout.spacing = 14;

        for (int i = 0; i < _branches.Length; i++)
        {
            int index = i;
            var tab = UIFactory.Create("Tab", bar, typeof(Image), typeof(Button), typeof(LayoutElement));
            tab.GetComponent<LayoutElement>().flexibleWidth = 1;
            tab.GetComponent<LayoutElement>().preferredWidth = 0;
            tab.GetComponent<Button>().onClick.AddListener(() => ShowBranch(index));
            var image = tab.GetComponent<Image>();
            UIFactory.Round(image, Theme.Tab, 32, true);
            _tabs.Add(image);

            var label = UIFactory.Title(tab, 36);
            UIFactory.Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.text = _branches[i].GetLocalizedName();
            _tabLabels.Add(label);
        }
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

        var branch = _branches[index];
        foreach (var business in branch.Businesses)
            _cards.Add(BusinessCard.Create(_list, branch, business).gameObject);
        _synergies.SetAsLastSibling();
        _list.anchoredPosition = Vector2.zero;

        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].color      = i == index ? Theme.Sky : Theme.Tab;
            _tabLabels[i].color = i == index ? Theme.Ink : Color.white;
        }

        // Тап і шапка мають працювати з гілкою, яку видно
        GameManager.Instance.SetCurrentBranch(branch);
    }
}
