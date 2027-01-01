using System;
using System.Collections.Generic;

// Робота депутата за один мандат: до трьох сесій, зберігається після кожного кроку
[Serializable]
public class CouncilState
{
    public long mandate;      // до якого часу діє мандат, за який це все; так видно, що мандат уже інший
    public int level;         // яка рада, як в Elections
    public int held;          // скільки сесій уже скінчилося
    public bool hasSession;
    public CouncilScene scene;
    public int start, rating; // рейтинг на початку мандата й зараз
    public int earned;        // відкати, які лишилися в гравця, в одиницях виборчого фонду
    public double trace;      // сліди: шанс у відсотках, що відкат викриють
    public int cases;         // скільки разів викривали
    public bool lost;         // мандат забрали
    public int carry;         // залишок резерву, який перейшов на цю сесію
    public List<int> areas  = new List<int>(); // CouncilArea -> стан від 0 до 100
    public List<int> events = new List<int>(); // подія кожної сесії
    public List<int> built  = new List<int>(); // проєкти, які ухвалили, і частка відкату в кожному
    public List<int> shares = new List<int>();

    // Поточна сесія
    public List<int> offer  = new List<int>(); // три проєкти на вибір
    public List<int> plan   = new List<int>(); // CouncilArea -> відсоток бюджету, решта йде в резерв
    public List<int> wishes = new List<int>(); // чого просять дві фракції: сфера й найменший відсоток, парами
    public int project;
    public int share;

    // Що показати після голосування, події та відповіді
    public bool passed;
    public int votes;
    public int change;        // як останній крок змінив рейтинг
    public int gained;        // скільки щойно впало на рахунок
    public List<int> before = new List<int>();
    public bool struck;       // подія таки сталася
    public int reserve, missing;
    public bool caught;
    public CaseAnswer answer;
    public bool believed;
}

public enum CouncilScene { Agenda, Projects, Share, Budget, Vote, Event, Later, Case, CaseEnd, End }
public enum CouncilArea { Roads, Schools, Hospitals }
public enum CaseAnswer { Return, Deny, Blame }
public enum VoteReason { Own, Nothing, Paid, Envelope, Wish, Popular }

// Подія, яку оплачують із резерву
public class CouncilEvent
{
    public readonly string picture;
    public readonly CouncilArea area; // що постраждає, якщо резерву забракне
    public readonly double chance;
    public readonly int cost;

    public CouncilEvent(string picture, CouncilArea area, double chance, int cost)
    {
        this.picture = picture;
        this.area    = area;
        this.chance  = chance;
        this.cost    = cost;
    }
}

public struct FactionVote
{
    public int seats;
    public bool yes;
    public VoteReason reason;
    public CouncilArea area; // чого просять, коли reason == Wish
    public int percent;
}

// Сесії ради: раз на день мандата депутат вносить проєкт, вирішує, скільки з нього піде «на депутатів»,
// і ділить бюджет так, щоб за нього проголосували. Рейтинг переходить у наступні вибори.
// Нічого не знає про UI та рахунки гравця
public class Council
{
    public const int SESSIONS    = 3; // рівномірно за мандат
    public const int AREAS       = 3;
    public const int STEP        = 5;   // крок повзунків, %
    public const int PROJECT     = 300; // ціна проєкту в одиницях виборчого фонду
    public const int GOOD        = 60;
    public const int POOR        = 40;
    public const int FALLBACK    = 25;  // бюджет не ухвалили: по стільки на кожну сферу
    public const int RETURN_LOSS = 4;
    public const int DENY_LOSS   = 14;
    public const int BLAME_LOSS  = 8;
    public const double DENY_CHANCE = 0.45;

    public static readonly int[] Shares = { 0, 10, 30 }; // відсоток проєкту «на депутатів»

    private const long GAP = Elections.MANDATE_DAYS * 24 * 3600 / SESSIONS; // між сесіями
    private const int  BUDGET       = 100;
    private const int  START_MIN    = 51;
    private const int  START_MAX    = 60;
    private const int  KEEP         = 30;  // стільки бюджету утримують сферу в тому ж стані
    private const double MOVE       = 0.7;
    private const int  AWFUL        = 25;
    private const int  OPENING      = 4;   // стрічку перерізано
    private const int  REJECTED     = 5;
    private const int  POPULAR      = 65;  // такому рейтингові самовисуванці не суперечать
    private const int  MAX_CARRY    = 20;
    private const int  SHORT_STEP   = 3;   // кожні 3% нестачі забирають 1% рейтингу
    private const int  SHORT_DAMAGE = 8;
    private const int  DENY_BELIEVED = 2;
    private const int  LOST_FINE    = 20;
    private const int  MAX_TRACE    = 90;
    private const int  LOST_START   = -99;

