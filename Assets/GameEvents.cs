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
        public string business;  // businessName
        public long until;       // коли закінчиться наслідок; 0 = ніколи
        public double fine;
    }

    [Serializable]
    public class JournalEntry
    {
        public string eventId;
        public string business;
        public long at;
        public string outcome;   // ключ у GameStrings
    }

    public long lastEventAt;
    public bool hasPending;                 // гравець ще не вирішив, що робити
    public Occurrence pending = new Occurrence();
    public List<Timer> schedule     = new List<Timer>();        // подія -> коли настане
    public List<Timer> protections  = new List<Timer>();        // захист -> до коли діє, 0 = завжди
    public List<Timer> lastNegative = new List<Timer>();        // бізнес -> остання негативна подія
    public List<Occurrence> effects = new List<Occurrence>();   // наслідки, що діють зараз
    public List<JournalEntry> journal = new List<JournalEntry>(); // нові спочатку
}

// Випадкові події (GDD 11). Нічого не знає про UI: про нове повідомляє через події C#.
public class GameEvents
{
    private const long HOUR = 3600;
    private const long DAY  = 24 * HOUR;
    private const long SAFE_START            = 7 * DAY;  // перший тиждень — лише позитивні
    private const long NEGATIVE_PER_BUSINESS = 2 * DAY;  // не частіше на один бізнес
    private const long MIN_GAP               = 6 * HOUR; // щоб після перерви події не сипалися разом
    private const double FINE_INCOME_SECONDS = 30 * 60;  // штраф не менший за пів години доходу гілки
    private const int JOURNAL_SIZE = 20;

    public event Action OnPending;                            // потрібне рішення або просто показати вікно
    public event Action<EventsState.JournalEntry> OnBlocked;  // захист спрацював

    public EventsState State { get; private set; } = new EventsState();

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
        if (state != null) State = state;
        foreach (var definition in EventDefinitions.Events)
        {
            if (State.schedule.Exists(t => t.id == definition.id)) continue;
            // Першу позитивну подію гравець бачить протягом першого тижня
            long at = definition.positive
                ? now + RandomDays(1, 7)
                : now + SAFE_START + RandomDays(0, definition.maxDays - definition.minDays);
            State.schedule.Add(new EventsState.Timer { id = definition.id, at = at });
        }
    }

    // Раз на секунду. Повертає true, якщо змінилися наслідки
    public bool Tick(long now)
    {
        bool changed = State.effects.RemoveAll(e => IsExpired(e, now)) > 0;
        if (State.hasPending || now - State.lastEventAt < MIN_GAP) return changed;

        foreach (var timer in State.schedule)
        {
            if (timer.at > now) continue;
            var definition = EventDefinitions.FindEvent(timer.id);
            if (definition == null) continue;

            timer.at = now + RandomDays(definition.minDays, definition.maxDays);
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

        var (branch, business) = targets[_random.Next(targets.Count)];
        State.lastEventAt = now;

        var occurrence = new EventsState.Occurrence
        {
            eventId  = definition.id,
            branch   = branch.data.branchNameKey,
            business = business.data.businessName,
            fine     = CalculateFine(definition, branch)
        };

        if (!definition.positive)
        {
            State.lastNegative.RemoveAll(t => t.id == occurrence.business);
            State.lastNegative.Add(new EventsState.Timer { id = occurrence.business, at = now });

            if (HasProtection(definition.protection, now))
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
        PendingBranch().SpendMoney(occurrence.fine);
        AddToJournal(occurrence, now, "outcome_paid");
        State.hasPending = false;
        return true;
    }

    // Відмовитися платити або просто закрити вікно
    public void Accept(long now)
    {
        if (!State.hasPending) return;
        var occurrence = State.pending;
        State.hasPending = false;
        if (occurrence.fine > 0) AddEffect(occurrence, now);
        AddToJournal(occurrence, now, occurrence.fine > 0 ? "outcome_refused" : "outcome_happened");
    }

    Branch PendingBranch() => _synergies.FindBranch(State.pending.branch);

    // ---- Захист ----

    public bool HasProtection(string id, long now) =>
        State.protections.Exists(p => p.id == id && (p.at == 0 || p.at > now));

    public long GetProtectionUntil(string id) => State.protections.Find(p => p.id == id)?.at ?? 0;

    // Як і найм менеджера, дорожчає з кожним покращенням: ціна з GDD на суму рівнів
    // відкритих бізнесів, яким загрожує ця подія
    public double ProtectionCost(ProtectionDefinition protection)
    {
        var threat = Array.Find(EventDefinitions.Events, e => e.protection == protection.id);
        int levels = 0;
        foreach (var branch in _branches)
        {
            if (!CanHit(threat, branch)) continue;
            foreach (var business in branch.Businesses)
                if (CanHit(threat, business)) levels += business.level;
        }
        return protection.cost * Math.Max(1, levels);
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
        double upgradeCost = 1;
        foreach (var effect in State.effects)
        {
            var definition = EventDefinitions.FindEvent(effect.eventId);
            if (definition != null && definition.effect == EventEffect.UpgradeCost && !IsExpired(effect, now))
                upgradeCost *= definition.value;
        }

        foreach (var branch in _branches)
        {
            if (branch == null || branch.data == null) continue;
            foreach (var business in branch.Businesses)
            {
                business.upgradeCostFactor *= upgradeCost;
                business.stoppedUntil = 0;
                business.frozenUntil  = 0;
                foreach (var effect in State.effects)
                {
                    if (effect.business != business.data.businessName ||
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
            until    = definition.hours > 0 ? now + (long)(definition.hours * HOUR) : 0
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
            foreach (var business in branch.Businesses)
            {
                string key = business.data.businessName;
                if (!CanHit(definition, business)) continue;
                // Той самий наслідок двічі не накладаємо (нагорода діє назавжди)
                // Знижка на апгрейди спільна для всіх, тож для неї бізнес не важливий
                if (State.effects.Exists(e => e.eventId == definition.id && !IsExpired(e, now) &&
                    (e.business == key || definition.effect == EventEffect.UpgradeCost))) continue;
                if (!definition.positive && !ignoreLimits &&
                    State.lastNegative.Exists(t => t.id == key && now - t.at < NEGATIVE_PER_BUSINESS)) continue;
                targets.Add((branch, business));
            }
        }
        return targets;
    }

    double CalculateFine(EventDefinition definition, Branch branch)
    {
        if (definition.baseFine <= 0) return 0;
        double income = 0;
        foreach (var business in branch.Businesses)
            if (business.isUnlocked && business.data.cycleTime > 0)
                income += business.data.baseIncome * business.level / business.data.cycleTime;
        return Math.Round(Math.Max(definition.baseFine, income * FINE_INCOME_SECONDS) * _synergies.FineFactor);
    }

    long RandomDays(double min, double max) => (long)((min + _random.NextDouble() * (max - min)) * DAY);
}
