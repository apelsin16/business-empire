using UnityEngine.Localization.Settings;

// Короткий доступ до таблиці GameStrings
public static class Loc
{
    public static string T(string key) =>
        LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", key);

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    // Час, що лишився: "2 дн 5 год" або "1 год 20 хв"
    public static string Duration(long seconds)
    {
        long minutes = System.Math.Max(1, (seconds + 59) / 60);
        long hours   = minutes / 60;
        return hours >= 24
            ? T("duration_days", hours / 24, hours % 24)
            : T("duration_hours", hours, minutes % 60);
    }

    public static string Dollars(double amount) => "$" + HeaderUI.FormatMoney(amount);

    public static string Money(double amount) => $"{HeaderUI.FormatMoney(amount)} {T("currency")}";
}
