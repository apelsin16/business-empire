using System;

// За що платить гілка: усе щомісяця, крім податку на прибуток. Номер зберігається, тож нові лише в кінець
public enum Expense { Wages, Power, Supplies, Upkeep, Rent, Tax, Profit }

// Рахунки гілки, які треба пам'ятати між запусками
[Serializable]
public class ExpensesState
{
    public double[] bill = new double[Expenses.COUNT]; // цей місяць, спишеться наприкінці
    public double[] debt = new double[Expenses.COUNT]; // на що не вистачило грошей
    public double income;     // виручка цього місяця
    public double lastIncome; // і минулого
    public double lastCost;
    public double yearIncome; // виручка від початку року
    public double lastYearIncome;
}

// Витрати гілки. Це частка виручки, тому рахунок ніколи не більший за зароблене: що більша гілка,
// то більша частка йде на зарплати, світло, закупи й ремонт і то менша маржа. Нічого не знає про UI
public class Expenses
{
    public const int  COUNT         = 7;
    private const int MONTHLY     = (int)Expense.Profit; // решта пунктів списується щомісяця
    public const int  QUARTER     = 3;           // місяців
    public const int  YEAR        = 12;
    public const double MEDIUM_INCOME = 40e6;    // з такою виручкою за рік податок на прибуток платять щокварталу
    private const long DAY          = 24 * 3600;
    private const int  YEARS_A_DAY  = 5;         // справжня доба = 5 років гри, строк між виборами
    public const long MONTH         = DAY / (YEARS_A_DAY * YEAR); // 24 хвилини. Решта чисел підлаштовується сама
    public const double DEBT_GROWTH = 1 + 0.025 * MONTH / 3600; // борг за кожен місяць: 2,5% за годину
    private const long MAX_GROWTH_MONTHS = 4 * 3600 / MONTH; // без гравця борг росте не довше, ніж копиться дохід
    private const double BUYOUT_MONTHS = (double)DAY / MONTH; // за стільки місяців окупиться викуп бізнесу, що досяг третьої цілі

    private static readonly double[] Shares = { 0.07, 0.03, 0.07, 0.04, 0.08, 0.015, 0.18 }; // остання частка від прибутку, а не від виручки

    // Маржа до податку на прибуток, якщо всі приміщення свої. Падає рівномірно зі зростанням виручки,
    // тож кожен новий клієнт усе одно додає прибутку
    public const  double MAX_MARGIN    = 0.775;
    public const  double MIN_MARGIN    = 0.10;
    private const double SMALL_REVENUE = 240;  // до такої виручки маржа найбільша. Рахуємо в доходах першого клієнта гілки
    private const double BIG_REVENUE   = 60e3; // від такої найменша: усі бізнеси відкрито, в останньому кілька десятків клієнтів
    public const  double RESERVE_MARGIN = 0.3; // з меншою маржею гілка сама відкладає гроші на рахунки:
                                               // інакше один місяць боргу з'їдав би прибуток за пів доби

    // revenue: у скільки разів виручка гілки більша за дохід її першого клієнта
    public static double MarginFor(double revenue)
    {
        if (revenue <= SMALL_REVENUE) return MAX_MARGIN;
        double part = Math.Min(1, Math.Log(revenue / SMALL_REVENUE) / Math.Log(BIG_REVENUE / SMALL_REVENUE));
        return MAX_MARGIN * Math.Pow(MIN_MARGIN / MAX_MARGIN, part);
    }

    // Частка виручки за такої маржі. Оренда й податки від розміру гілки не залежать
    public static double Share(Expense expense, double margin)
    {
        double share = Share(expense);
        return expense >= Expense.Rent ? share
            : share * (1 - Share(Expense.Tax) - margin) / (1 - Share(Expense.Tax) - MAX_MARGIN);
    }

    // Що лишається від доходу, поки за це винні
    private static readonly double[] WorkFactors = { 0.5, 0.7, 0.7, 0.8, 1, 1, 1 };

    public static double Share(Expense expense)      => Shares[(int)expense];
    public static double WorkFactorOf(Expense expense) => WorkFactors[(int)expense];

    // Скільки власник приміщення заощаджує з кожної гривні виручки
    public static double Saving => Share(Expense.Rent) - Share(Expense.Tax);

