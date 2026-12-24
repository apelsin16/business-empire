using System;

// Прогресивний податок на переказ між гілками (GDD 3.1)
public static class TransferTax
{
    public static double GetRate(double amount)
    {
        if (amount < 10_000)     return 0.15;
        if (amount < 100_000)    return 0.25;
        if (amount < 1_000_000)  return 0.40;
        if (amount < 10_000_000) return 0.55;
        return 0.75;
    }

    // Податок у цілих гривнях, щоб сума, податок і отримане сходилися на екрані
    public static double GetTax(double amount) =>
        Math.Round(amount * GetRate(amount), MidpointRounding.AwayFromZero);

    // Скільки отримає гілка-одержувач
    public static double GetReceived(double amount) => amount - GetTax(amount);
}
