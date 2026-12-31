using System;

// Продані імперії, які треба пам'ятати між запусками
[Serializable]
public class SaleState
{
    public int sales;
    public int experience; // відсотки, що назавжди додаються до доходу
    public double fund;    // родинний фонд, долари: витратити не можна, але в активах вони є
}

// Продаж імперії: гравець починає з однієї гілки, зате з досвідом, який множить дохід. Нічого не знає про UI
public class EmpireSale
{
    public const int MIN_BRANCHES = 5;

    // Досвід за продаж п'яти, шести … дванадцяти гілок, відсотки. Росте дедалі швидше, інакше вигідніше
    // було б продавати щойно відкриється продаж, а не розвивати імперію до кінця
    private static readonly int[] Experience = { 10, 20, 35, 50, 75, 100, 140, 200 };

    public static int MaxExperience => Experience[Experience.Length - 1];

    public SaleState State { get; private set; } = new SaleState();

    public void Init(SaleState state) => State = state ?? new SaleState();

    public static bool CanSell(int openBranches) => openBranches >= MIN_BRANCHES;

    public static int ExperienceFor(int openBranches) => CanSell(openBranches)
        ? Experience[Math.Min(openBranches - MIN_BRANCHES, Experience.Length - 1)] : 0;

    public double IncomeFactor => 1 + State.experience / 100.0;

    // money: гроші з усіх рахунків і плата покупця, долари
    public void Sell(int openBranches, double money)
    {
        State.sales++;
        State.experience += ExperienceFor(openBranches);
        State.fund       += money;
    }
}
