using System;
using System.Collections.Generic;

// Усе, що про події треба пам'ятати між запусками
[Serializable]
public class EventsState
{
    [Serializable]
    public class Timer { public string id; public long at; }

    [Serializable]
    public class Occurrence
    {
        public string eventId;
        public string branch;    // branchNameKey
        public string business;  // businessName; те саме, що branch, — уся гілка
        public long until;       // коли закінчиться наслідок; 0 = ніколи
        public double fine;
        public List<string> schemes = new List<string>(); // які схеми гілки викрила перевірка
        public bool bribeRefused;
    }

    [Serializable]
    public class JournalEntry
    {
        public string eventId;
        public string business;
        public long at;
        public string outcome;   // ключ у GameStrings
    }

    [Serializable]
    public class ActiveScheme { public string branch; public string id; }

    public long lastEventAt;
    public bool hasPending;                 // гравець ще не вирішив, що робити
    public Occurrence pending = new Occurrence();
    public List<Timer> schedule     = new List<Timer>();        // подія -> коли настане
    public List<Timer> protections  = new List<Timer>();        // захист -> до коли діє, 0 = завжди
    public List<Timer> lastNegative = new List<Timer>();        // бізнес -> остання негативна подія
    public List<ActiveScheme> schemes = new List<ActiveScheme>(); // увімкнені сірі схеми
    public List<Occurrence> effects = new List<Occurrence>();   // наслідки, що діють зараз
    public List<JournalEntry> journal = new List<JournalEntry>(); // нові спочатку
}

public enum BribeResult { NotPossible, Taken, Refused }

// Випадкові події (GDD 11). Нічого не знає про UI: про нове повідомляє через події C#.
public class GameEvents
{
    private const long HOUR = 3600;
    private const long DAY  = 24 * HOUR;
    private const long SAFE_START            = DAY;      // перша доба — лише позитивні
    private const long NEGATIVE_PER_BUSINESS = 2 * DAY;  // не частіше на один бізнес
    private const long MIN_GAP               = 6 * HOUR; // щоб після перерви події не сипалися разом
    private const string FIRST_EVENT         = "tv";     // коротка, тож не збиває темпу гри
    private const double FIRST_MIN_DAYS      = 20 / 1440.0; // за 20–40 хвилин після відкриття першої гілки
    private const double FIRST_MAX_DAYS      = 40 / 1440.0;
    private const double FINE_INCOME_SECONDS = 30 * 60;  // штраф не менший за пів години доходу гілки (у великої менша маржа, тож і частка менша)
    private const double REPAIR_INCOME_SECONDS = 10 * 60; // ремонт після аварії дешевший
    private const int JOURNAL_SIZE = 20;

    // Хабар дешевший за штраф, але може зробити тільки гірше
    public const double BRIBE_SHARE         = 0.4;
    public const double BRIBE_REFUSE_CHANCE = 0.25;
    private const double BRIBE_PENALTY      = 2;   // у стільки разів більші штраф і час зупинки
    private const double CAUGHT_MIN_DAYS    = 1;   // нова схема приваблює перевірку раніше
    private const double CAUGHT_MAX_DAYS    = 3;

    public event Action OnPending;                            // потрібне рішення або просто показати вікно
    public event Action<EventsState.JournalEntry> OnBlocked;  // захист спрацював

    public EventsState State { get; private set; } = new EventsState();

    // У скільки разів рідше приходять перевірки: з кумом у прокуратурі — удвічі
    public double InspectionGap { get; set; } = 1;

    // Частка від звичайного штрафу перевірки: у депутата від міської ради половина
    public double FineFactor { get; set; } = 1;

    // Поки триває виборча кампанія на екрані, нові події чекають
    public bool Hold { get; set; }

    private readonly IReadOnlyList<Branch> _branches;
    private readonly Synergies _synergies;
    private readonly Random _random = new Random();

    public GameEvents(IReadOnlyList<Branch> branches, Synergies synergies)
    {
        _branches  = branches;
        _synergies = synergies;
    }