    // income: дохід бізнесу за секунду на третій цілі
    public static double PremisesCost(double income)
    {
        double cost = income * MONTH * Saving * BUYOUT_MONTHS;
        if (cost <= 0) return 0;
        double step = Math.Pow(10, Math.Floor(Math.Log10(cost)) - 1);
        return Math.Round(cost / step) * step; // дві значущі цифри
    }

    public ExpensesState State { get; private set; } = new ExpensesState();

    public void Init(ExpensesState state) =>
        State = state?.bill != null && state.debt != null ? Resize(state) : new ExpensesState();

    // У старих збереженнях менше пунктів
    static ExpensesState Resize(ExpensesState state)
    {
        Array.Resize(ref state.bill, COUNT);
        Array.Resize(ref state.debt, COUNT);
        return state;
    }

    public double Bill        => Sum(State.bill, MONTHLY); // цього місяця, без податку на прибуток
    public double ProfitTax   => State.bill[(int)Expense.Profit]; // набігло від останньої сплати
    public double MonthlyDebt => Sum(State.debt, MONTHLY);
    public double TotalDebt   => Sum(State.debt, COUNT);
    public double Owed        => Bill + ProfitTax + TotalDebt;
    public bool   HasDebt     => TotalDebt > 0;

    // Мала гілка платить податок на прибуток раз на рік, середня щокварталу
    public bool IsMedium => Math.Max(State.yearIncome, State.lastYearIncome) > MEDIUM_INCOME;
    private int TaxPeriod => IsMedium ? QUARTER : YEAR;

    // month: скільки місяців минуло від початку гри. 1 = платити наприкінці цього місяця
    public int MonthsToTax(int month) => TaxPeriod - month % TaxPeriod;

    // Скільки спишеться наприкінці цього місяця
    public double Due(int month) => Bill + TotalDebt + (MonthsToTax(month) == 1 ? ProfitTax : 0);

    public double WorkFactor
    {
        get
        {
            double factor = 1;
            for (int i = 0; i < COUNT; i++)
                if (State.debt[i] > 0) factor *= WorkFactors[i];
            return factor;
        }
    }

    // Бізнес приніс гроші: частка з них піде на рахунки
    public void Charge(double income, bool ownsPremises, double margin = MAX_MARGIN)
    {
        if (income <= 0) return;
        State.income     += income;
        State.yearIncome += income;
        double profit = income;
        for (int i = 0; i < MONTHLY; i++)
        {
            if (i == (int)(ownsPremises ? Expense.Rent : Expense.Tax)) continue;
            double cost = income * Share((Expense)i, margin);
            State.bill[i] += cost;
            profit        -= cost;
        }
        State.bill[(int)Expense.Profit] += profit * Share(Expense.Profit);
    }

    // Кінець місяця: усе стає боргом, який гілка одразу гасить, якщо має гроші.
    // from, to: скільки місяців минуло до розрахунку й після. Без гравця їх могло минути кілька
    public void CloseMonth(int from, int to)
    {
        bool taxDue = to / TaxPeriod > from / TaxPeriod;
        State.lastIncome = State.income;
        State.lastCost   = Bill;
        State.income     = 0;
        double growth = Math.Pow(DEBT_GROWTH, Math.Min(to - from, MAX_GROWTH_MONTHS));
        for (int i = 0; i < COUNT; i++)
        {
            State.debt[i] *= growth;
            if (i == (int)Expense.Profit && !taxDue) continue; // ще набігає
            State.debt[i] += State.bill[i];
            State.bill[i]  = 0;
        }
        if (to / YEAR == from / YEAR) return;
        State.lastYearIncome = State.yearIncome;
        State.yearIncome     = 0;
    }

    public void Forgive(Expense expense) => State.debt[(int)expense] = 0;
    public void ForgiveMonthly()         => Array.Clear(State.debt, 0, MONTHLY);
    public void ForgiveAll()             => Array.Clear(State.debt, 0, COUNT);

    static double Sum(double[] values, int count)
    {
        double sum = 0;
        for (int i = 0; i < count; i++) sum += values[i];
        return sum;
    }
}

// Чим скінчився місяць для всіх гілок разом
public class Payday
{
    public double paid;
    public int unpaid; // у скількох гілках не вистачило грошей
}
