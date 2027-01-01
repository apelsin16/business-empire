using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Картка над бізнесами: що зараз із виборами. З'являється, коли відкритих гілок вистачає на сільську раду
public class ElectionBanner : MonoBehaviour
{
    private const float HEIGHT        = 150f;
    private const float PICTURE_WIDTH = 218f;
    private const float PICTURE_RATIO = 1024f / 520f;

    private TMP_Text _title;
    private TMP_Text _status;
    private Image _picture;
    private float _timer;

    public static ElectionBanner Create(Transform list)
    {
        var row = UIFactory.Row(list, HEIGHT);
        row.name = "Elections";
        var banner = row.gameObject.AddComponent<ElectionBanner>();
        var button = row.gameObject.AddComponent<Button>();
        button.onClick.AddListener(ElectionScreenUI.Open);

        var frame = UIFactory.Create("Art", row, typeof(Image), typeof(Mask), typeof(LayoutElement));
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, 24);
        frame.GetComponent<LayoutElement>().minWidth = PICTURE_WIDTH;
        var picture = UIFactory.Create("Picture", frame, typeof(Image));
        picture.sizeDelta = new Vector2((HEIGHT - 32) * PICTURE_RATIO, HEIGHT - 32);
        banner._picture = picture.GetComponent<Image>();
        banner._picture.raycastTarget = false;

        banner._status = UIFactory.Caption(row, "");
        banner._title  = banner._status.transform.parent.GetComponentInChildren<TMP_Text>();
        return banner;
    }

    public void SetVisible(bool visible)
    {
        var gm = GameManager.Instance;
        visible &= Elections.LevelFor(gm.OpenBranchCount) > 0;
        gameObject.SetActive(visible);
        if (visible) Refresh();
    }

    // Екран виборів відкривають звідси, а час мандата спливає сам
    void Update()
    {
        _timer += Time.unscaledDeltaTime;
        if (_timer < 0.5f) return;
        _timer = 0;
        Refresh();
    }

    void Refresh()
    {
        var gm    = GameManager.Instance;
        var state = gm.Elections.State;
        long now  = GameManager.Now;
        int level = state.hasCampaign ? state.campaign.level
            : gm.Elections.HasMandate ? state.level : Elections.LevelFor(gm.OpenBranchCount);

        bool call = false; // гравцеві є що зробити
        string status;
        if (state.hasCampaign)
        {
            call   = true;
            status = ElectionTexts.T("going", state.campaign.day, Elections.DAYS);
        }
        else if (gm.Elections.HasMandate)
        {
            bool boost = gm.Elections.BoostsLeft > 0;
            bool bank  = gm.Bank.State.hasTerm || gm.Bank.IsNewOffer(gm.Elections);
            bool council = gm.Council.State.hasSession || gm.Council.CanMeet(gm.Elections, now);
            call   = boost || council || bank;
            status = boost ? ElectionTexts.T("boost_title")
                : council ? CouncilTexts.T("waiting")
                : bank ? BankTexts.T(gm.Bank.State.hasTerm ? "title" : "offer")
                : ElectionTexts.T("mandate", Loc.Duration(state.mandateUntil - now));
        }
        else if (now < state.retryAt)
            status = ElectionTexts.T("wait", Loc.Duration(state.retryAt - now));
        else
        {
            call   = true;
            status = state.collecting && state.calledLevel == level && gm.dollars < Elections.MinFund(level)
                ? ElectionTexts.T("collecting", Loc.Dollars(Elections.MinFund(level)))
                : ElectionTexts.T("can_run");
        }

        bool deputy   = !state.hasCampaign && gm.Elections.HasMandate;
        _title.text   = ElectionTexts.T((deputy ? "deputy_" : "run_") + level);
        _status.text  = status;
        _status.color = call ? Theme.Accent : Theme.Muted;
        _picture.sprite = ElectionTexts.Picture("hall_" + level);
    }
}
