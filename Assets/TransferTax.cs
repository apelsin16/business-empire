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

    // Скільки отримає гілка-одержувач
    public static double GetReceived(double amount) => amount * (1 - GetRate(amount));
}
