using UnityEngine;
using UnityEngine.UI;

// Вікно «Наближаються вибори» поверх будь-якої вкладки: картку вгорі «Бізнесів» легко не помітити.
// З'являється, коли можна балотуватися, і ще раз, коли гравець погодився й назбирав на фонд
public static class ElectionPopup
{
    private const float PICTURE_HEIGHT = 355f; // на всю ширину вікна

    // Раз на секунду. Чужих вікон і екранів не перекриваємо, а чекаємо, поки їх закриють
    public static void ShowIfTime()
    {
        var gm   = GameManager.Instance;
        var call = gm.Elections.CallFor(gm.OpenBranchCount, gm.dollars, GameManager.Now);
        if (call != ElectionCall.None && !IsBusy()) Show(call);
    }

    // Вікна й екрани поверх гри лежать прямо в Canvas і ловлять дотики, а спливні повідомлення ні
    static bool IsBusy()
    {
        var main = Object.FindFirstObjectByType<MainUI>();
        if (main == null || main.GetComponentInChildren<LaunchScreenUI>() != null ||
            main.GetComponentInChildren<Tutorial>() != null) return true;
        foreach (Transform child in UIFactory.MainCanvas())
            if (child.gameObject.activeSelf && !main.transform.IsChildOf(child) &&
                child.TryGetComponent<Image>(out var image) && image.raycastTarget) return true;
        return false;
    }

    static void Show(ElectionCall call)
    {
        var gm     = GameManager.Instance;
        int level  = Elections.LevelFor(gm.OpenBranchCount);
        bool ready = call == ElectionCall.Ready;
        bool rich  = gm.dollars >= Elections.MinFund(level);
        string fund = Loc.Dollars(Elections.MinFund(level));

        var panel = UIFactory.PopupFitted("ElectionPopup", out var root);
        if (panel == null) return;

        UIFactory.Picture(panel, ElectionTexts.Picture("hall_" + level), 0, PICTURE_HEIGHT);
        UIFactory.PopupTitle(panel, T("call_" + call.ToString().ToLowerInvariant()));
        Line(panel, T("run_" + level), Theme.Ink);
        Line(panel, T("reward_" + level), Theme.Positive);
        Line(panel, ready ? ElectionTexts.T("call_ready_text", fund)
            : ElectionTexts.T("call_fund", fund, Loc.Dollars(gm.dollars)), rich ? Theme.Ink : Theme.Alert);
        if (!ready) Line(panel, T("call_ask"), Theme.Ink);

        // Гроші могли змінитися, поки вікно було відкрите, тож дивимося на них ще раз
        var join = UIFactory.Button(panel, () =>
        {
            Object.Destroy(root);
            if (gm.dollars < Elections.MinFund(level)) { GetDollars(); return; }
            gm.AnswerElectionCall(true);
            ElectionScreenUI.Open();
        });
        join.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(join, T(rich ? "call_join" : "call_save"));

        var later = UIFactory.Button(panel, () =>
        {
            gm.AnswerElectionCall(false);
            Object.Destroy(root);
        });
        later.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(later, T(ready ? "call_later" : "call_no"));
        Line(panel, T("call_hint"), Theme.Muted, 28);
    }

    // Гравець хоче на вибори, та доларів бракує: веде до обміну, а коли назбирає, вікно покличе саме
    public static void GetDollars()
    {
        GameManager.Instance.AnswerElectionCall(true);
        Object.FindFirstObjectByType<MainUI>().ShowExchange();
    }

    static string T(string key) => ElectionTexts.T(key);

    static void Line(Transform panel, string text, Color color, float size = 34)
    {
        var line = UIFactory.PopupText(panel);
        line.fontSize = size;
        line.color    = color;
        line.text     = text;
    }
}
