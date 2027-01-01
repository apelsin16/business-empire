using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Картка бізнесу: лише показує BusinessState і передає натискання в гілку
public class BusinessCard : MonoBehaviour
{
    // Імена елементів, за якими їх шукає навчання
    public const string COLLECT = "Collect";
    public const string CUSTOMERS = "CustomersBlock";
    public const string ATTRACT   = "Attract";
    public const string HURRY   = "Hurry";

    private const double HURRY_SECONDS = 1; // на скільки ближчим до прибутку робить бізнес один тап

    private const float TEXT_HEIGHT   = 508f; // усе під малюнком
    private const float PREMISES_HEIGHT = 118f; // рядок про приміщення, з'являється після першої цілі
    private const float LOCKED_HEIGHT = 200f;
    public  const float RADIUS        = 40f;
    private const float SIDE          = 32f;
    private const float UNLOCK_WIDTH  = 290f;
    private const float BUTTONS       = 2f;
    private const float RING_SIZE     = 168f;
    private const float RING_SPACE    = SIDE + RING_SIZE + 24f; // лівий край усього, що праворуч від кільця
    private const float SECONDS_WIDTH = 92f;

    private Branch _branch;
    private BusinessState _state;
    private double _shownCash = -1;
    private long _shownMinute;
    private int _shownSeconds = -1;
    private int _taps;

    // Відкритий бізнес
    private GameObject _open;
    private BusinessArt _art;
    private CustomerRing _ring;
    private TMP_Text _target;
    private RectTransform _cashFill;
    private TMP_Text _cash;
    private RectTransform _cycleFill;
    private TMP_Text _seconds;
    private TMP_Text _note;
    private GameButton _collect;
    private GameButton _attract;
    private GameButton _expand;
    private GameButton _premises;
    private TMP_Text _owned;
    private GameObject _dark;

    // Закритий бізнес
    private GameObject _locked;
    private TMP_Text _requirement;
    private GameButton _unlock;

