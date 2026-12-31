using System;
using System.Collections.Generic;

// Економіка на кінець кварталу. Відсотки, гривні за долар, мільярди доларів
[Serializable]
public class Economy
{
    public double prices   = 14;  // інфляція за рік
    public double expected = 13;  // якої інфляції чекають люди
    public double rate     = 15;  // облікова ставка
    public double dollar   = 42;
    public double jobless  = 11;
    public double reserves = 34;

    // Що вже в дорозі: попит від ставки, друку й новин, надруковані гроші, які ще не дійшли до цін
    public double rateDemand, moneyDemand, newsDemand, excess, leak;
    public double pressure;       // наскільки ставка тиснула на попит минулого кварталу

    public Economy Copy() => (Economy)MemberwiseClone();
}

// Рішення за квартал: ставка, друк у сотнях мільярдів гривень (мінус: вилучити), продаж резервів у мільярдах доларів
[Serializable]
public class BankDecision
{
    public double rate, money, sell;
}

// Поштовхи від новин: ціни, попит, тиск на долар, резерви
[Serializable]
public class BankShock
{
    public double prices, demand, dollar, reserves;

    public BankShock() { }

    public BankShock(double prices, double demand, double dollar, double reserves)
    {
        this.prices   = prices;
        this.demand   = demand;
        this.dollar   = dollar;
        this.reserves = reserves;
    }
}

// Термін на посаді, який триває: зберігається після кожного кроку
[Serializable]
public class BankTerm
{
    public int post;       // 1 стажер, 2 голова
    public BankScene scene;
    public bool guided;    // важелі відкриваються по одному
    public List<Economy> history = new List<Economy>();
    public List<BankDecision> decisions = new List<BankDecision>();
    public List<BankShock> shocks = new List<BankShock>();
    public List<int> cards    = new List<int>();    // новина кожного кварталу, номер у текстах
    public List<double> luck  = new List<double>(); // випадковість кожного кварталу, відома наперед, щоб перезапуск нічого не міняв
    public List<double> causes = new List<double>(); // BankCause -> на скільки змінила інфляцію минулого кварталу
    public BankDecision choice = new BankDecision();
}

[Serializable]
public class BankState
{
    public bool hasTerm;
    public BankTerm term = new BankTerm();
    public bool adviserOff;
    public long seenMandate;  // за якого мандата гравець уже бачив пропозицію
    public int terms;         // скільки разів обіймали посаду
    public long wonMandate;   // за якого мандата вже впоралися і на якій посаді
    public int wonPost;
    public double bonus;
    public long bonusUntil;
}

public enum BankScene { News, Decision, Result, End }
public enum BankCause { Expected, Rate, Money, Dollar, News }
public enum BankAdvice { Raise, Lower, Jobs, Hold }
public enum BankFate { Working, Prices, Reserves, Jobs } // за що звільняють достроково

// Нацбанк: депутат Верховної Ради може на час стати на чолі банку й повернути інфляцію до 5%. Хід = квартал.
// Ставка діє на попит, попит на ціни, усе із запізненням; друк додає роботи, а згодом розганяє ціни й долар.
// Нічого не знає про UI та рахунки гравця
public class NationalBank
{
    public const int    POSTS   = 2;
    public const int    INTERN  = 1;
    public const int    HEAD    = 2;
    public const double TARGET  = 5;
    public const double LOW     = 3.5; // інфляція «біля 5%»
    public const double HIGH    = 6.5;
    public const double JOBLESS = 12;
    public const double RESERVES = 24;
    public const int    MIN_RATE = 5;
    public const int    MAX_RATE = 35;
    public const int    BONUS_DAYS = 2;

    public static readonly int[] Turns = { 8, 12 };
    // Надбавка до доходу пов'язаних гілок: інфляцію втримано / виконано ще й решту цілей
    public static readonly double[] Bonus     = { 0.15, 0.3 };
    public static readonly double[] FullBonus = { 0.25, 0.5 };
    // Гілки, у яких купують у кредит
    public static readonly string[] Branches = { "branch_cars", "branch_production", "branch_trade" };

    public static readonly double[] MoneyChoices = { -0.25, 0, 0.5, 1 };
    public static readonly double[] SellChoices  = { -2, -1, 0, 1, 2 };

