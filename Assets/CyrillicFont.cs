using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Основний шрифт TMP не має кирилиці, а атлас запасного замалий для всіх літер.
// Розширювати атлас самого файлу шрифту не можна: редактор одразу переімпортовує
// файл, і написи з новими літерами зникають. Тому на старті створюємо шрифт
// у пам'яті, з атласом, де вистачає місця одразу для всього алфавіту.
public static class CyrillicFont
{
    private const string FONT_NAME = "Cyrillic (runtime)";
    private const string LETTERS =
        "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя’₴№";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var main = TMP_Settings.defaultFontAsset;
        if (main == null) return;

        List<TMP_FontAsset> fallbacks = main.fallbackFontAssetTable;
        if (fallbacks == null) return;

        // Залишки попереднього запуску Play: редактор тримає список у пам'яті
        fallbacks.RemoveAll(f => f == null || f.name == FONT_NAME);

        var source = fallbacks.Find(f => f.sourceFontFile != null);
        if (source == null) return;

        var font = TMP_FontAsset.CreateFontAsset(source.sourceFontFile, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024);
        if (font == null) return;

        font.name = FONT_NAME;
        font.TryAddCharacters(LETTERS);
        fallbacks.Insert(0, font);
    }
}