    public static BusinessCard Create(Transform list, Branch branch, BusinessState state)
    {
        var rect = UIFactory.Create("BusinessCard", list, typeof(Image), typeof(LayoutElement));
        var card = rect.gameObject.AddComponent<BusinessCard>();
        card._branch = branch;
        card._state  = state;
        card._open   = card.BuildOpen();
        card._locked = card.BuildLocked();
        card.Refresh();
        return card;
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    void Update()
    {
        if (_state.isUnlocked) RefreshCycle();

        // Каса росте без подій про гроші, тому стежимо за нею тут
        if (_state.cashRegister != _shownCash) RefreshCash();

        // Поки діє наслідок події, показуємо, скільки лишилося
        if ((_state.IsStopped || _state.IsCashFrozen) && GameManager.Now / 60 != _shownMinute) Refresh();
    }

    // ---- Побудова ----

    GameObject BuildOpen()
    {
        var root = UIFactory.Create("Open", transform);
        UIFactory.Stretch(root);

        // Тап по малюнку дає бізнесу наганяя
        _art = BuildArt(root);
        _art.name = HURRY;
        BuildDark();
        var tap = _art.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(Hurry);

        var title = UIFactory.Title(root, 41);
        UIFactory.Top(title.rectTransform, BusinessArt.Height + 22, 52, SIDE, SIDE);
        UIFactory.ShrinkToFit(title, 28);
        title.text = Loc.T(_state.data.businessName);

        BuildCashBar(root);
        BuildCycleBar(root);
        BuildCustomers(root);

        _collect = UIFactory.Button(root, () => _branch.Collect(_state));
        _collect.name = COLLECT;
        _collect.SetStyle(Theme.Earn);
        _collect.SetFont(Theme.Bold, 36);
        PlaceButton(_collect, 0);
        _expand = UIFactory.Button(root, () => _branch.ExpandTill(_state));
        PlaceButton(_expand, 1);
        BuildPremises(root);
        return root.gameObject;
    }

    // Кільце з клієнтами, праворуч від нього наступна ціль і кнопка, що до неї веде
    void BuildCustomers(Transform root)
    {
        var block = UIFactory.Create(CUSTOMERS, root);
        UIFactory.Top(block, BusinessArt.Height + 184, 178);

        _ring = CustomerRing.Create(block, RING_SIZE);
        var ring = (RectTransform)_ring.transform;
        ring.anchorMin = ring.anchorMax = new Vector2(0, 1);
        ring.anchoredPosition = new Vector2(SIDE + RING_SIZE / 2, -6 - RING_SIZE / 2);

        BuildTarget(block);

        _attract = UIFactory.Button(block, Attract);
        _attract.name = ATTRACT;
        _attract.SetFont(Theme.Bold, 36);
        UIFactory.Top((RectTransform)_attract.transform, 56, 118, RING_SPACE, SIDE);
    }

    // Викуп приміщення, а після нього напис на тому самому місці
    void BuildPremises(Transform root)
    {
        float top = BusinessArt.Height + TEXT_HEIGHT - 18;
        _premises = UIFactory.Button(root, () => GameManager.Instance.BuyPremises(_branch, _state));
        _premises.SetFont(Theme.Regular, 30);
        UIFactory.Top((RectTransform)_premises.transform, top, 102, SIDE, SIDE);

        _owned = UIFactory.Title(root, 32);
        UIFactory.Top(_owned.rectTransform, top, 102, SIDE, SIDE);
        _owned.alignment = TextAlignmentOptions.Center;
        _owned.color     = Theme.Positive;
        _owned.text      = Loc.T("premises_owned");
        UIFactory.ShrinkToFit(_owned, 22);
    }

    // За електрику не сплачено: малюнок темніє
    void BuildDark()
    {
        var dark = UIFactory.Create("Dark", _art.transform, typeof(Image));
        UIFactory.Stretch(dark);
        var image = dark.GetComponent<Image>();
        image.color         = new Color(0.03f, 0.05f, 0.14f, 0.6f);
        image.raycastTarget = false;
        _dark = dark.gameObject;
    }

    // Рядок із наступною ціллю; натискання показує всі
    void BuildTarget(Transform block)
    {
        var row = UIFactory.Create("Target", block, typeof(Image), typeof(Button));
        UIFactory.Top(row, 0, 52, RING_SPACE, SIDE);
        row.GetComponent<Image>().color = Color.clear;
        row.GetComponent<Button>().onClick.AddListener(() => ImprovementsPopup.Show(_state));

        _target = UIFactory.Text(row, 32);
        UIFactory.Stretch(_target.rectTransform);
        _target.rectTransform.offsetMax = new Vector2(-48, 0);
        UIFactory.ShrinkToFit(_target, 22);

        var arrow = UIFactory.Create("Arrow", row, typeof(Image));
        arrow.anchorMin = arrow.anchorMax = arrow.pivot = new Vector2(1, 0.5f);
        arrow.sizeDelta = new Vector2(32, 32);
        var image = arrow.GetComponent<Image>();
        image.sprite         = Theme.Icon("arrow");
        image.color          = Theme.Muted;
        image.preserveAspect = true;
        image.raycastTarget  = false;
    }

    void Hurry()
    {
        if (_state.IsStopped) return; // підганяти нікого, причину видно на картці

        string message = Loc.T("cash_full");
        if (_state.CanHurry)
        {
            double earned = _state.Hurry(HURRY_SECONDS);
            message = "+" + (earned > 0 ? Loc.Money(earned) : Loc.T("seconds_left", HURRY_SECONDS));
        }

        // Кожен наступний напис трохи збоку, щоб швидкі тапи не зливалися.
        // Не всередині малюнка: там напис обрізала б маска
        float x = (_taps++ * 197) % 500 - 250;
        FlyingText.Show(_open.transform, message, new Vector2(x, -BusinessArt.Height * 0.6f));
    }

    void Attract()
    {
        int before = _state.TargetsReached;
        if (!_branch.AttractCustomers(_state, BuyMode.Count(_state, _branch.branchMoney))) return;
        int reached = _state.TargetsReached;
        if (reached == before) return;

        double factor = 1; // за один дотик буває й кілька цілей
        for (int i = before; i < reached; i++) factor *= BusinessState.TargetFactors[i];
        _ring.Pulse();
        var (legendary, total) = GameManager.Instance.GetLegendary();
        string text = _state.IsLegendary
            ? Loc.T("legendary_count", legendary, total)
            : $"{Loc.Customers(_state.data.targets[reached - 1])}: {Improvements.Name(_state, reached - 1)}";
        TargetBanner.Show(_open.transform, Loc.T("target_reached", factor), text, -BusinessArt.Height / 2);
    }

    // Малюнок заповнює верх картки; зайве по краях обрізає маска
    public static BusinessArt BuildArt(Transform card)
    {
        var frame = UIFactory.Create("Art", card, typeof(Image), typeof(Mask));
        UIFactory.Top(frame, 0, BusinessArt.Height);
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, RADIUS, true);
        return BusinessArt.Create(frame);
    }