    private const long DAY = 24 * 3600;
    private const double LUCK = 0.4;

    // Новини в тому самому порядку, що й тексти в Resources/Bank
    private const int FIRST_DAY = 0, FIRST_REQUEST = 1, SECOND_REQUEST = 2, FIRST_NEWS = 3;
    private static readonly BankShock[] Shocks =
    {
        new BankShock(), new BankShock(), new BankShock(), // перший день і два прохання уряду
        new BankShock(1.5, 0, 0, 0),     // газ
        new BankShock(1.2, 0, 1.5, 0),   // неврожай
        new BankShock(-1, 0, -1.5, 0),   // урожай
        new BankShock(0.9, -1.5, 0, 0),  // відключення світла
        new BankShock(0.7, 1, 0, 0),     // бракує працівників
        new BankShock(-0.9, 0, -0.5, 0), // нафта
        new BankShock(0.6, 0.6, 0, 0),   // чекають подорожчання
        new BankShock(),                 // тихо
        new BankShock(0, 0, 5, 0),       // черга в обмінник
        new BankShock(0, 0, 0, 4),       // допомога
        new BankShock(0, 0, 1.5, -3)     // допомога затримується
    };
    public const int CARDS = 14;
    private const int INTERN_CARDS = 11; // далі новини про валюту, а в стажера її немає
    private const double REFUSAL = 0.8;  // без грошей від банку уряд урізає витрати

    // Модель. Числа підібрано для гри, лише перенесення курсу в ціни взято з дослідження НБУ 2020 року
    private const double NEUTRAL = 3;    // реальна ставка, за якої попит не росте й не падає
    private const double PASS_UP = 0.22, PASS_DOWN = 0.08, PASS_CRASH = 0.4, CRASH = 6;

    public BankState State { get; private set; } = new BankState();

    private readonly Random _random;

    public NationalBank(int? seed = null) => _random = seed.HasValue ? new Random(seed.Value) : new Random();

    public void Init(BankState state) => State = state ?? new BankState();

    // ---- Посада ----

    // За один мандат на посаді можна впоратися раз; після стажера ще можна стати головою
    public bool CanTake(int post, Elections elections) =>
        !State.hasTerm && elections.State.level == Elections.LEVELS &&
        (State.wonMandate != elections.State.mandateUntil || post > State.wonPost);

    public bool IsOffered(Elections elections) => CanTake(HEAD, elections);

    // Пропозиція необов'язкова: картка нагадує про неї, лише поки її не побачили
    public bool IsNewOffer(Elections elections) =>
        IsOffered(elections) && State.seenMandate != elections.State.mandateUntil;

    public void SeeOffer(Elections elections) => State.seenMandate = elections.State.mandateUntil;

    public void Start(int post)
    {
        // Стажерові дістається спокійніша економіка
        var economy = post == INTERN
            ? new Economy { prices = 11, expected = 10, rate = 13, jobless = 10 }
            : new Economy();
        economy.pressure = economy.rate - economy.expected - NEUTRAL;

        var term = new BankTerm { post = post, guided = State.terms == 0 };
        term.history.Add(economy);
        term.choice.rate = economy.rate;

        var news = new List<int>();
        for (int i = FIRST_NEWS; i < (post == INTERN ? INTERN_CARDS : CARDS); i++) news.Add(i);
        for (int turn = 0; turn < Turns[post - 1]; turn++)
        {
            int card = turn == 0 ? FIRST_DAY : turn == 3 ? FIRST_REQUEST : turn == 8 ? SECOND_REQUEST : news[_random.Next(news.Count)];
            news.Remove(card);
            term.cards.Add(card);
            term.luck.Add((_random.NextDouble() * 2 - 1) * LUCK);
        }
        State.term    = term;
        State.hasTerm = true;
        State.terms++;
    }

    // Піти з посади будь-коли, без жодних наслідків
    public void Resign() => State.hasTerm = false;

    // ---- Квартал ----

    private BankTerm T => State.term;

    public int Turn  => T.decisions.Count; // скільки кварталів минуло
    public int Limit => Turns[T.post - 1];
    public Economy Now    => T.history[T.history.Count - 1];
    public Economy Before => T.history[Math.Max(0, T.history.Count - 2)];
    public int Card => T.cards[Math.Min(Turn, Limit - 1)];
    public bool IsRequest => Card == FIRST_REQUEST || Card == SECOND_REQUEST;
    public BankShock News => Shocks[Card];