    // Для кожної частки з Shares: наскільки проєкт поліпшує сферу, що потім буде з рейтингом і сферою, які лишає сліди
    private static readonly int[] Fix   = { 15, 10, 4 };
    private static readonly int[] Later = { 3, -2, -9 };
    private static readonly int[] Wear  = { 0, 4, 9 };
    private static readonly int[] Trace = { 0, 8, 25 };

    private static readonly int[] StartAreas = { 32, 45, 58 };

    // Місця: ваша фракція, «Золоте корито», «Хата скраю», самовисуванці. Без «Корита» потрібні обидві інші
    private static readonly int[][] Seats =
    {
        new[] { 7, 7, 4, 4 }, new[] { 13, 13, 8, 8 }, new[] { 26, 26, 16, 16 }, new[] { 140, 140, 85, 85 }
    };
    private static readonly double[] Heat = { 1, 1.15, 1.3, 1.5 }; // що вища рада, то помітніший відкат

    // Тексти подій і проєктів лежать у Resources/Council у тому самому порядку
    public static readonly CouncilEvent[] Events =
    {
        new CouncilEvent("snow",   CouncilArea.Roads,     0.75, 20),
        new CouncilEvent("boiler", CouncilArea.Schools,   0.7,  20),
        new CouncilEvent("flood",  CouncilArea.Roads,     0.7,  25),
        new CouncilEvent("flu",    CouncilArea.Hospitals, 0.75, 15),
        new CouncilEvent("storm",  CouncilArea.Hospitals, 0.65, 20),
        new CouncilEvent("pipe",   CouncilArea.Roads,     0.7,  20)
    };
    // По три проєкти на сферу для села й міста, далі стільки ж для області й країни
    private const int PER_AREA = 3;
    public const int PROJECTS = 2 * AREAS * PER_AREA;

    public CouncilState State { get; private set; } = new CouncilState();

    private readonly Random _random;

    public Council(int? seed = null) => _random = seed.HasValue ? new Random(seed.Value) : new Random();

    public void Init(CouncilState state) => State = state ?? new CouncilState();

    private CouncilState S => State;

    // ---- Мандат і дні ----

    // Новий мандат починає роботу з чистого аркуша. votes: з яким результатом обрали
    public void Sync(Elections elections, int votes)
    {
        if (!elections.HasMandate || S.mandate == elections.State.mandateUntil) return;
        int rating = Math.Max(START_MIN, Math.Min(START_MAX, votes));
        State = new CouncilState
        {
            mandate = elections.State.mandateUntil,
            level   = elections.State.level,
            start   = rating,
            rating  = rating,
            areas   = Shuffle(new List<int>(StartAreas)),
            events  = Shuffle(Range(Events.Length)).GetRange(0, SESSIONS)
        };
    }

    // Коли можна відкрити наступну сесію: раз на 8 годин, пропущені не згорають
    public long NextAt => S.mandate - (SESSIONS - S.held) * GAP;

    public bool HasMoreSessions(Elections elections) =>
        elections.HasMandate && S.mandate == elections.State.mandateUntil && S.held < SESSIONS;

    public bool CanMeet(Elections elections, long now) => !S.hasSession && HasMoreSessions(elections) && now >= NextAt;

    public int Number => S.scene == CouncilScene.End ? SESSIONS : S.held + 1;

    public void Meet()
    {
        S.hasSession = true;
        S.scene   = CouncilScene.Agenda;
        S.offer   = new List<int>();
        int first = S.level > 2 ? AREAS * PER_AREA : 0;
        for (int area = 0; area < AREAS; area++)
        {
            var left = Range(PER_AREA).ConvertAll(i => first + area * PER_AREA + i).FindAll(i => !S.built.Contains(i));
            S.offer.Add(left[_random.Next(left.Count)]);
        }
        var asked = Shuffle(Range(AREAS));
        S.wishes = new List<int> { asked[0], _random.Next(2) == 0 ? 30 : 35, asked[1], 30 };
        S.plan   = new List<int> { 25, 25, 25 };
        S.project = S.offer[0];
        S.share   = 0;
        S.caught  = false;
    }