    // Квадратний малюнок для рядка списку: середина великого малюнка
    public static Image BuildThumbnail(Transform row, BusinessData business, float size)
    {
        var frame = UIFactory.Create("Art", row, typeof(Image), typeof(Mask), typeof(LayoutElement));
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, 24);
        var layout = frame.GetComponent<LayoutElement>();
        layout.minWidth = layout.preferredWidth = size;
        return BusinessArt.Fill(frame, business);
    }

    void BuildCashBar(Transform root)
    {
        var bar = UIFactory.Create("Cash", root);
        UIFactory.Top(bar, BusinessArt.Height + 84, 55, SIDE, SIDE);

        _cashFill = UIFactory.Bar(bar, Theme.Money, 27);
        UIFactory.Stretch((RectTransform)_cashFill.parent);

        _cash = UIFactory.Text(bar, 30);
        UIFactory.Stretch(_cash.rectTransform);
        _cash.rectTransform.offsetMin = new Vector2(27, 0);
        _cash.textWrappingMode = TextWrappingModes.NoWrap;

        _note = UIFactory.Text(bar, 30);
        UIFactory.Stretch(_note.rectTransform);
        _note.rectTransform.anchorMin = new Vector2(0.42f, 0);
        _note.rectTransform.offsetMax = new Vector2(-27, 0);
        _note.alignment = TextAlignmentOptions.MidlineRight;
        UIFactory.ShrinkToFit(_note, 20);
    }

    // Тонка смужка під касою: наповнюється, поки бізнес заробляє наступні гроші
    void BuildCycleBar(Transform root)
    {
        var row = UIFactory.Create("Cycle", root);
        UIFactory.Top(row, BusinessArt.Height + 144, 36, SIDE, SIDE);

        _cycleFill = UIFactory.Bar(row, Theme.Accent, 8);
        var track = (RectTransform)_cycleFill.parent;
        UIFactory.Stretch(track);
        track.offsetMin = new Vector2(0, 10);
        track.offsetMax = new Vector2(-SECONDS_WIDTH, -10);

        _seconds = UIFactory.Text(row, 28);
        UIFactory.Stretch(_seconds.rectTransform);
        _seconds.alignment = TextAlignmentOptions.MidlineRight;
        _seconds.color     = Theme.Muted;
    }

    // Дві однакові кнопки в ряд унизу картки
    static void PlaceButton(GameButton button, int index)
    {
        const float gap = 16f;
        const float shift = (SIDE * 2 - gap) / BUTTONS; // вирівнює ширину: краї ширші за проміжки
        var rect = (RectTransform)button.transform;
        UIFactory.Top(rect, BusinessArt.Height + 378, 102);
        rect.anchorMin = new Vector2(index / BUTTONS, 1);
        rect.anchorMax = new Vector2((index + 1) / BUTTONS, 1);
        rect.offsetMin = new Vector2(SIDE - shift * index, rect.offsetMin.y);
        rect.offsetMax = new Vector2(shift * (BUTTONS - index - 1) - SIDE, rect.offsetMax.y);
    }

    GameObject BuildLocked()
    {
        var root = UIFactory.Create("Locked", transform, typeof(HorizontalLayoutGroup));
        UIFactory.Stretch(root);
        var layout = root.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)SIDE, (int)SIDE, 32, 32);
        layout.spacing = 28;
        layout.childForceExpandWidth = false;

        BuildThumbnail(root, _state.data, LOCKED_HEIGHT - 64).color = new Color(1, 1, 1, 0.55f);

        var texts = UIFactory.Create("Texts", root, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        texts.GetComponent<LayoutElement>().preferredWidth = 0;
        texts.GetComponent<LayoutElement>().flexibleWidth  = 1;
        var textLayout = texts.GetComponent<VerticalLayoutGroup>();
        textLayout.childAlignment         = TextAnchor.MiddleLeft;
        textLayout.childForceExpandHeight = false;
        var title = UIFactory.Title(texts, 41, 0, 50);
        UIFactory.ShrinkToFit(title, 24);
        title.text   = Loc.T(_state.data.businessName);
        _requirement = UIFactory.Text(texts, 32);

        _unlock = UIFactory.Button(root, () => _branch.Unlock(_state), UNLOCK_WIDTH);
        return root.gameObject;
    }

    // ---- Відображення ----

    void Refresh()
    {
        bool open = _state.isUnlocked;
        _open.SetActive(open);
        _locked.SetActive(!open);
        GetComponent<LayoutElement>().preferredHeight = !open ? LOCKED_HEIGHT
            : BusinessArt.Height + TEXT_HEIGHT + (ShowsPremises ? PREMISES_HEIGHT : 0);
        UIFactory.Round(GetComponent<Image>(), open ? Theme.Card : Theme.Locked, RADIUS);

        if (open) RefreshOpen();
        else RefreshLocked();
    }

    void RefreshOpen()
    {
        UIFactory.SetLabel(_collect, Loc.T(_state.hasManager ? "manager" : "collect"));
        RefreshCustomers();
        UIFactory.SetLabel(_expand, $"{Loc.T("till_expand")}\n{Loc.Money(_state.TillCost)}");
        _expand.interactable = _branch.branchMoney >= _state.TillCost;

        _art.Show(_state);
        _dark.SetActive(_branch.Expenses.State.debt[(int)Expense.Power] > 0);
        _dark.transform.SetAsLastSibling(); // нові прикраси теж у темряві
        RefreshPremises();

        RefreshCash();
    }

    // Поки бізнес малий, викуп лише збивав би з пантелику
    bool ShowsPremises => _state.ownsPremises || _state.TargetsReached > 0;

    void RefreshPremises()
    {
        _owned.gameObject.SetActive(_state.ownsPremises);
        _premises.gameObject.SetActive(ShowsPremises && !_state.ownsPremises);
        if (!_premises.gameObject.activeSelf) return;
        double cost = _state.PremisesCost;
        UIFactory.SetLabel(_premises, $"<b>{Loc.T("premises_buy", Loc.Money(cost))}</b>\n<size=85%>"
            + Loc.T("premises_payback", Loc.Money(_state.MonthlyRent), Loc.Months(_state.PremisesPayback)) + "</size>");
        _premises.interactable = _branch.branchMoney >= cost;
    }

    void RefreshCustomers()
    {
        _ring.Show(_state.customers, _state.TargetProgress);
        if (_state.IsLegendary)
        {
            _target.text  = Loc.T("legendary");
            _target.color = Theme.Positive;
            UIFactory.SetLabel(_attract, Loc.T("customers_all"));
            _attract.interactable = false;
            return;
        }

        int reached = _state.TargetsReached;
        _target.text = Loc.T("target_next", Loc.Customers(_state.data.targets[reached] - _state.customers),
            BusinessState.TargetFactors[reached]);

        int count   = BuyMode.Count(_state, _branch.branchMoney);
        double cost = _state.CustomersCost(count);
        UIFactory.SetLabel(_attract, $"+{Loc.Customers(count)}\n{Loc.Money(cost)}");
        _attract.interactable = _branch.branchMoney >= cost;
    }

    void RefreshCash()
    {
        _shownCash = _state.cashRegister;
        double max = _state.CashMax;
        _cash.text = $"{HeaderUI.FormatMoney(_state.cashRegister)} / {Loc.Money(max)}";
        UIFactory.SetFill(_cashFill, max > 0 ? _state.cashRegister / max : 0);
        _collect.interactable = !_state.hasManager && _state.cashRegister > 0 && !_state.IsCashFrozen;
        _note.text = Note();
    }

    void RefreshCycle()
    {
        double left = _state.SecondsToIncome;
        UIFactory.SetFill(_cycleFill, left > 0 ? 1 - left / _state.data.cycleTime : 0);

        int seconds = (int)System.Math.Ceiling(left);
        if (seconds == _shownSeconds) return;
        _shownSeconds = seconds;
        _seconds.text = seconds > 0 ? Loc.T("seconds_left", seconds) : "";
    }

    string Note()
    {
        long now = GameManager.Now;
        _shownMinute = now / 60;
        if (_state.IsStopped)    return Loc.T("status_stopped", Loc.Duration(_state.stoppedUntil - now));
        if (_state.IsCashFrozen) return Loc.T("status_frozen", Loc.Duration(_state.frozenUntil - now));
        if (_state.IsCashFull)   return Loc.T("cash_full");
        if (_state.NeedsBonus)   return Loc.T(ManagerMoods.Key(_state.mood) + "_note");
        return Loc.T("income_per_cycle", HeaderUI.FormatMoney(_state.IncomePerCycle), _state.data.cycleTime);
    }

    void RefreshLocked()
    {
        var blocking = _branch.GetBlockingBusiness(_state);
        _requirement.gameObject.SetActive(blocking != null);
        if (blocking != null)
            _requirement.text = Loc.T("unlock_requirement",
                Loc.T(blocking.data.businessName), Loc.Customers(blocking.OpensNextAt));

        _unlock.gameObject.SetActive(blocking == null);
        _unlock.interactable = _branch.branchMoney >= _state.data.unlockCost;
        UIFactory.SetLabel(_unlock, $"{Loc.T("unlock")}\n{Loc.Money(_state.data.unlockCost)}");
    }
}