    // Уперше важелі з'являються по одному, щоб не розгубитися
    public bool HasMoney    => !T.guided || Turn > 0;
    public bool HasReserves => T.post == HEAD && (!T.guided || Turn > 1);

    public void AnswerRequest(double money)
    {
        if (T.scene != BankScene.News || !IsRequest) return;
        T.choice.money = money;
        T.scene = BankScene.Decision;
    }

    public void SetRate(double rate) => T.choice.rate = Math.Max(MIN_RATE, Math.Min(MAX_RATE, Math.Round(rate)));

    public void SetMoney(double money)
    {
        if (HasMoney && !IsRequest) T.choice.money = money; // урядові вже відповіли
    }

    public void SetSell(double sell)
    {
        if (HasReserves) T.choice.sell = sell;
    }

    public void Next(Elections elections, long now)
    {
        if (!State.hasTerm) return;
        switch (T.scene)
        {
            case BankScene.News:
                if (!IsRequest) T.scene = BankScene.Decision;
                break;
            case BankScene.Decision:
                Decide();
                T.scene = BankScene.Result;
                break;
            case BankScene.Result:
                T.scene = Fate != BankFate.Working || Turn >= Limit ? BankScene.End : BankScene.News;
                if (T.scene == BankScene.End && Reward > 0) Pay(elections, now);
                break;
            default:
                State.hasTerm = false;
                break;
        }
    }

    void Decide()
    {
        var shock = KnownShock();
        shock.prices += T.luck[Turn];
        var causes = new double[5];
        var next = Step(Now, T.choice, shock, causes);
        T.decisions.Add(T.choice);
        T.shocks.Add(shock);
        T.causes = new List<double>(causes);
        T.history.Add(next);
        T.choice = new BankDecision { rate = next.rate };
    }

    // Новина цього кварталу й наслідок відповіді урядові
    BankShock KnownShock()
    {
        var news = News;
        double cuts = IsRequest ? REFUSAL * (1 - T.choice.money) : 0;
        return new BankShock(news.prices, news.demand - cuts, news.dollar, news.reserves);
    }

    // ---- Модель ----

    static Economy Step(Economy was, BankDecision decision, BankShock shock, double[] causes = null)
    {
        var next = was.Copy();
        next.rate     = decision.rate;
        next.pressure = decision.rate - was.expected - NEUTRAL;

        // Висока ставка вбирає частину зайвих грошей, решта потроху витікає в ціни й долар
        double absorbed = Clamp(next.pressure * 0.03, 0, 0.35);
        next.excess = (was.excess * 0.62 + decision.money) * (1 - absorbed);
        next.leak   = next.excess * 0.4;

        double fall = Math.Max(-6, 1 + 0.12 * (was.prices - 5) - 0.22 * next.pressure + 1.6 * next.leak
            + shock.dollar - 1.6 * decision.sell);
        double extra = fall - 1; // один відсоток за квартал люди вважають звичним
        double crash = Math.Max(0, extra - CRASH);
        double byDollar = extra < 0 ? extra * PASS_DOWN : (extra - crash) * PASS_UP + crash * PASS_CRASH;

        causes ??= new double[5];
        causes[(int)BankCause.Expected] = 0.45 * (was.expected - was.prices);
        causes[(int)BankCause.Rate]     = 0.32 * was.rateDemand;
        causes[(int)BankCause.Money]    = 0.32 * was.moneyDemand + 1.3 * was.leak;
        causes[(int)BankCause.Dollar]   = byDollar;
        causes[(int)BankCause.News]     = 0.32 * was.newsDemand + shock.prices;
        next.prices = was.prices;
        foreach (double change in causes) next.prices += change;
        next.prices = Math.Max(-2, next.prices);

        // На попит ставка діє здебільшого через квартал, на ціни ще через один
        next.rateDemand  = 0.65 * was.rateDemand - 0.19 * (0.3 * next.pressure + 0.7 * was.pressure);
        next.moneyDemand = 0.6 * was.moneyDemand + decision.money;
        next.newsDemand  = 0.5 * was.newsDemand + shock.demand;

        // Банкові, який тримає ставку вище очікувань і не друкує, вірять більше
        double trust = next.pressure >= 0 && decision.money <= 0 ? 0.12 : 0.03;
        next.expected = was.expected + 0.28 * (next.prices - was.expected) + trust * (TARGET - was.expected);

        double demand = next.rateDemand + next.moneyDemand + next.newsDemand;
        next.jobless  = Math.Max(4, was.jobless + 0.35 * (9.5 - 0.75 * demand - was.jobless));
        next.dollar   = was.dollar * (1 + fall / 100);
        next.reserves = was.reserves - decision.sell - 0.6 + shock.reserves;
        return next;
    }

