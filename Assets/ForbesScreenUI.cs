using TMPro;
using UnityEngine;

// Екран багатіїв: з чого складаються активи гравця і розкіш, на яку він витрачає долари.
// Сам рейтинг серед гравців з'явиться пізніше (GDD 7: v1.1)
public class ForbesScreenUI : MonoBehaviour
{
    private TMP_Text _total;
    private TMP_Text _branches;
    private TMP_Text _own;
    private TMP_Text _luxury;
    private TMP_Text _dollars;
    private TMP_Text _fund;
    private System.Action _refreshSale;

    // Не в Awake: малюнків багато, тож завантажуємо їх, лише коли екран уперше відкрили
    void Start()
    {
        var list = UIFactory.ScrollList(transform);
        BuildAssets(UIFactory.Card(list));

        var wallet = UIFactory.Card(list);
        _dollars = UIFactory.Pair(wallet, 38, Loc.T("lux_wallet"), true);
        _dollars.color = Theme.Positive;
        var hint = UIFactory.Text(wallet, 30);
        hint.color = Theme.Muted;
        hint.text  = Loc.T("lux_wallet_hint");

        BuildGroup(list, "lux_group_building", Luxury.Building);
        BuildGroup(list, "lux_group_vehicles", Luxury.Vehicles);
        BuildGroup(list, "lux_group_homes",    Luxury.Homes);
        _refreshSale = SaleUI.BuildCard(list);
        Refresh();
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

    void BuildAssets(Transform card)
    {
        UIFactory.Title(card, 41).text = Loc.T("assets_title");
        _total = UIFactory.Title(card, 77);
        _total.color = Theme.Positive;
        _branches = UIFactory.Pair(card, 32, Loc.T("assets_branches"));
        _own      = UIFactory.Pair(card, 32, Loc.T("own_title"));
        _luxury   = UIFactory.Pair(card, 32, Loc.T("assets_luxury"));
        _fund     = UIFactory.Pair(card, 32, Loc.T("assets_fund"));
        var note = UIFactory.Text(card, 30);
        note.color = Theme.Muted;
        note.text  = Loc.T("forbes_soon");
    }

    static void BuildGroup(Transform list, string title, LuxuryItem[] items)
    {
        UIFactory.Title(list, 41).text = Loc.T(title);
        foreach (var item in items) LuxuryCard.Create(list, item);
    }

    // Усе в доларах, як і ціни розкоші
    void Refresh()
    {
        if (_dollars == null) return; // OnEnable спрацьовує ще до Start

        var gm = GameManager.Instance;
        _total.text    = Loc.Dollars(gm.GetTotalAssets()  / OwnAccount.DOLLAR_RATE);
        _branches.text = Loc.Dollars(gm.GetBranchMoney()  / OwnAccount.DOLLAR_RATE);
        _own.text      = Loc.Dollars(gm.GetOwnMoney()     / OwnAccount.DOLLAR_RATE);
        _luxury.text   = Loc.Dollars(gm.Luxury.State.spent);
        _dollars.text  = Loc.Dollars(gm.dollars);
        _fund.text     = Loc.Dollars(gm.Sale.State.fund);
        _fund.transform.parent.gameObject.SetActive(gm.Sale.State.sales > 0);
        _refreshSale();
    }
}
