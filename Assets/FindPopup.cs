using UnityEngine;

// Вікно знахідки: малюнок, жарт і що вона дає
public static class FindPopup
{
    private const float PICTURE_HEIGHT = 330f;

    public static Sprite Picture(Find find) => Resources.Load<Sprite>("Finds/" + find.id);

    public static string Factor(double factor) => "×" + factor.ToString("0.00");

    public static void ShowNew(Parcel parcel)
    {
        string note = Loc.T("finds_income", Factor(GameManager.Instance.Finds.Multiplier));
        if (parcel.completedSet) note = Loc.T("finds_set_complete") + "\n" + note;
        else if (GameManager.Instance.Finds.Copies(parcel.find) > 1) note = Loc.T("finds_again") + "\n" + note;
        Show(parcel.find, note, "finds_take");
    }

    // З колекції
    public static void ShowOwned(Find find) =>
        Show(find, Loc.T("finds_bonus", Finds.BONUS * 100 * GameManager.Instance.Finds.Copies(find)), "close");

    static void Show(Find find, string note, string button)
    {
        var panel = UIFactory.PopupFitted("FindPopup", out var root);
        if (panel == null) return;

        UIFactory.Picture(panel, Picture(find), 0, PICTURE_HEIGHT);
        UIFactory.PopupTitle(panel, Loc.T("find_" + find.id));
        UIFactory.PopupText(panel).text = Loc.T($"find_{find.id}_text");
        var bonus = UIFactory.PopupText(panel);
        bonus.font  = Theme.Bold;
        bonus.color = Theme.Positive;
        bonus.text  = note;

        var close = UIFactory.Button(panel, () => Object.Destroy(root));
        close.SetStyle(Theme.Earn);
        close.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(close, Loc.T(button));
    }
}
