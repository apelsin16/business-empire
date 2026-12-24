using UnityEngine.Localization.Settings;

// Короткий доступ до таблиці GameStrings
public static class Loc
{
    public static string T(string key) =>
        LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", key);

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static string Money(double amount) => $"{HeaderUI.FormatMoney(amount)} {T("currency")}";
}