    static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));

    // Що буде, якщо ухвалити вибране, а далі не чіпати ставки, не друкувати й не чекати новин
    public List<Economy> Forecast()
    {
        var result = new List<Economy>();
        var next   = Step(Now, T.choice, KnownShock());
        var steady = new BankDecision { rate = T.choice.rate };
        result.Add(next);
        while (result.Count < 4 && Turn + result.Count < Limit)
        {
            next = Step(next, steady, new BankShock());
            result.Add(next);
        }
        return result;
    }

    // Порада дивиться на прогноз, як і справжні банкіри: до цілі йдуть поступово
    public BankAdvice Advice()
    {
        var forecast = Forecast();
        var last = forecast[forecast.Count - 1];
        double goal = Math.Max(TARGET, Now.prices - 1.15 * forecast.Count);
        if (last.prices < goal - 1 && T.choice.rate > MIN_RATE) return BankAdvice.Lower;
        if (last.jobless > JOBLESS && last.prices < goal + 1.5) return BankAdvice.Jobs;
        if (last.prices > goal + 1 && T.choice.rate < MAX_RATE) return BankAdvice.Raise;
        return BankAdvice.Hold;
    }

    // ---- Підсумок ----

    public BankFate Fate =>
        Now.prices >= 35 ? BankFate.Prices :
        Now.reserves <= 8 ? BankFate.Reserves :
        Now.jobless >= 20 ? BankFate.Jobs : BankFate.Working;

    public bool PricesHeld   => Now.prices >= LOW && Now.prices <= HIGH;
    public bool JobsHeld     => Now.jobless <= JOBLESS;
    public bool ReservesHeld => T.post == INTERN || Now.reserves >= RESERVES;

    public double Reward
    {
        get
        {
            if (Fate != BankFate.Working || !PricesHeld) return 0;
            return (JobsHeld && ReservesHeld ? FullBonus : Bonus)[T.post - 1];
        }
    }

    // На скільки відсоткових пунктів рішення змінили кінцеву інфляцію:
    // ті самі квартали з тими самими новинами, але без цього важеля
    public double Effect(BankCause lever)
    {
        var economy = T.history[0];
        for (int i = 0; i < T.decisions.Count; i++)
        {
            var made = T.decisions[i];
            economy = Step(economy, new BankDecision
            {
                rate  = lever == BankCause.Rate   ? T.history[0].rate : made.rate,
                money = lever == BankCause.Money  ? 0 : made.money,
                sell  = lever == BankCause.Dollar ? 0 : made.sell
            }, T.shocks[i]);
        }
        return Now.prices - economy.prices;
    }

    // ---- Нагорода ----

    void Pay(Elections elections, long now)
    {
        State.wonMandate = elections.State.mandateUntil;
        State.wonPost    = T.post;
        State.bonus      = HasBonus(now) ? Math.Max(State.bonus, Reward) : Reward;
        State.bonusUntil = now + BONUS_DAYS * DAY;
    }

    public bool HasBonus(long now) => State.bonus > 0 && now < State.bonusUntil;

    // true, якщо нагорода щойно закінчилася
    public bool Expire(long now)
    {
        if (State.bonus <= 0 || now < State.bonusUntil) return false;
        State.bonus = 0;
        return true;
    }

    // now може бути в минулому: так рахують дохід, поки гру було закрито
    public double IncomeFactor(string branch, long now) =>
        HasBonus(now) && Array.IndexOf(Branches, branch) >= 0 ? 1 + State.bonus : 1;

    public long NextExpiry(long from, long limit) =>
        State.bonus > 0 && State.bonusUntil > from && State.bonusUntil < limit ? State.bonusUntil : limit;
}
