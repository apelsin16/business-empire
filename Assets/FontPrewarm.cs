using TMPro;
using UnityEngine;

// Додає всю кирилицю в динамічний шрифт до появи першого тексту. Якщо атлас
// розширюється посеред малювання, напис, що це викликав, може лишитися порожнім.
public static class FontPrewarm
{
    private const string LETTERS =
        "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя’₴№";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Prewarm()
    {
        var font = TMP_Settings.defaultFontAsset;
        if (font == null || font.fallbackFontAssetTable == null) return;

        foreach (var fallback in font.fallbackFontAssetTable)
            if (fallback != null && fallback.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                fallback.TryAddCharacters(LETTERS);
    }
}
