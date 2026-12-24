using UnityEngine;
using UnityEngine.Localization.Settings;

// Мова гри: спершу як у телефоні, а після вибору гравця — обрана
public static class Language
{
    private const string KEY = "language";

    // Коди локалей з Assets/Locales і назви, якими мови називають себе самі
    public static readonly (string code, string name)[] All =
        { ("uk", "Українська"), ("en", "English"), ("de", "Deutsch") };

    public static string Current => LocalizationSettings.SelectedLocale.Identifier.Code;

    // До першого тексту на екрані
    public static void ApplySaved()
    {
        string code = PlayerPrefs.GetString(KEY);
        if (code != "") Select(code);
    }

    public static void Choose(string code)
    {
        PlayerPrefs.SetString(KEY, code);
        PlayerPrefs.Save();
        Select(code);
    }

    static void Select(string code)
    {
        if (code == Current) return;
        var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
        if (locale != null) LocalizationSettings.SelectedLocale = locale;
    }
}
