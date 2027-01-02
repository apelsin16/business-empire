using System;

// Власний рахунок гравця. Гроші гілки спершу виводять, сплативши податки,
// а потім обмінюють на долари: за них відкривають нові гілки
public static class OwnAccount
{
    public const double INCOME_TAX   = 0.05; // ПДФО з дивідендів: податок на прибуток фірма вже сплатила
    public const double MILITARY_TAX = 0.05; // військовий збір
    public const double TAXES        = INCOME_TAX + MILITARY_TAX;
    public const double DOLLAR_RATE  = 45;   // гривень за долар

    public static double GetIncomeTax(double amount)   => Tax(amount, INCOME_TAX);
    public static double GetMilitaryTax(double amount) => Tax(amount, MILITARY_TAX);
    public static double GetReceived(double amount)    => amount - GetIncomeTax(amount) - GetMilitaryTax(amount);

    // У цілих гривнях, щоб суми на екрані сходилися
    static double Tax(double amount, double rate) => Math.Round(amount * rate, MidpointRounding.AwayFromZero);
}