    // Наступна кампанія почалася: недороблена сесія минулого мандата вже нікого не цікавить
    public void Close() => S.hasSession = false;

    // Скільки відсотків додасть чи забере робота депутата на старті наступних виборів
    public int StartBonus => S.lost ? LOST_START : (int)Math.Round((S.rating - S.start) / 2.0, MidpointRounding.AwayFromZero);

    // ---- Проєкт і частка ----

    public static CouncilArea AreaOf(int project) => (CouncilArea)(project / PER_AREA % AREAS);

    // Проєкти, після яких доречно нагадати, як насправді кладуть асфальт
    public static bool IsAsphalt(int project) => project == 0 || project == AREAS * PER_AREA;

    public void Choose(int project)
    {
        if (S.scene != CouncilScene.Projects || !S.offer.Contains(project)) return;
        S.project = project;
        S.scene   = CouncilScene.Share;
    }

    // Половина відкату гравцеві, половина решті депутатів
    public static int Kickback(int share) => PROJECT * share / 100 / 2;

    public int Risk(int share)
    {
        double old = share > 0 ? S.trace : S.trace / 2; // чесна сесія наполовину замітає сліди
        return (int)Math.Round(Math.Min(MAX_TRACE, old + Trace[Index(share)] * Heat[S.level - 1]));
    }

    public void SetShare(int share)
    {
        if (S.scene != CouncilScene.Share) return;
        S.share = share;
        S.scene = CouncilScene.Budget;
    }

    // Передумати, поки не проголосували
    public void Reconsider()
    {
        if (S.scene == CouncilScene.Budget) S.scene = CouncilScene.Projects;
    }

    // ---- Бюджет ----

    public CouncilEvent Event => Events[S.events[S.held]];
    public int Total => BUDGET + S.carry;

    public int Reserve
    {
        get
        {
            int left = Total;
            foreach (int part in S.plan) left -= part;
            return left;
        }
    }

    public void SetPlan(CouncilArea area, int percent)
    {
        if (S.scene != CouncilScene.Budget) return;
        S.plan[(int)area] = Math.Max(0, Math.Min(percent, S.plan[(int)area] + Reserve));
    }

    // Стан сфери, якщо бюджет ухвалять таким
    public int After(CouncilArea area) => After(area, true);

    int After(CouncilArea area, bool built)
    {
        int state = Limit(S.areas[(int)area] + (S.plan[(int)area] - KEEP) * MOVE);
        return built && AreaOf(S.project) == area ? Limit(state + Fix[Index(S.share)]) : state;
    }

    // Як люди оцінять такий стан
    public static int Mood(int state) => state >= GOOD ? 3 : state < AWFUL ? -6 : state < POOR ? -3 : 0;

    // ---- Голосування ----

    public int AllSeats
    {
        get
        {
            int all = 0;
            foreach (int seats in Seats[S.level - 1]) all += seats;
            return all;
        }
    }
    public int Majority => AllSeats / 2 + 1;

    // Фракції в тому ж порядку, що Seats
    public FactionVote Faction(int faction)
    {
        var vote = new FactionVote { seats = Seats[S.level - 1][faction] };
        if (faction == 0) return Decide(vote, true, VoteReason.Own);
        if (faction == 1) return Decide(vote, S.share > 0, S.share > 0 ? VoteReason.Paid : VoteReason.Nothing);
        if (S.share == Shares[2]) return Decide(vote, true, VoteReason.Envelope);
        if (faction == 3 && S.rating >= POPULAR) return Decide(vote, true, VoteReason.Popular);
        vote.area    = (CouncilArea)S.wishes[(faction - 2) * 2];
        vote.percent = S.wishes[(faction - 2) * 2 + 1];
        return Decide(vote, S.plan[(int)vote.area] >= vote.percent, VoteReason.Wish);
    }

    static FactionVote Decide(FactionVote vote, bool yes, VoteReason reason)
    {
        vote.yes    = yes;
        vote.reason = reason;
        return vote;
    }

    public int Factions => Seats[S.level - 1].Length;

    public int Votes
    {
        get
        {
            int votes = 0;
            for (int i = 0; i < Factions; i++)
            {
                var vote = Faction(i);
                if (vote.yes) votes += vote.seats;
            }
            return votes;
        }
    }

