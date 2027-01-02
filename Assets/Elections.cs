using System;
using System.Collections.Generic;

// Кампанія, яка триває: зберігається після кожного кроку, тож гру можна закрити будь-коли
[Serializable]
public class Campaign
{
    public int level;       // 1 сільська рада … 4 Верховна
    public int day = 1;
    public int you, rival;  // рейтинг у відсотках, решта ще вагається
    public int fund;        // гроші фонду в умовних одиницях, ціна одиниці залежить від ради
    public bool schemes;    // суперник знає про сірі схеми
    public int broken;      // скільки старих обіцянок не виконано
    public List<int> uses     = new List<int>(); // ElectionAction -> скільки разів використано
    public List<int> days     = new List<int>(); // DayKind кожного дня
    public List<int> moves    = new List<int>(); // що робить суперник щоночі, номер у текстах
    public List<int> promises = new List<int>(); // номери прохань
    public List<int> asked    = new List<int>(); // прохання й закиди, які вже були, щоб не повторювалися

    // Що зараз на екрані
    public CampaignScene scene;
    public List<int> items = new List<int>(); // три питання, закиди чи прохання
    public List<int> order = new List<int>(); // порядок відповідей, по три на кожне
    public int step;
    public bool answered;
    public int pick;        // вибрана відповідь; -1: час вийшов
    public int delta;       // як вона змінила рейтинг
    public int sum;
    public string outcome;  // ключ тексту out_<outcome>
    public int nightGain;
    public bool won;
    public double refund;
}

[Serializable]
public class ElectionsState
{
    public bool hasCampaign;
    public Campaign campaign = new Campaign();
    public int level;          // яку раду представляє депутат; 0: мандата немає
    public long mandateUntil;
    public long retryAt;       // програв: коли можна спробувати ще
    public int promisesLevel;  // за цінами цієї ради виконують обіцянки
    public List<int> promises = new List<int>();
    public List<int> kept     = new List<int>(); // які з них уже виконано
    public List<string> boosted = new List<string>(); // гілки з подвоєним доходом
    public List<int> askedQuestions = new List<int>();
    public int calledLevel;    // до якої ради вже кликало вікно; 0: після останніх виборів ще не кликало
    public long callAt;        // коли покликати ще раз
    public bool collecting;    // гравець погодився, але на фонд поки бракує
}

// Яке вікно про вибори пора показати
public enum ElectionCall { None, Coming, Again, Ready }

public enum CampaignScene { Map, QuizIntro, Quiz, Debate, Yard, Dirt, DirtEnd, Outcome, End }
public enum ElectionAction { Wheat, Quiz, Debate, Yard, Project, Tv, Poster, Walk }
public enum DayKind { Normal, Market, Sale, Watch, Radio, Rain, Concert }
public enum YardAnswer { Promise, Now, Honest }
public enum DirtAnswer { Pay, Deny, Quiet }

// Вибори: рада залежить від числа відкритих гілок, кампанія триває 10 днів-ходів, перемога від 50%.
// Нічого не знає про UI та рахунки гравця: доларами розпоряджається GameManager
public class Elections
{
    public const int  LEVELS        = 4;
    public const int  DAYS          = 10;
    public const int  QUIZ_SECONDS  = 15;
    public const int  MANDATE_DAYS  = 1; // доба в грі = 5 років, як строк ради
    public const int  WHEAT_GAIN    = 12;
    public const int  WHEAT_SCANDAL = 15;
    public const int  YARD_PROMISE  = 4;
    public const int  YARD_NOW      = 5;
    public const int  YARD_COST     = 12; // виконати прохання
    public const int  DIRT_PAY      = 20;
    public const int  DIRT_QUIET    = 4;
    public const int  KEPT_BONUS    = 3;
    public const int  BROKEN_FINE   = 5;

    private const long DAY = 24 * 3600;
    private const int  WIN_RATING    = 50;
    private const int  START_RATING  = 10;
    private const int  DEPUTY_RATING = 15; // депутата вже знають
    private const int  DIRT_WIN      = 3;
    private const int  DIRT_LOSE     = 7;
    private const double DIRT_CHANCE         = 0.65;
    private const double DIRT_CHANCE_SCHEMES = 0.35;
    private const double SECOND_WHEAT        = 1.6; // удруге на гречці ловлять частіше