    // Після завантаження; для нової гри state = null
    public void Init(EventsState state, long now)
    {
        bool newGame = state == null;
        if (!newGame) State = state;
        foreach (var definition in EventDefinitions.Events)
        {
            if (State.schedule.Exists(t => t.id == definition.id)) continue;
            // Першу позитивну подію гравець бачить у першу годину, інші — протягом першого тижня
            // Подія, якої не було в старому збереженні, чекає лише свій звичайний час
            long at = newGame && definition.id == FIRST_EVENT
                ? now + RandomDays(FIRST_MIN_DAYS, FIRST_MAX_DAYS)
                : definition.positive
                ? now + RandomDays(1, 7)
                : newGame
                    ? now + SAFE_START + RandomDays(0, definition.maxDays - definition.minDays)
                    : now + RandomDays(0, definition.maxDays);
            State.schedule.Add(new EventsState.Timer { id = definition.id, at = at });
        }
    }

    // Гравець обрав першу гілку або продав імперію: захист, схеми, наслідки й журнал зникають,
    // перша доба спокійна
    public void StartOver(long now, double inspectionGap)
    {
        State = new EventsState();
        InspectionGap = 1;
        Init(null, now);
        PostponeInspections(now, inspectionGap);
    }

    // Раз на секунду. Повертає true, якщо змінилися наслідки
    public bool Tick(long now)
    {
        bool changed = State.effects.RemoveAll(e => IsExpired(e, now)) > 0;
        if (Hold || State.hasPending || now - State.lastEventAt < MIN_GAP) return changed;

        foreach (var timer in State.schedule)
        {
            if (timer.at > now) continue;
            var definition = EventDefinitions.FindEvent(timer.id);
            if (definition == null) continue;

            timer.at = now + (long)(RandomDays(definition.minDays, definition.maxDays) *
                (definition.IsInspection ? InspectionGap : 1));
            if (Trigger(definition, now)) return true;
            timer.at = now + DAY; // немає підхожого бізнесу — спробувати завтра
        }
        return changed;
    }

    // Запускає подію зараз. false, якщо немає бізнесу, з яким вона може статися
    public bool Trigger(EventDefinition definition, long now, bool ignoreLimits = false)
    {
        if (State.hasPending) return false;
        var targets = FindTargets(definition, now, ignoreLimits);
        if (targets.Count == 0) return false;

        // Перевірка спершу йде туди, де є що шукати
        var dishonest = targets.FindAll(t => FindSchemes(definition, t.Item1).Count > 0);
        if (dishonest.Count > 0) targets = dishonest;

        var (branch, business) = targets[_random.Next(targets.Count)];
        var schemes = FindSchemes(definition, branch);
        State.lastEventAt = now;

        var occurrence = new EventsState.Occurrence
        {
            eventId  = definition.id,
            branch   = branch.data.branchNameKey,
            business = business.data.businessName,
            fine     = CalculateFine(definition, branch, schemes.Count),
            schemes  = schemes
        };

        if (!definition.positive)
        {
            State.lastNegative.RemoveAll(t => t.id == occurrence.business);
            State.lastNegative.Add(new EventsState.Timer { id = occurrence.business, at = now });

            if (schemes.Count == 0 && HasProtection(definition.protection, now))
            {
                OnBlocked?.Invoke(AddToJournal(occurrence, now, "outcome_blocked"));
                return true;
            }
        }

        State.pending    = occurrence;
        State.hasPending = true;
        // Без штрафу вибору немає: наслідок діє одразу, вікно лише повідомляє
        if (occurrence.fine <= 0) AddEffect(occurrence, now);
        OnPending?.Invoke();
        return true;
    }

    // ---- Рішення гравця ----

    public bool CanPayFine() =>
        State.hasPending && State.pending.fine > 0 && PendingBranch() != null &&
        PendingBranch().branchMoney >= State.pending.fine;

