using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // Власний рахунок гравця: виведене з гілок після податків і куплені долари
    public double personalMoney = 0;
    public double dollars = 0;
    public int diamonds = 0;
    public int forbesRank = 999;

    // Створюються зі списку BranchList, а не зі сцени
    [NonSerialized] public Branch[] branches;
    [NonSerialized] public Branch currentBranch;

    // Бабусин спадок: перші гроші обраної гілки
    public const double INHERITANCE = 10000;

    // Скільки доларів коштує друга, третя … дванадцята гілка, хоч би яку відкривали. Підібрано розрахунком: три гілки
    // в перший день, далі нова що день-два, остання приблизно на 21-й день. Витрати, менша маржа великих гілок і податок враховані
    private static readonly double[] BranchCosts =
        { 100e3, 1.2e6, 6e6, 30e6, 150e6, 500e6, 1.2e9, 2.7e9, 5.5e9, 9e9, 13e9 };

    public double NextBranchCost => BranchCosts[Math.Max(0, Math.Min(OpenBranchCount, BranchCosts.Length) - 1)];

    public int OpenBranchCount
    {
        get
        {
            int count = 0;
            foreach (var branch in branches)
                if (branch != null && branch.IsOpen) count++;
            return count;
        }
    }

    public Synergies Synergies { get; private set; }
    public GameEvents Events { get; private set; }
    public Shop Shop { get; } = new Shop();
    public Luxury Luxury { get; } = new Luxury();
    public Finds Finds { get; } = new Finds();
    public Elections Elections { get; } = new Elections();
    public NationalBank Bank { get; } = new NationalBank();
    public Council Council { get; } = new Council();
    public EmpireSale Sale { get; } = new EmpireSale();

    // Перша премія після довгої відсутності безкоштовна (GDD 10.5)
    public bool HasFreeBonus { get; set; }

    public bool TutorialDone { get; set; }

    // Коли закінчиться місяць (unix), 0 = жодної гілки ще немає
    public long NextPayday { get; set; }
    public long MonthStart { get; set; }
    public int MonthsPassed { get; set; } // від початку гри, рік має 12
    public long SecondsToPayday => Math.Max(0, NextPayday - Now);

    // Яка частина місяця минула, 0…1. Місяць спільний для всіх гілок
    public double MonthPart => NextPayday <= MonthStart ? 0
        : Math.Max(0, Math.Min(1, (double)(Now - MonthStart) / (NextPayday - MonthStart)));

    // Остання третина: час відкладати гроші, а не розширюватися
    public bool IsMonthEnding => MonthPart >= 2 / 3.0;

    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    // Події — UI підписується і оновлюється тільки при змінах
    public event Action OnMoneyChanged;
    public event Action OnDiamondsChanged;
    public event Action OnBranchChanged;
    public event Action OnFindsChanged;

    private float _eventTimer = -5f; // даємо гравцю роздивитися після запуску
    private float _saveTimer = 0f;
    private bool _boosted; // чи враховано зараз прискорення з пакунка
    private const float AUTO_SAVE_INTERVAL = 30f;

    // GDD 5.4: офлайн-дохід накопичується максимум 4 години
    private const double MAX_OFFLINE_SECONDS  = 4 * 3600;
    private const double GOLD_OFFLINE_SECONDS = 8 * 3600; // із золотим менеджером
    private const double MIN_POPUP_SECONDS   = 60;
    private DateTime? _pausedAt;
    private OfflineIncome _offline = new OfflineIncome();
    private bool _managersMissOwner;
    private bool _monthEnding; // чи попереджали вже про кінець цього місяця
    private Payday _payday; // місяць скінчився, поки гравця не було

    void Awake()
    {
        Instance = this;
        Language.ApplySaved();
        branches = CreateBranches();

        // До Start інших скриптів, щоб UI одразу побачив завантажені дані
        Synergies = new Synergies(branches);
        Events    = new GameEvents(branches, Synergies);
        double away = SaveSystem.Load();
        Events.InspectionGap = InspectionGap;
        Events.FineFactor    = Elections.FineFactor;
        currentBranch = Array.Find(branches, b => b != null && b.IsOpen); // null у новій грі
        ReturnAfter(away);
        RefreshBonuses(Now);
    }

    Branch[] CreateBranches() => Array.ConvertAll(BranchList.Load(), data =>
    {
        var branch = new GameObject(data.name).AddComponent<Branch>();
        branch.transform.SetParent(transform);
        branch.data = data;
        return branch;
    });

    void Start()
    {
        ShowReturnPopups();

        Events.OnPending += EventPopup.Show;
        Events.OnBlocked += entry => Toast.Show(
            Loc.T("event_blocked", Loc.T("event_" + entry.eventId), Loc.T(entry.business)));
        EventPopup.Show(); // гру закрили, не вирішивши щось із подією
    }

    void Update()
    {
        _eventTimer += Time.deltaTime;
        if (_eventTimer >= 1f)
        {
            _eventTimer = 0f;
            if (Events.Tick(Now)) OnEventsChanged();
            if (_boosted && !Finds.IsBoosted(Now)) NotifyBusinessesChanged();
            if (Elections.Expire(Now))
            {
                OnMandateChanged();
                Toast.Show(ElectionTexts.T("ended"));
            }
            if (Bank.Expire(Now)) OnEventsChanged();
            SyncCouncil();
            if (EndMonth(Now) is Payday payday)
            {
                OnEventsChanged();
                Toast.Show(OfflinePopup.PaydayText(payday));
            }
            WarnMonthEnding();
            if (TutorialDone) ElectionPopup.ShowIfTime();
        }

        foreach (var branch in branches)
            if (branch != null) branch.Tick(Time.deltaTime);

        _saveTimer += Time.deltaTime;
        if (_saveTimer >= AUTO_SAVE_INTERVAL)
        {
            _saveTimer = 0f;
            SaveSystem.Save();
        }
    }

    // Мобільний: гру згорнули або повернули
    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveSystem.Save();
            _pausedAt = DateTime.UtcNow;
        }
        else if (_pausedAt.HasValue)
        {
            double seconds = (DateTime.UtcNow - _pausedAt.Value).TotalSeconds;
            _pausedAt = null;
            ReturnAfter(seconds);
            ShowReturnPopups();
        }
    }

    void ReturnAfter(double seconds)
    {
        ApplyOffline(seconds); // ще зі старим настроєм
        _payday = EndMonth(Now) ?? _payday;
        if (_payday != null) RefreshBonuses(Now);
        MissOwner(seconds);
    }

    void MissOwner(double seconds)
    {
        if (Shop.State.goldManager) return; // його менеджери не сумують
        bool needBonus = false;
        foreach (var branch in branches)
            foreach (var business in branch.Businesses)
            {
                business.MissOwner(seconds);
                needBonus |= business.NeedsBonus;
            }
        if (!needBonus || ManagerMoods.AfterAway(seconds) < ManagerMood.Sad) return;
        HasFreeBonus = true;
        _managersMissOwner = true;
    }

    void ShowReturnPopups()
    {
        if (_managersMissOwner) MoodPopup.Show();
        _managersMissOwner = false;
        ShowOfflinePopup(); // поверх листа від менеджера
    }

    void ApplyOffline(double seconds)
    {
        if (seconds <= 0) return;
        long from = Now - (long)seconds;
        seconds = Math.Min(seconds, Shop.State.goldManager ? GOLD_OFFLINE_SECONDS : MAX_OFFLINE_SECONDS);
        long to = from + (long)seconds;

        // Ділимо час на відрізки, у яких діють одні й ті самі наслідки подій
        _offline = new OfflineIncome { seconds = seconds };
        while (from < to)
        {
            long next = Bank.NextExpiry(from, Elections.NextExpiry(from, Finds.NextExpiry(from, Events.NextExpiry(from, to))));
            RefreshBonuses(from);
            foreach (var branch in branches)
                if (branch != null) _offline.Add(branch, branch.ApplyOffline(next - from));
            from = next;
        }
        RefreshBonuses(Now);
    }

    void ShowOfflinePopup()
    {
        if (_offline.total > 0 && _offline.seconds >= MIN_POPUP_SECONDS) OfflinePopup.Show(_offline, _payday);
        else if (_payday != null) Toast.Show(OfflinePopup.PaydayText(_payday));
        _offline = new OfflineIncome();
        _payday  = null;
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save(); // ПК / редактор
    }

    // ---- Багатство гравця в гривнях, долари за курсом ----

    // Рахунки відкритих гілок
    public double GetBranchMoney()
    {
        double total = 0;
        if (branches != null)
            foreach (var branch in branches)
                if (branch != null && branch.IsOpen)
                    total += branch.branchMoney;
        return total;
    }

    // Власний рахунок
    public double GetOwnMoney() => personalMoney + dollars * OwnAccount.DOLLAR_RATE;

    // Усі гроші, які ще можна витратити
    public double GetTotalMoney() => GetBranchMoney() + GetOwnMoney();

    // Для рейтингу багатіїв: гроші, усе, що витрачено на розкіш, і виручка від проданих імперій
    public double GetTotalAssets() => GetTotalMoney() + (Luxury.State.spent + Sale.State.fund) * OwnAccount.DOLLAR_RATE;

    // Легендарні бізнеси в усіх гілках і скільки бізнесів у грі всього
    public (int count, int total) GetLegendary()
    {
        int count = 0, total = 0;
        foreach (var branch in branches)
        {
            count += branch.LegendaryCount;
            total += branch.Businesses.Count;
        }
        return (count, total);
    }

    // Публічний метод для зовнішніх класів (Branch тощо)
    public void NotifyMoneyChanged() => OnMoneyChanged?.Invoke();

    // Відкрито бізнес або прийшли клієнти
    public void NotifyBusinessesChanged()
    {
        RefreshBonuses(Now);
        NotifyMoneyChanged();
    }

    void RefreshBonuses(long now)
    {
        Synergies.Refresh();
        Events.ApplyEffects(now);

        _boosted = Finds.IsBoosted(now);
        foreach (var branch in branches)
        {
            string key = branch.data.branchNameKey;
            double factor = Sale.IncomeFactor * Finds.IncomeFactor(now) * Elections.IncomeFactor(key, now) * Bank.IncomeFactor(key, now);
            double profit = branch.ProfitFactor;
            foreach (var business in branch.Businesses)
            {
                business.incomeFactor *= factor * branch.Expenses.WorkFactor; // без зарплати чи світла працюють гірше
                business.cashFactor    = factor;
                business.profitFactor  = profit;
            }
        }
    }

    // ---- Місячні витрати ----

    // null, якщо місяць ще триває. Кілька місяців без гравця рахуємо як один: дохід за них теж обмежений
    Payday EndMonth(long now)
    {
        if (OpenBranchCount == 0) return null;
        // Збереження без витрат або годинник на пристрої перевели назад
        if (NextPayday == 0 || NextPayday > now + Expenses.MONTH)
        {
            MonthStart = now;
            NextPayday = now + Expenses.MONTH;
        }
        if (now < NextPayday) return null;
        long months = (now - NextPayday) / Expenses.MONTH + 1;
        NextPayday += months * Expenses.MONTH;
        int from = MonthsPassed;
        MonthsPassed += (int)months;
        MonthStart = NextPayday - Expenses.MONTH;

        var payday = new Payday();
        foreach (var branch in branches)
        {
            if (!branch.IsOpen) continue;
            payday.paid += branch.EndMonth(from, MonthsPassed);
            if (branch.Expenses.HasDebt) payday.unpaid++;
        }
        return payday.paid > 0 || payday.unpaid > 0 ? payday : null;
    }

    void WarnMonthEnding()
    {
        bool ending = OpenBranchCount > 0 && IsMonthEnding;
        if (ending && !_monthEnding)
        {
            double due = 0;
            foreach (var branch in branches)
                if (branch.IsOpen && !branch.KeepsReserve) // великі відкладають самі
                    due += branch.Expenses.Due(MonthsPassed);
            if (due > 0) Toast.Show(Loc.T("month_ending", Loc.Money(due)));
        }
        _monthEnding = ending;
    }

    // Для меню перевірки: місяць закінчується зараз
    public void FinishMonth() => NextPayday = Now;

    public void PayDebts(Branch branch)
    {
        if (branch.PayDebts()) OnEventsChanged();
    }

    public void PayDebt(Branch branch, Expense expense)
    {
        if (branch.PayDebt(expense)) OnEventsChanged();
    }

    public void BuyPremises(Branch branch, BusinessState business)
    {
        if (branch.BuyPremises(business)) SaveSystem.Save();
    }

    // ---- Знахідки ----

    // Гравець зловив посильного. Гроші йдуть на рахунок гілки, відкритої на екрані "Бізнеси"
    public Parcel OpenParcel()
    {
        var parcel = Finds.Open(Now, currentBranch.IncomePerSecond);
        if (parcel.kind == ParcelKind.Cash) currentBranch.AddRevenue(parcel.cash);
        else NotifyBusinessesChanged(); // дохід змінився
        OnFindsChanged?.Invoke();
        SaveSystem.Save();
        return parcel;
    }

    // Гравець відкрив колекцію
    public void SeeFinds()
    {
        Finds.State.unseen = 0;
        OnFindsChanged?.Invoke();
    }

    // ---- Вибори ----

    // Відповідь на вікно «Наближаються вибори»
    public void AnswerElectionCall(bool join)
    {
        Elections.AnswerCall(Elections.LevelFor(OpenBranchCount), join, dollars, Now);
        SaveSystem.Save();
    }

    // Фонд платять доларами з власного рахунку
    public bool StartCampaign(int fund)
    {
        int level = Elections.LevelFor(OpenBranchCount);
        if (!Elections.CanRun(OpenBranchCount, Now) || dollars < Elections.Dollars(level, fund)) return false;
        dollars -= Elections.Dollars(level, fund);
        Elections.Start(level, fund, Events.State.schemes.Count > 0, Council.StartBonus);
        if (!Elections.HasMandate) Council.Close();
        NotifyMoneyChanged();
        SaveSystem.Save();
        return true;
    }

    // Наступний крок кампанії; після підрахунку голосів повертаються невитрачені гроші
    public void ContinueCampaign()
    {
        int level = Elections.State.level;
        long until = Elections.State.mandateUntil;
        dollars += Elections.Next(Now);
        if (Elections.State.level != level || Elections.State.mandateUntil != until)
        {
            SyncCouncil();
            OnMandateChanged();
        }
        else NotifyMoneyChanged();
        SaveSystem.Save();
    }

    public bool KeepPromise(int request)
    {
        double cost = Elections.PromiseCost;
        if (dollars < cost || !Elections.KeepPromise(request)) return false;
        dollars -= cost;
        NotifyMoneyChanged();
        SaveSystem.Save();
        return true;
    }

    public void BoostBranch(Branch branch)
    {
        if (!Elections.Boost(branch.data.branchNameKey)) return;
        NotifyBusinessesChanged();
        SaveSystem.Save();
    }

    // ---- Нацбанк ----

    public void TakeBank(int post)
    {
        if (!Bank.CanTake(post, Elections)) return;
        Bank.Start(post);
        SaveSystem.Save();
    }

    // Наступний крок терміну; за втриману інфляцію деякі гілки на час заробляють більше
    public void ContinueBank()
    {
        double bonus = Bank.State.bonus;
        Bank.Next(Elections, Now);
        if (Bank.State.bonus != bonus) OnEventsChanged();
        else SaveSystem.Save();
    }

    // ---- Сесії ради ----

    // Під час нової кампанії в campaign уже її рейтинг, та мандат тоді старий і нічого не зміниться
    public void SyncCouncil() => Council.Sync(Elections, Elections.State.campaign.you);

    public void MeetCouncil()
    {
        if (!Council.CanMeet(Elections, Now)) return;
        Council.Meet();
        SaveSystem.Save();
    }

    // Наступний крок сесії: відкат падає на власний рахунок, за другий викритий відкат забирають мандат
    public void ContinueCouncil()
    {
        var before = Council.State;
        bool voting = before.scene == CouncilScene.Budget, lost = before.lost;
        Council.Next();
        if (voting) dollars += CouncilDollars(before.gained);
        if (Council.State.lost && !lost)
        {
            dollars = Math.Max(0, dollars - CouncilDollars(before.earned));
            before.earned = 0;
            // Мандат міг скінчитися, поки сесія тривала
            if (Elections.HasMandate && Elections.State.mandateUntil == before.mandate) Elections.Dismiss();
            OnMandateChanged();
            return;
        }
        NotifyMoneyChanged();
        SaveSystem.Save();
    }

    public bool AnswerCouncilCase(CaseAnswer answer)
    {
        double debt = answer == CaseAnswer.Return ? CouncilDollars(Council.State.earned) : 0;
        if (dollars < debt || !Council.Answer(answer)) return false;
        dollars -= debt;
        NotifyMoneyChanged();
        SaveSystem.Save();
        return true;
    }

    public double CouncilDollars(int units) => Elections.Dollars(Council.State.level, units);

    // Мандат здобуто або він закінчився: інші перевірки, штрафи й дохід
    void OnMandateChanged()
    {
        Events.PostponeInspections(Now, InspectionGap);
        Events.FineFactor = Elections.FineFactor;
        OnEventsChanged();
    }

    // ---- Випадкові події ----

    // Зберігаємо одразу, щоб перезапуск гри не скасовував подію
    void OnEventsChanged()
    {
        RefreshBonuses(Now);
        NotifyMoneyChanged();
        SaveSystem.Save();
    }

    public bool PayEventFine()
    {
        if (!Events.PayFine(Now)) return false;
        OnEventsChanged();
        return true;
    }

    public BribeResult BribeInspector()
    {
        var result = Events.Bribe(Now);
        if (result != BribeResult.NotPossible) OnEventsChanged();
        return result;
    }

    // За діамант перевірка йде ні з чим, а аварію лагодять одразу
    public bool SettleEventForDiamond()
    {
        if (!Events.State.hasPending || !SpendDiamonds(Shop.CANCEL_COST)) return false;
        Events.Settle(Now);
        OnEventsChanged();
        return true;
    }

    public void ToggleScheme(Branch branch, Scheme scheme)
    {
        Events.ToggleScheme(branch, scheme, Now);
        OnEventsChanged();
    }

    public void AcceptEvent()
    {
        Events.Accept(Now);
        OnEventsChanged();
    }

    // Платить гілка, відкрита на екрані "Бізнеси"
    public void BuyProtection(ProtectionDefinition protection)
    {
        if (Events.BuyProtection(protection, currentBranch, Now)) OnEventsChanged();
    }

    // Для меню в редакторі: без розкладу й обмежень частоти
    public bool TriggerEvent(string id)
    {
        if (!Events.Trigger(EventDefinitions.FindEvent(id), Now, true)) return false;
        OnEventsChanged();
        return true;
    }

    // Для меню перевірки: без захисту видно вікна зі штрафом
    public void ClearProtections()
    {
        Events.State.protections.Clear();
        OnEventsChanged();
    }

    // Початок гри: гравець вкладає спадок в обрану гілку
    public void StartWith(Branch branch)
    {
        if (OpenBranchCount > 0) return;
        branch.isUnlocked  = true;
        branch.branchMoney = INHERITANCE;
        MonthStart = Now;
        NextPayday = Now + Expenses.MONTH;
        MonthsPassed = 0;
        Events.StartOver(Now, InspectionGap); // відлік подій іде від цієї миті, а не від запуску гри
        SetCurrentBranch(branch);
        NotifyBusinessesChanged();
        SaveSystem.Save();
    }

    // ---- Продаж імперії ----

    // Покупець платить стільки, скільки коштувало відкрити всі гілки. Перша дісталася даром
    public double SalePrice
    {
        get
        {
            double price = 0;
            for (int i = 0; i < OpenBranchCount - 1; i++) price += BranchCosts[i];
            return price;
        }
    }

    // Лишаються досвід, знахідки, розкіш, діаманти й покупки, решта починається з нуля.
    // Екрани ще показують старі гілки, тож після продажу їх треба побудувати заново: MainUI.Rebuild
    public bool SellEmpire()
    {
        if (!EmpireSale.CanSell(OpenBranchCount)) return false;
        Sale.Sell(OpenBranchCount, SalePrice + GetTotalMoney() / OwnAccount.DOLLAR_RATE);

        foreach (var branch in branches) branch.Reset();
        currentBranch = null;
        personalMoney = dollars = 0;
        HasFreeBonus  = false;
        NextPayday    = MonthStart = 0;
        MonthsPassed  = 0;
        Finds.State.boostUntil = 0;

        Elections.Init(null);
        Bank.Init(null);
        Council.Init(null);
        Events.StartOver(Now, InspectionGap);
        Events.FineFactor = Elections.FineFactor;
        RefreshBonuses(Now);
        SaveSystem.Save();
        return true;
    }

    // ---- Менеджери ----

    public double GetBonusCost(BusinessState business) => HasFreeBonus ? 0 : business.BonusCost;

    public void GiveBonus(Branch branch, BusinessState business)
    {
        if (!branch.GiveBonus(business, GetBonusCost(business))) return;
        HasFreeBonus = false;
        NotifyMoneyChanged(); // решта премій уже платні
        SaveSystem.Save();
    }

    // Для меню перевірки: ніби гравця не було стільки днів
    public void PretendAway(double days)
    {
        MissOwner(days * 24 * 3600);
        NotifyMoneyChanged();
        ShowReturnPopups();
    }

    // Для меню перевірки: ніби гру було закрито стільки годин, з доходом і вікном
    public void PretendClosed(double hours)
    {
        ReturnAfter(hours * 3600);
        ShowReturnPopups();
    }

    // Для меню перевірки: усі покупки зникають, діаманти лишаються
    public void ForgetPurchases()
    {
        Shop.Init(null);
        Events.PostponeInspections(Now, InspectionGap);
        NotifyMoneyChanged();
        SaveSystem.Save();
    }

    // ---- Власний рахунок і нові гілки ----

    public void Withdraw(Branch branch, double amount)
    {
        if (amount <= 0 || !branch.SpendMoney(amount)) return;
        AddMoney(OwnAccount.GetReceived(amount));
        SaveSystem.Save();
    }

    // Обмінює всі гривні власного рахунку
    public void BuyDollars()
    {
        if (personalMoney <= 0) return;
        dollars += personalMoney / OwnAccount.DOLLAR_RATE;
        personalMoney = 0;
        OnMoneyChanged?.Invoke();
        SaveSystem.Save();
    }

    public bool OpenBranch(Branch branch)
    {
        double cost = NextBranchCost;
        if (branch.IsOpen || dollars < cost) return false;
        dollars -= cost;
        branch.isUnlocked = true;
        NotifyBusinessesChanged();
        SaveSystem.Save(); // гроші вже списано, тож зберігаємо одразу
        return true;
    }

    public bool BuyLuxury(LuxuryItem item)
    {
        if (Luxury.IsComplete(item) || dollars < Luxury.NextCost(item)) return false;
        dollars -= Luxury.NextCost(item);
        Luxury.Own(item);
        NotifyMoneyChanged();
        SaveSystem.Save();
        return true;
    }

    // Для меню перевірки: перевірити розкіш, не накопичуючи на неї
    public void AddDollars(double amount)
    {
        dollars += amount;
        NotifyMoneyChanged();
    }

    public void FinishTutorial()
    {
        TutorialDone = true;
        SaveSystem.Save();
    }

    public void SetCurrentBranch(Branch branch)
    {
        currentBranch = branch;
        OnBranchChanged?.Invoke();
        OnMoneyChanged?.Invoke(); // каса нової гілки
    }

    public void AddMoney(double amount)
    {
        personalMoney += amount;
        OnMoneyChanged?.Invoke();
    }

    public bool SpendMoney(double amount)
    {
        if (personalMoney >= amount)
        {
            personalMoney -= amount;
            OnMoneyChanged?.Invoke();
            return true;
        }
        return false;
    }

    // ---- Магазин ----

    double InspectionGap => (Shop.State.kum ? Shop.KUM_INSPECTION_GAP : 1) * Elections.InspectionGap;

    // Товар оплачено
    public void Deliver(ShopItem item)
    {
        if (item.diamonds > 0) AddDiamonds(item.diamonds);
        else if (!Shop.Owns(item))
        {
            Shop.Own(item);
            if (item == Shop.Kum) Events.PostponeInspections(Now, InspectionGap);
            if (item == Shop.GoldManager) CheerManagers();
        }
        NotifyMoneyChanged(); // картки бізнесів показують нові прикраси
        SaveSystem.Save();
    }

    void CheerManagers()
    {
        foreach (var branch in branches)
            foreach (var business in branch.Businesses) business.mood = ManagerMood.Happy;
        HasFreeBonus = false; // премії більше не потрібні
    }

    public void UseSet(ShopItem set)
    {
        Shop.UseSet(set);
        NotifyMoneyChanged();
        SaveSystem.Save();
    }

    public void RenameSign(BusinessState business, string name)
    {
        name = BusinessNames.Clean(name);
        if (!Shop.State.ownSigns || name.Length == 0) return;
        business.signName = name;
        NotifyMoneyChanged();
        SaveSystem.Save();
    }

    public void RewardVideo()
    {
        if (Shop.VideosLeft <= 0) return;
        Shop.CountVideo();
        AddDiamonds(Shop.VIDEO_REWARD);
        SaveSystem.Save();
    }

    public bool DoubleOffline(OfflineIncome income)
    {
        if (!SpendDiamonds(Shop.DOUBLE_COST)) return false;
        income.PayAgain();
        SaveSystem.Save();
        return true;
    }

    // Сюжет на ТБ про гілку, відкриту на екрані "Бізнеси"
    public bool OrderStory()
    {
        if (!Shop.StoryAvailable || !SpendDiamonds(Shop.STORY_COST)) return false;
        Shop.CountStory();
        Events.StartStory(currentBranch, Now);
        OnEventsChanged();
        return true;
    }

    public void AddDiamonds(int amount)
    {
        diamonds += amount;
        OnDiamondsChanged?.Invoke();
    }

    public bool SpendDiamonds(int amount)
    {
        if (diamonds >= amount)
        {
            diamonds -= amount;
            OnDiamondsChanged?.Invoke();
            return true;
        }
        return false;
    }
}