    void Vote()
    {
        S.votes  = Votes;
        S.passed = S.votes >= Majority;
        S.gained = 0;
        int change = S.passed ? OPENING : -REJECTED;
        if (!S.passed)
            for (int i = 0; i < AREAS; i++) S.plan[i] = FALLBACK;

        S.before = new List<int>(S.areas);
        for (int i = 0; i < AREAS; i++)
        {
            int state = After((CouncilArea)i, S.passed);
            change += Mood(state);
            S.areas[i] = state;
        }
        S.change = Rate(change);
        S.reserve = Reserve;

        if (S.passed)
        {
            S.trace  = Risk(S.share);
            S.gained = Kickback(S.share);
            S.earned += S.gained;
            S.built.Add(S.project);
            S.shares.Add(S.share);
        }
        else S.trace /= 2;
        S.scene = CouncilScene.Vote;
    }

    // ---- Що було далі ----

    void Happen()
    {
        var happening = Event;
        S.struck  = _random.NextDouble() < happening.chance;
        S.missing = S.struck ? Math.Max(0, happening.cost - S.reserve) : 0;
        S.change  = 0;
        if (S.missing > 0)
        {
            S.change = Rate(-(S.missing + SHORT_STEP - 1) / SHORT_STEP);
            S.areas[(int)happening.area] = Limit(S.areas[(int)happening.area] - SHORT_DAMAGE);
        }
        int left = Math.Max(0, S.reserve - (S.struck ? happening.cost : 0));
        S.carry = Math.Min(MAX_CARRY, left / 2 / STEP * STEP);
        S.scene = CouncilScene.Event;
    }

    void ShowLater()
    {
        int share = Index(S.share), area = (int)AreaOf(S.project);
        S.areas[area] = Limit(S.areas[area] - Wear[share]);
        S.change = Rate(Later[share]);
        S.caught = S.earned > 0 && _random.NextDouble() * 100 < S.trace;
        if (S.caught) S.cases++;
        S.scene = CouncilScene.Later;
    }

    // Удруге не вибачають
    public bool IsFinalCase => S.caught && S.cases > 1;

    public bool Answer(CaseAnswer answer)
    {
        if (S.scene != CouncilScene.Case) return false;
        S.answer = answer;
        switch (answer)
        {
            case CaseAnswer.Return:
                S.change = Rate(-RETURN_LOSS);
                S.earned = 0;
                S.trace  = 0;
                break;
            case CaseAnswer.Deny:
                S.believed = _random.NextDouble() < DENY_CHANCE;
                S.change   = Rate(S.believed ? -DENY_BELIEVED : -DENY_LOSS);
                break;
            default:
                S.change = Rate(-BLAME_LOSS);
                break;
        }
        S.scene = CouncilScene.CaseEnd;
        return true;
    }

    // Кроки, де нічого не обирають, і голосування
    public void Next()
    {
        if (!S.hasSession) return;
        switch (S.scene)
        {
            case CouncilScene.Agenda: S.scene = CouncilScene.Projects; break;
            case CouncilScene.Budget: Vote();   break;
            case CouncilScene.Vote:   Happen(); break;
            case CouncilScene.Event:
                if (S.passed) ShowLater();
                else Finish();
                break;
            case CouncilScene.Later:
                if (IsFinalCase) Dismiss();
                else if (S.caught) S.scene = CouncilScene.Case;
                else Finish();
                break;
            case CouncilScene.CaseEnd: Finish(); break;
            case CouncilScene.End: S.hasSession = false; break;
        }
    }

    void Finish()
    {
        S.held++;
        if (S.held >= SESSIONS) S.scene = CouncilScene.End;
        else S.hasSession = false;
    }

    void Dismiss()
    {
        S.lost   = true;
        S.change = Rate(-LOST_FINE);
        S.held   = SESSIONS;
        S.scene  = CouncilScene.End;
    }

    // ---- Дрібниці ----

    static int Index(int share) => Array.IndexOf(Shares, share);

    static int Limit(double state) => (int)Math.Max(0, Math.Min(100, Math.Round(state, MidpointRounding.AwayFromZero)));

    int Rate(int change)
    {
        int was = S.rating;
        S.rating = Math.Max(1, Math.Min(95, was + change));
        return S.rating - was;
    }

    static List<int> Range(int count)
    {
        var list = new List<int>();
        for (int i = 0; i < count; i++) list.Add(i);
        return list;
    }

    List<int> Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