    public bool PayFine(long now)
    {
        if (!CanPayFine()) return false;
        var occurrence = State.pending;
        PendingBranch().PayFine(occurrence.fine);
        AddToJournal(occurrence, now, IsAccident(occurrence) ? "outcome_repaired" : "outcome_paid");
        State.hasPending = false;
        CloseSchemes(occurrence);
        return true;
    }

    public double BribeCost => Math.Round(State.pending.fine * BRIBE_SHARE);

    // Хабар пропонують лише раз
    public bool CanOfferBribe =>
        State.hasPending && !State.pending.bribeRefused &&
        EventDefinitions.FindEvent(State.pending.eventId)?.IsInspection == true;

    public bool CanPayBribe() =>
        CanOfferBribe && PendingBranch() != null && PendingBranch().branchMoney >= BribeCost;

    // Узяв — схеми працюють далі. Не взяв — гроші лишаються, але покарання подвоюється
    public BribeResult Bribe(long now)
    {
        if (!CanPayBribe()) return BribeResult.NotPossible;
        var occurrence = State.pending;
        if (_random.NextDouble() < BRIBE_REFUSE_CHANCE)
        {
            occurrence.bribeRefused = true;
            occurrence.fine *= BRIBE_PENALTY;
            return BribeResult.Refused;
        }
        PendingBranch().PayFine(BribeCost);
        AddToJournal(occurrence, now, "outcome_bribed");
        State.hasPending = false;
        return BribeResult.Taken;
    }

    // Скільки годин діятиме наслідок, якщо не заплатити
    public static double PenaltyHours(EventsState.Occurrence occurrence, EventDefinition definition) =>
        definition.hours * (occurrence.bribeRefused ? BRIBE_PENALTY : 1);

    // Відмовитися платити або просто закрити вікно
    public void Accept(long now)
    {
        if (!State.hasPending) return;
        var occurrence = State.pending;
        State.hasPending = false;
        if (occurrence.fine > 0) AddEffect(occurrence, now);
        AddToJournal(occurrence, now, occurrence.fine <= 0 ? "outcome_happened"
            : IsAccident(occurrence) ? "outcome_waited" : "outcome_refused");
        CloseSchemes(occurrence);
    }

    // Перевірка йде ні з чим, схеми працюють далі; аварію полагоджено
    public void Settle(long now)
    {
        if (!State.hasPending) return;
        State.hasPending = false;
        AddToJournal(State.pending, now, IsAccident(State.pending) ? "outcome_repaired" : "outcome_cancelled");
    }

    // Змінює проміжок між перевірками, зокрема й для вже призначених
    public void PostponeInspections(long now, double gap)
    {
        foreach (var timer in State.schedule)
            if (timer.at > now && EventDefinitions.FindEvent(timer.id)?.IsInspection == true)
                timer.at = now + (long)((timer.at - now) * gap / InspectionGap);
        InspectionGap = gap;
    }

    // Замовлений сюжет на ТБ діє на всю гілку
    public void StartStory(Branch branch, long now)
    {
        var occurrence = new EventsState.Occurrence
        {
            eventId = EventDefinitions.Story.id, branch = branch.data.branchNameKey, business = branch.data.branchNameKey
        };
        AddEffect(occurrence, now);
        AddToJournal(occurrence, now, "outcome_happened");
    }

    static bool IsAccident(EventsState.Occurrence occurrence) =>
        EventDefinitions.FindEvent(occurrence.eventId)?.accident == true;

    Branch PendingBranch() => _synergies.FindBranch(State.pending.branch);

    // ---- Сірі схеми ----

    public bool IsSchemeActive(Branch branch, Scheme scheme) =>
        State.schemes.Exists(s => s.id == scheme.id && s.branch == branch.data.branchNameKey);