    // Скільки відкритих гілок відкриває шлях до ради
    public static readonly int[] Branches = { 2, 4, 7, 10 };

    // Ціна одиниці фонду в доларах. Звичайний фонд у 100 одиниць коштує близько 3–5% наступної гілки,
    // тож кожна рада в десятки разів дорожча за попередню
    private static readonly double[] Units = { 500, 10e3, 500e3, 5e6 };

    // Скромний, звичайний і щедрий фонд
    public static readonly int[] Funds = { 60, 100, 160 };

    // Рейтинг суперника на старті й скільки він додає щоночі: що вища рада, то він сильніший
    private static readonly int[] RivalStart = { 15, 17, 19, 21 };
    private static readonly (int min, int max)[] RivalNight = { (3, 5), (3, 6), (4, 6), (4, 7) };
    private static readonly double[] WheatRisk = { 0.25, 0.25, 0.3, 0.35 };

    // Скільки разів можна: гречка, інтерв'ю, дебати, двір, велика справа, ролик, плакати, обхід
    private const int ALWAYS = 99;
    private static readonly int[] Limits = { 2, 2, 1, 2, 1, 3, ALWAYS, ALWAYS };
    private static readonly int[] Costs  = { 25, 0, 0, 0, 40, 18, 8, 0 };
    private static readonly int[] DirtDays = { 4, 8 };

    // Тексти лежать у Resources/Elections у тому самому порядку. Перша відповідь на питання правильна
    public const int QUESTIONS = 28;
    public const int RIVAL_MOVES = 12;
    public const int SCHEMES_DEBATE = 10; // останній закид: про сірі схеми
    public static readonly int[,] DebateGains =
    {
        { 5, -3, 2 }, { 5, 1, -4 }, { -3, 5, 2 }, { -2, 5, 2 }, { 5, -4, 2 }, { -3, 5, 1 },
        { 5, 2, -3 }, { 5, 2, -4 }, { 2, 5, -4 }, { -3, 5, 2 }, { 2, -6, -3 }
    };
    // Прохання кожної ради йдуть підряд, люди чергуються: Ольга, Степан, Ганна
    private const int PEOPLE = 3;
    private static readonly int[] RequestCounts = { 9, 6, 6, 6 };

    public ElectionsState State { get; private set; } = new ElectionsState();

    private readonly Random _random;

    public Elections(int? seed = null) => _random = seed.HasValue ? new Random(seed.Value) : new Random();

    public void Init(ElectionsState state) => State = state ?? new ElectionsState();

    // ---- Хто й куди може балотуватися ----

    // На яку раду вистачає відкритих гілок; 0: ще на жодну
    public static int LevelFor(int branches)
    {
        int level = 0;
        while (level < LEVELS && branches >= Branches[level]) level++;
        return level;
    }

    public static double Dollars(int level, int units) => Units[level - 1] * units;

    // Депутатові відкрита лише вища рада, решта чекає кінця мандата
    public bool CanRun(int branches, long now)
    {
        int level = LevelFor(branches);
        return level > 0 && !State.hasCampaign && now >= State.retryAt && level > State.level;
    }

    // ---- Запрошення вікном поверх гри ----

    public static double MinFund(int level) => Dollars(level, Funds[0]);

    public ElectionCall CallFor(int branches, double dollars, long now)
    {
        if (!CanRun(branches, now)) return ElectionCall.None;
        int level = LevelFor(branches);
        if (State.calledLevel == level)
        {
            if (State.collecting) return dollars >= MinFund(level) ? ElectionCall.Ready : ElectionCall.None;
            if (now < State.callAt) return ElectionCall.None;
        }
        // Остання кампанія лишається в стані: чи балотувалися вже до цієї ради
        return State.campaign.level == level ? ElectionCall.Again : ElectionCall.Coming;
    }

    // Погодився без грошей на фонд: покличемо, щойно назбирає. Інакше нагадаємо за добу
    public void AnswerCall(int level, bool join, double dollars, long now)
    {
        State.calledLevel = level;
        State.callAt      = now + DAY;
        State.collecting  = join && dollars < MinFund(level);
    }

    // Скільки доларів ще бракує тому, хто погодився й збирає на фонд; 0: не збирає або вже назбирав
    public double Missing(int branches, double dollars, long now) =>
        State.collecting && CanRun(branches, now) && State.calledLevel == LevelFor(branches)
            ? Math.Max(0, MinFund(State.calledLevel) - dollars) : 0;

