using System;

// За що гілка платить наприкінці місяця. Номер зберігається, тож нові лише в кінець
public enum Expense { Wages, Power, Supplies, Upkeep, Rent, Tax }

// Рахунки гілки, які треба пам'ятати між запусками
[Serializable]
public class ExpensesState
{
    public double[] bill = new double[Expenses.COUNT]; // цей місяць, спишеться наприкінці
    public double[] debt = new double[Expenses.COUNT]; // на що не вистачило грошей
    public double income;     // виручка цього місяця
    public double lastIncome; // і минулого
    public double lastCost;
}

// Витрати гілки. Це частка виручки, тому рахунок ніколи не більший за зароблене. Нічого не знає про UI
public class Expenses
{
    public const int  COUNT         = 6;
    public const long MONTH         = 4 * 3600;  // стільки ж триває офлайн-дохід
    public const long FIRST_MONTH   = 20 * 60;   // щоб перший розрахунок гравець побачив одразу
    public const double DEBT_GROWTH = 1.1;       // борг за кожен місяць
    private const double BUYOUT_MONTHS = 6;      // за стільки місяців окупиться викуп бізнесу, що досяг третьої цілі

    private static readonly double[] Shares = { 0.07, 0.03, 0.07, 0.04, 0.08, 0.015 };

    // Що лишається від доходу, поки за це винні
    private static readonly double[] WorkFactors = { 0.5, 0.7, 0.7, 0.8, 1, 1 };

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
        State = state?.bill != null && state.debt != null && state.bill.Length == COUNT && state.debt.Length == COUNT
            ? state : new ExpensesState();

    public double Bill      => Sum(State.bill);
    public double TotalDebt => Sum(State.debt);
    public double Due       => Bill + TotalDebt;
    public bool   HasDebt   => TotalDebt > 0;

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
    public void Charge(double income, bool ownsPremises)
    {
        if (income <= 0) return;
        State.income += income;
        for (int i = 0; i < COUNT; i++)
            if (i != (int)(ownsPremises ? Expense.Rent : Expense.Tax))
                State.bill[i] += income * Shares[i];
    }

    // Кінець місяця: усе стає боргом, який гілка одразу гасить, якщо має гроші
    public void CloseMonth()
    {
        State.lastIncome = State.income;
        State.lastCost   = Bill;
        State.income     = 0;
        for (int i = 0; i < COUNT; i++)
        {
            State.debt[i] = State.debt[i] * DEBT_GROWTH + State.bill[i];
            State.bill[i] = 0;
        }
    }

    public void Forgive(Expense expense) => State.debt[(int)expense] = 0;
    public void ForgiveAll()             => Array.Clear(State.debt, 0, COUNT);

    static double Sum(double[] values)
    {
        double sum = 0;
        foreach (double value in values) sum += value;
        return sum;
    }
}

// Чим скінчився місяць для всіх гілок разом
public class Payday
{
    public double paid;
    public int unpaid; // у скількох гілках не вистачило грошей
}
