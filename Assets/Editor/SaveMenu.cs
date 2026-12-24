using UnityEditor;
using UnityEngine;

// Меню для перевірки початку гри. Поточний прогрес ховаємо в копію, а не видаляємо
public static class SaveMenu
{
    private const string START_OVER = "Бізнес по-українськи/Почати спочатку";
    private const string RESTORE    = "Бізнес по-українськи/Повернути мій прогрес";

    [MenuItem(START_OVER)]
    static void StartOver()
    {
        SaveSystem.StartOver();
        EditorUtility.DisplayDialog("Почати спочатку",
            "Натисніть Play, і гра почнеться з бабусиного спадку. Ваш прогрес збережено: " +
            "його поверне пункт меню «Повернути мій прогрес».", "OK");
    }

    [MenuItem(RESTORE)]
    static void Restore()
    {
        if (EditorUtility.DisplayDialog("Повернути мій прогрес",
                "Прогрес нової гри зникне, а замість нього повернеться попередній.", "Повернути", "Скасувати"))
            SaveSystem.RestoreBackup();
    }

    // Під час Play гра однаково перезапише збереження при виході
    [MenuItem(START_OVER, true)] static bool CanStartOver() => !Application.isPlaying;
    [MenuItem(RESTORE, true)]    static bool CanRestore()   => !Application.isPlaying && SaveSystem.HasBackup;
}