    public int BrokenPromises => State.promises.Count - State.kept.Count;

    // work: що додала чи забрала робота на сесіях минулого мандата
    public void Start(int level, int fund, bool schemes, int work = 0)
    {
        int rating = State.promisesLevel > 0 ? DEPUTY_RATING + work : START_RATING;
        rating += State.kept.Count * KEPT_BONUS - BrokenPromises * BROKEN_FINE;
        var campaign = new Campaign
        {
            level   = level,
            you     = Math.Max(2, Math.Min(30, rating)),
            rival   = RivalStart[level - 1],
            fund    = fund,
            schemes = schemes,
            broken  = BrokenPromises,
            uses    = new List<int>(new int[Limits.Length]),
            moves   = Shuffle(Range(RIVAL_MOVES))
        };
        for (int i = 0; i < DAYS; i++) campaign.days.Add((int)DayKind.Normal);
        // Шість особливих днів, перший і останній звичайні
        var special = Shuffle(Range(6));
        var places  = Shuffle(Range(DAYS - 2));
        for (int i = 0; i < special.Count; i++) campaign.days[places[i] + 1] = special[i] + 1;

        State.calledLevel = 0; // про наступні вибори знову скаже вікно
        State.collecting  = false;
        State.campaign    = campaign;
        State.hasCampaign = true;
        State.promises.Clear();
        State.kept.Clear();
        State.promisesLevel = 0;
    }

    // ---- День кампанії ----

    private Campaign C => State.campaign;

    public DayKind Today => (DayKind)C.days[C.day - 1];
    public DayKind Tomorrow => C.day < DAYS ? (DayKind)C.days[C.day] : DayKind.Normal;

    // Ролик на ТБ замовляють від міської ради
    public bool IsOffered(ElectionAction action) => action != ElectionAction.Tv || C.level > 1;

    public int Left(ElectionAction action) => Limits[(int)action] - C.uses[(int)action];
    public static bool IsUnlimited(ElectionAction action) => Limits[(int)action] == ALWAYS;

    public int Cost(ElectionAction action)
    {
        int cost  = Costs[(int)action];
        bool sale = Today == DayKind.Sale && (action == ElectionAction.Poster || action == ElectionAction.Tv);
        return sale ? cost / 2 : cost;
    }

    public bool Can(ElectionAction action) =>
        State.hasCampaign && C.scene == CampaignScene.Map && IsOffered(action) && Left(action) > 0 && C.fund >= Cost(action);

    // Найбільше, що можна здобути за день
    public int Gain(ElectionAction action)
    {
        switch (action)
        {
            case ElectionAction.Wheat:   return WHEAT_GAIN;
            case ElectionAction.Quiz:    return QuizStep * 3;
            case ElectionAction.Debate:  return 15;
            case ElectionAction.Yard:    return (YARD_NOW + YardExtra) * 3;
            case ElectionAction.Project: return 8;
            case ElectionAction.Tv:      return 6;
            case ElectionAction.Poster:  return Today == DayKind.Rain ? 1 : 3;
            default:                     return 2;
        }
    }

    public int QuizStep  => Today == DayKind.Radio ? 6 : 4;
    public int YardExtra => Today == DayKind.Market ? 2 : 0;

    public double ScandalChance => Math.Min(0.9, WheatRisk[C.level - 1]
        * (C.uses[(int)ElectionAction.Wheat] > 0 ? SECOND_WHEAT : 1)
        * (Today == DayKind.Watch ? 2 : 1));

    public bool Do(ElectionAction action)
    {
        if (!Can(action)) return false;
        double scandal = ScandalChance; // до того, як порахуємо цей раз
        C.fund -= Cost(action);
        C.uses[(int)action]++;
        C.step = 0;
        C.sum  = 0;
        C.answered = false;
        switch (action)
        {
            case ElectionAction.Wheat:
                int before = C.you;
                Shift(true, WHEAT_GAIN);
                bool caught = _random.NextDouble() < scandal;
                if (caught) Shift(true, -WHEAT_SCANDAL);
                Finish(caught ? "scandal" : "wheat", C.you - before);
                break;
            case ElectionAction.Quiz:   StartQuiz();   break;
            case ElectionAction.Debate: StartDebate(); break;
            case ElectionAction.Yard:   StartYard();   break;
            default:
                Finish(action.ToString().ToLowerInvariant(), Shift(true, Gain(action)));
                break;
        }
        return true;
    }