    public void ToggleScheme(Branch branch, Scheme scheme, long now)
    {
        string key = branch.data.branchNameKey;
        if (State.schemes.RemoveAll(s => s.id == scheme.id && s.branch == key) > 0) return;

        State.schemes.Add(new EventsState.ActiveScheme { branch = key, id = scheme.id });
        foreach (var id in scheme.inspections)
        {
            var timer = State.schedule.Find(t => t.id == id);
            if (timer != null) timer.at = Math.Min(timer.at,
                now + (long)(RandomDays(CAUGHT_MIN_DAYS, CAUGHT_MAX_DAYS) * InspectionGap));
        }
    }

    // Увімкнені схеми гілки, які викриває ця перевірка
    List<string> FindSchemes(EventDefinition definition, Branch branch)
    {
        var found = new List<string>();
        foreach (var active in State.schemes)
            if (active.branch == branch.data.branchNameKey &&
                Array.IndexOf(Schemes.Find(active.id)?.inspections ?? Array.Empty<string>(), definition.id) >= 0)
                found.Add(active.id);
        return found;
    }

    void CloseSchemes(EventsState.Occurrence occurrence) =>
        State.schemes.RemoveAll(s => s.branch == occurrence.branch && occurrence.schemes.Contains(s.id));

    double SchemesFactor(Branch branch)
    {
        double factor = 1;
        foreach (var active in State.schemes)
            if (active.branch == branch.data.branchNameKey) factor += Schemes.Find(active.id)?.income ?? 0;
        return factor;
    }

    // ---- Захист ----

    public bool HasProtection(string id, long now) =>
        State.protections.Exists(p => p.id == id && (p.at == 0 || p.at > now));

    public long GetProtectionUntil(string id) => State.protections.Find(p => p.id == id)?.at ?? 0;

    // Як і найм менеджера, дорожчає з кожним клієнтом: ціна з GDD на число клієнтів
    // у відкритих бізнесах, яким загрожує ця подія
    public double ProtectionCost(ProtectionDefinition protection)
    {
        var threat = Array.Find(EventDefinitions.Events, e => e.protection == protection.id);
        int customers = 0;
        foreach (var branch in _branches)
        {
            if (!CanHit(threat, branch)) continue;
            foreach (var business in branch.Businesses)
                if (CanHit(threat, business)) customers += business.customers;
        }
        return protection.cost * Math.Max(1, customers);
    }

    public bool BuyProtection(ProtectionDefinition protection, Branch payer, long now)
    {
        if (payer == null || HasProtection(protection.id, now) || !payer.SpendMoney(ProtectionCost(protection))) return false;
        State.protections.RemoveAll(p => p.id == protection.id);
        State.protections.Add(new EventsState.Timer
        {
            id = protection.id,
            at = protection.days > 0 ? now + protection.days * DAY : 0
        });
        return true;
    }

    // ---- Наслідки ----

    // Викликати після Synergies.Refresh: множники накладаються на бонуси синергій
    public void ApplyEffects(long now)
    {
        double customerCost = 1;
        foreach (var effect in State.effects)
        {
            var definition = EventDefinitions.FindEvent(effect.eventId);
            if (definition != null && definition.effect == EventEffect.CustomerCost && !IsExpired(effect, now))
                customerCost *= definition.value;
        }

        foreach (var branch in _branches)
        {
            if (branch == null || branch.data == null) continue;
            double schemes = SchemesFactor(branch);
            foreach (var business in branch.Businesses)
            {
                business.incomeFactor      *= schemes;
                business.customerCostFactor *= customerCost;
                business.stoppedUntil = 0;
                business.frozenUntil  = 0;
                foreach (var effect in State.effects)
                {
                    bool wholeBranch = effect.business == effect.branch;
                    if (effect.business != business.data.businessName && !wholeBranch ||
                        effect.branch != branch.data.branchNameKey || IsExpired(effect, now)) continue;
                    var definition = EventDefinitions.FindEvent(effect.eventId);
                    switch (definition?.effect)
                    {
                        case EventEffect.Stop:       business.stoppedUntil = Math.Max(business.stoppedUntil, effect.until); break;
                        case EventEffect.FreezeCash: business.frozenUntil  = Math.Max(business.frozenUntil, effect.until);  break;
                        case EventEffect.Income:     business.incomeFactor *= definition.value; break;
                    }
                }
            }
        }
    }

