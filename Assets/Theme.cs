using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Вигляд кнопки: колір, темніша нижня грань і колір напису
public class ButtonStyle
{
    public readonly Color face;
    public readonly Color edge;
    public readonly Color ink;

    public ButtonStyle(string face, string edge, string ink)
    {
        this.face = Theme.Hex(face);
        this.edge = Theme.Hex(edge);
        this.ink  = Theme.Hex(ink);
    }
}

// Кольори, шрифти й форми гри. Жовте приносить гроші, синє їх витрачає.
public static class Theme
{
    public static readonly Color Ink       = Hex("#14284B"); // текст і шапка
    public static readonly Color Muted     = Hex("#44587C"); // другорядний текст
    public static readonly Color OnInk     = Hex("#C5D5EE"); // другорядний текст на шапці
    public static readonly Color Sky       = Hex("#B9DFF2"); // тло екранів
    public static readonly Color Card      = Color.white;
    public static readonly Color Paper     = Hex("#FCFBF7"); // папір, на якому намальовано логотип
    public static readonly Color Locked    = Hex("#D3E3EF"); // закритий бізнес
    public static readonly Color Track     = Hex("#DDE6F0"); // порожня частина каси
    public static readonly Color Tab       = Hex("#274272"); // неактивна гілка
    public static readonly Color Money     = Hex("#FFC72C");
    public static readonly Color Accent    = Hex("#1B4FB4");
    public static readonly Color Positive  = Hex("#17663A");
    public static readonly Color Warning   = Hex("#FF8A5C"); // кінець місяця, на темній шапці
    public static readonly Color Alert     = Hex("#C9202F"); // кружок із числом нового
    public static readonly Color SignTop    = Hex("#FFDF7A"); // літери на вивісках
    public static readonly Color SignBottom = Hex("#F2A51E");

    public static readonly ButtonStyle Earn     = new ButtonStyle("#FFC72C", "#D99A00", "#14284B");
    public static readonly ButtonStyle Spend    = new ButtonStyle("#1B4FB4", "#123A88", "#FFFFFF");
    public static readonly ButtonStyle Quiet    = new ButtonStyle("#E4EBF4", "#BFCCDD", "#14284B");
    public static readonly ButtonStyle Danger   = new ButtonStyle("#C9202F", "#8F1420", "#FFFFFF"); // борги
    public static readonly ButtonStyle Disabled = new ButtonStyle("#DDE6F0", "#C6D2E0", "#506384");

    private const float SPRITE_RADIUS = 39.5f; // межа 79 px при 200 px на одиницю

    // Усі літери, які є в грі, щоб атлас заповнювався один раз на старті
    private const string LETTERS =
        "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя" +
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÄÖÜäöüßé" +
        "0123456789 .,:;!?+-×/%#()«»„“”–—−±’'\"₴$№²";

    private static TMP_FontAsset _regular;
    private static TMP_FontAsset _bold;
    private static Sprite _round;
    private static Sprite _roundTop;

    public static TMP_FontAsset Regular => _regular != null ? _regular : _regular = CreateFont("Rubik-Medium");
    public static TMP_FontAsset Bold    => _bold != null ? _bold : _bold = CreateFont("Rubik-ExtraBold");

    public static Sprite Round    => _round != null ? _round : _round = Icon("round");
    public static Sprite RoundTop => _roundTop != null ? _roundTop : _roundTop = Icon("round_top");

    public static Sprite Icon(string name) => Resources.Load<Sprite>("UI/" + name);

    // Для sprite Round і RoundTop: заокруглення заданого радіуса
    public static float RadiusMultiplier(float radius) => SPRITE_RADIUS / radius;

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var color);
        return color;
    }

    // Шрифт живе лише в пам'яті. Файл шрифту TMP редактор переімпортовує під час Play,
    // щойно в атлас додаються літери, і написи зникають.
    static TMP_FontAsset CreateFont(string name)
    {
        var source = Resources.Load<Font>("Fonts/" + name);
        var font = TMP_FontAsset.CreateFontAsset(source, 64, 7, GlyphRenderMode.SDFAA, 1024, 2048);
        font.name = name;
        font.TryAddCharacters(LETTERS);
        return font;
    }
}
