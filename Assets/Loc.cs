using UnityEngine.Localization.Settings;

// Короткий доступ до таблиці GameStrings
public static class Loc
{
    public static string T(string key) =>
        LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", key);

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    // "1 клієнт", "3 клієнти", "20 клієнтів"; в англійській і німецькій форми _few і _many однакові
    public static string Customers(int count) => Plural("customers", count);

    // "1 місяць", "3 місяці", "20 місяців"
    public static string Months(int count) => Plural("months", count);

    // Довгий строк у роках: "7 місяців", але "5 років"
    public static string Term(int months) => months < 24 ? Months(months) : Plural("years", (months + 6) / 12);

    static string Plural(string key, int count)
    {
        int tens = count % 100, ones = count % 10;
        bool ukrainian = Language.Current == "uk";
        string form = (ukrainian ? ones == 1 && tens != 11 : count == 1) ? "one"
            : ukrainian && ones >= 2 && ones <= 4 && (tens < 12 || tens > 14) ? "few" : "many";
        return T(key + "_" + form, count);
    }

    // Час, що лишився: "2 дн 5 год", "1 год 20 хв" або "20 хв"
    public static string Duration(long seconds)
    {
        long minutes = System.Math.Max(1, (seconds + 59) / 60);
        long hours   = minutes / 60;
        if (hours == 0) return T("duration_minutes", minutes);
        return hours >= 24
            ? T("duration_days", hours / 24, hours % 24)
            : T("duration_hours", hours, minutes % 60);
    }

    public static string Dollars(double amount) => "$" + HeaderUI.FormatMoney(amount);

    public static string Money(double amount) => $"{HeaderUI.FormatMoney(amount)} {T("currency")}";
}