    void StartQuiz()
    {
        var fresh = Range(QUESTIONS).FindAll(i => !State.askedQuestions.Contains(i));
        if (fresh.Count < 3)
        {
            State.askedQuestions.Clear();
            fresh = Range(QUESTIONS);
        }
        SetItems(Shuffle(fresh).GetRange(0, 3), CampaignScene.QuizIntro);
        State.askedQuestions.AddRange(C.items);
    }

    void StartDebate()
    {
        var items = Shuffle(Range(SCHEMES_DEBATE)).GetRange(0, 3);
        if (C.schemes) items[1] = SCHEMES_DEBATE;
        SetItems(items, CampaignScene.Debate);
    }

    void StartYard()
    {
        int first = 0;
        for (int i = 1; i < C.level; i++) first += RequestCounts[i - 1];
        var items = new List<int>();
        for (int person = 0; person < PEOPLE; person++)
        {
            var requests = Range(RequestCounts[C.level - 1]).FindAll(i => i % PEOPLE == person && !C.asked.Contains(first + i));
            items.Add(first + requests[_random.Next(requests.Count)]);
        }
        C.asked.AddRange(items);
        SetItems(items, CampaignScene.Yard);
    }

    // У рад по 9, 6, 6, 6 прохань, усі числа діляться на три, тож людину видно з номера
    public static int Person(int request) => request % PEOPLE;

    void SetItems(List<int> items, CampaignScene scene)
    {
        C.items = items;
        C.order.Clear();
        foreach (var _ in items) C.order.AddRange(Shuffle(Range(3)));
        C.scene = scene;
    }

    public int Item => C.items[C.step];
    public int Option(int place) => C.order[C.step * 3 + place];

    // ---- Відповіді ----

    public void StartAir()
    {
        if (C.scene == CampaignScene.QuizIntro) C.scene = CampaignScene.Quiz;
    }

    // option: номер відповіді в текстах, -1: час вийшов
    public void AnswerQuestion(int option)
    {
        if (C.scene == CampaignScene.Quiz) Answer(option, option == 0 ? QuizStep : -QuizStep);
    }

    public void AnswerDebate(int option)
    {
        if (C.scene == CampaignScene.Debate) Answer(option, DebateGains[Item, option]);
    }

    public bool AnswerYard(YardAnswer answer)
    {
        if (C.scene != CampaignScene.Yard || C.answered) return false;
        if (answer == YardAnswer.Now)
        {
            if (C.fund < YARD_COST) return false;
            C.fund -= YARD_COST;
        }
        if (answer == YardAnswer.Promise) C.promises.Add(Item);
        Answer((int)answer, YardGain(answer));
        return true;
    }

    public int YardGain(YardAnswer answer) => YardExtra +
        (answer == YardAnswer.Promise ? YARD_PROMISE : answer == YardAnswer.Now ? YARD_NOW : 1);

    void Answer(int pick, int gain)
    {
        if (C.answered) return;
        C.answered = true;
        C.pick  = pick;
        C.delta = Shift(true, gain);
        C.sum  += C.delta;
    }

    public bool AnswerDirt(DirtAnswer answer)
    {
        if (C.scene != CampaignScene.Dirt || answer == DirtAnswer.Pay && C.fund < DIRT_PAY) return false;
        C.delta = 0;
        switch (answer)
        {
            case DirtAnswer.Pay:
                C.fund -= DIRT_PAY;
                C.outcome = "pay";
                break;
            case DirtAnswer.Quiet:
                C.delta   = Shift(true, -DIRT_QUIET);
                C.outcome = "quiet";
                break;
            default:
                bool believed = _random.NextDouble() < (C.schemes ? DIRT_CHANCE_SCHEMES : DIRT_CHANCE);
                C.delta   = Shift(true, believed ? DIRT_WIN : -DIRT_LOSE);
                C.outcome = believed ? "believed" : "doubted";
                break;
        }
        C.scene = CampaignScene.DirtEnd;
        return true;
    }

    // Котрий це компромат, 0 або 1
    public int DirtNumber => Math.Max(0, Array.IndexOf(DirtDays, C.day));