    // Найближчий момент після from, коли якийсь наслідок закінчиться; limit, якщо такого немає
    public long NextExpiry(long from, long limit)
    {
        long next = limit;
        foreach (var effect in State.effects)
            if (effect.until > from && effect.until < next) next = effect.until;
        return next;
    }

    static bool IsExpired(EventsState.Occurrence effect, long now) => effect.until != 0 && effect.until <= now;

    void AddEffect(EventsState.Occurrence occurrence, long now)
    {
        var definition = EventDefinitions.FindEvent(occurrence.eventId);
        // Окремий об'єкт: pending при наступній події зміниться
        State.effects.Add(new EventsState.Occurrence
        {
            eventId  = occurrence.eventId,
            branch   = occurrence.branch,
            business = occurrence.business,
            until    = definition.hours > 0 ? now + (long)(PenaltyHours(occurrence, definition) * HOUR) : 0
        });
    }

    EventsState.JournalEntry AddToJournal(EventsState.Occurrence occurrence, long now, string outcome)
    {
        var entry = new EventsState.JournalEntry
        {
            eventId = occurrence.eventId, business = occurrence.business, at = now, outcome = outcome
        };
        State.journal.Insert(0, entry);
        if (State.journal.Count > JOURNAL_SIZE) State.journal.RemoveAt(JOURNAL_SIZE);
        return entry;
    }

    // ---- Вибір бізнесу та штраф ----

    static bool CanHit(EventDefinition definition, Branch branch) =>
        branch != null && branch.data != null && branch.IsOpen &&
        (definition.targetBranch == null || branch.data.branchNameKey == definition.targetBranch);

    static bool CanHit(EventDefinition definition, BusinessState business) =>
        business.isUnlocked &&
        (definition.targetBusiness == null || business.data.businessName == definition.targetBusiness);

    List<(Branch, BusinessState)> FindTargets(EventDefinition definition, long now, bool ignoreLimits)
    {
        var targets = new List<(Branch, BusinessState)>();
        foreach (var branch in _branches)
        {
            if (!CanHit(definition, branch)) continue;
            if (definition.needsScheme && FindSchemes(definition, branch).Count == 0) continue;
            foreach (var business in branch.Businesses)
            {
                string key = business.data.businessName;
                if (!CanHit(definition, business)) continue;
                // Той самий наслідок двічі не накладаємо (нагорода діє назавжди)
                // Знижка на апгрейди спільна для всіх, тож для неї бізнес не важливий
                if (State.effects.Exists(e => e.eventId == definition.id && !IsExpired(e, now) &&
                    (e.business == key || definition.effect == EventEffect.CustomerCost))) continue;
                if (!definition.positive && !ignoreLimits &&
                    State.lastNegative.Exists(t => t.id == key && now - t.at < NEGATIVE_PER_BUSINESS)) continue;
                targets.Add((branch, business));
            }
        }
        return targets;
    }

    // Кожна викрита схема додає ще один такий самий штраф
    double CalculateFine(EventDefinition definition, Branch branch, int schemes)
    {
        if (definition.baseFine <= 0) return 0;
        double income = 0;
        foreach (var business in branch.Businesses)
            if (business.isUnlocked) income += business.BaseIncomePerSecond;
        income *= branch.ProfitFactor;
        return definition.accident
            ? Math.Round(Math.Max(definition.baseFine, income * REPAIR_INCOME_SECONDS))
            : Math.Round(Math.Max(definition.baseFine, income * FINE_INCOME_SECONDS) * (1 + schemes) * _synergies.FineFactor * FineFactor);
    }

    long RandomDays(double min, double max) => (long)((min + _random.NextDouble() * (max - min)) * DAY);
}
