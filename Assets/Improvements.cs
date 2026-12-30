// Що саме змінилося в бізнесі, коли він досяг чергової цілі за клієнтами (GDD 13).
// На дохід не впливає: його множить сама ціль, а тут пояснення, за що гравець заплатив
public static class Improvements
{
    // У GameStrings ключ <бізнес>_up1…4, текст має вигляд "Назва: що це дало"
    public static string Name(BusinessState state, int target) => Parts(state, target)[0];

    public static string Details(BusinessState state, int target)
    {
        string details = Parts(state, target)[1].Trim();
        return char.ToUpper(details[0]) + details.Substring(1);
    }

    static string[] Parts(BusinessState state, int target) =>
        Loc.T($"{state.data.businessName}_up{target + 1}").Split(new[] { ':' }, 2);
}