    // ---- Далі ----

    // Повертає долари, які лишилися у фонді, коли кампанія скінчилася
    public double Next(long now)
    {
        if (!State.hasCampaign) return 0;
        switch (C.scene)
        {
            case CampaignScene.Quiz:
            case CampaignScene.Debate:
            case CampaignScene.Yard:
                if (!C.answered) return 0;
                C.answered = false;
                if (++C.step < C.items.Count) return 0;
                Finish(C.scene.ToString().ToLowerInvariant(), C.sum);
                return 0;
            case CampaignScene.DirtEnd:
                C.scene = CampaignScene.Map;
                return 0;
            case CampaignScene.Outcome:
                if (C.day >= DAYS) return CountVotes(now);
                C.day++;
                C.scene = Array.IndexOf(DirtDays, C.day) >= 0 ? CampaignScene.Dirt : CampaignScene.Map;
                return 0;
            case CampaignScene.End:
                State.hasCampaign = false;
                return 0;
            default:
                return 0;
        }
    }

    // Справу зроблено, суперник діє вночі
    void Finish(string outcome, int delta)
    {
        C.outcome = outcome;
        C.delta   = delta;
        var (min, max) = RivalNight[C.level - 1];
        C.nightGain = Shift(false, _random.Next(min, max + 1) + (Today == DayKind.Concert ? 3 : 0));
        C.scene = CampaignScene.Outcome;
    }

    double CountVotes(long now)
    {
        C.scene  = CampaignScene.End;
        C.won    = C.you > WIN_RATING;
        C.refund = Dollars(C.level, C.fund);
        C.fund   = 0;
        if (C.won)
        {
            State.level         = C.level;
            State.mandateUntil  = now + MANDATE_DAYS * DAY;
            State.promisesLevel = C.level;
            State.promises      = new List<int>(C.promises);
            State.kept.Clear();
            State.boosted.Clear();
        }
        else State.retryAt = now + DAY;
        return C.refund;
    }

    // Плюс беруть спершу в тих, хто вагається, потім у суперника; мінус повертає людей до тих, хто вагається
    int Shift(bool you, int change)
    {
        int mine  = you ? C.you : C.rival;
        int other = you ? C.rival : C.you;
        change = Math.Max(1 - mine, Math.Min(change, 99 - mine));
        int undecided = 100 - mine - other;
        mine += change;
        if (change > undecided) other = Math.Max(1, other - (change - undecided));
        C.you   = you ? mine : other;
        C.rival = you ? other : mine;
        return change;
    }

    // ---- Мандат ----

    public bool HasMandate => State.level > 0;

    // true, якщо мандат щойно закінчився
    public bool Expire(long now)
    {
        if (!HasMandate || now < State.mandateUntil) return false;
        State.level = 0;
        State.boosted.Clear();
        return true;
    }

    // Мандат забрали достроково
    public void Dismiss()
    {
        State.level = 0;
        State.mandateUntil = 0;
        State.boosted.Clear();
    }

    // Депутата перевіряють удвічі рідше
    public double InspectionGap => HasMandate ? 2 : 1;
    public double FineFactor    => State.level >= 2 ? 0.5 : 1;

    public int BoostsLeft => (State.level == 4 ? 3 : State.level == 3 ? 1 : 0) - State.boosted.Count;

    public bool Boost(string branch)
    {
        if (BoostsLeft <= 0 || State.boosted.Contains(branch)) return false;
        State.boosted.Add(branch);
        return true;
    }

    // now може бути в минулому: так рахують дохід, поки гру було закрито
    public double IncomeFactor(string branch, long now)
    {
        if (!HasMandate || now >= State.mandateUntil) return 1;
        return (State.level == 1 ? 1.1 : 1.2) * (State.boosted.Contains(branch) ? 2 : 1);
    }

    public long NextExpiry(long from, long limit) =>
        HasMandate && State.mandateUntil > from && State.mandateUntil < limit ? State.mandateUntil : limit;

    public double PromiseCost => State.promisesLevel > 0 ? Dollars(State.promisesLevel, YARD_COST) : 0;

    public bool KeepPromise(int request)
    {
        if (!State.promises.Contains(request) || State.kept.Contains(request)) return false;
        State.kept.Add(request);
        return true;
    }

    // ---- Випадковість ----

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
