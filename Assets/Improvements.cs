// Що саме змінилося в бізнесі на певному рівні (GDD 13). На дохід не впливає:
// його і так підвищує рівень, а тут пояснення, за що гравець заплатив
public static class Improvements
{
    // Рівні, на яких бізнес отримує чергове покращення. У GDD 2–5, але зі спадком
    // вони минають за хвилину, тому розтягнуто
    public static readonly int[] Levels = { 2, 5, 10, 20 };

    // У GameStrings ключ <бізнес>_up1…4, текст має вигляд "Назва: що це дало"
    public static string Name(BusinessState state, int index) => Parts(state, index)[0];

    public static string Details(BusinessState state, int index)
    {
        string details = Parts(state, index)[1].Trim();
        return char.ToUpper(details[0]) + details.Substring(1);
    }

    // Номер першого ще не отриманого покращення; Levels.Length, якщо є всі
    public static int Next(int level)
    {
        int next = System.Array.FindIndex(Levels, required => level < required);
        return next < 0 ? Levels.Length : next;
    }

    // Номер покращення, яке дає саме цей рівень; -1, якщо жодного
    public static int At(int level) => System.Array.IndexOf(Levels, level);

    static string[] Parts(BusinessState state, int index) =>
        Loc.T($"{state.data.businessName}_up{index + 1}").Split(new[] { ':' }, 2);
}
