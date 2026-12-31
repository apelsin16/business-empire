using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Сесія ради поверх екрана виборів: проєкт, частка «на депутатів», бюджет із живим підрахунком голосів,
// голосування, подія, що стало з проєктом, викриття й підсумок мандата
public class CouncilScreenUI : StoryScreenUI
{
    private const float METER = 30f;

    private static readonly string[] Faces = { "olga", "hanna", "did" };
    private static readonly string[] Names = { "olga", "hanna", "stepan" };

    private static CouncilScreenUI _open;

    private Action _onClose;
    private readonly List<Action> _refresh = new List<Action>(); // що оновити, поки рухають повзунки

    private static GameManager Game => GameManager.Instance;
    private static Council Council => GameManager.Instance.Council;
    private static CouncilState S => Council.State;
    private static CouncilTexts.Project Project => CouncilTexts.Current.projects[S.project];
    private static CouncilTexts.Happening Happening => CouncilTexts.Current.events[S.events[S.held]];
    private static bool IsParliament => S.level == Elections.LEVELS;
    private static bool IsNabu => S.level > 2; // депутатів сільських і міських рад НАБУ не розслідує

    public static void Open(Action onClose)
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null || _open != null || !S.hasSession) return;
        _open = Create<CouncilScreenUI>("CouncilScreen", canvas);
        _open._onClose = onClose;
        _open.Show();
    }

    protected override void Close()
    {
        base.Close();
        if (ElectionScreenUI.IsOpen) _onClose?.Invoke();
    }

    void Show()
    {
        UIFactory.Clear(_list);
        _refresh.Clear();
        _title.text = S.scene == CouncilScene.End ? T("title") : T("number", Council.Number, Council.SESSIONS);
        _money.text = Loc.Dollars(Game.dollars);
        switch (S.scene)
        {
            case CouncilScene.Agenda:   ShowAgenda();   break;
            case CouncilScene.Projects: ShowProjects(); break;
            case CouncilScene.Share:    ShowShare();    break;
            case CouncilScene.Budget:   ShowBudget();   break;
            case CouncilScene.Vote:     ShowVote();     break;
            case CouncilScene.Event:    ShowEvent();    break;
            case CouncilScene.Later:    ShowLater();    break;
            case CouncilScene.Case:     ShowCase();     break;
            case CouncilScene.CaseEnd:  ShowCaseEnd();  break;
            default:                    ShowEnd();      break;
        }
        _list.anchoredPosition = Vector2.zero;
    }

    void Next()
    {
        Game.ContinueCouncil();
        if (S.hasSession) Show();
        else Close();
    }

    // Крок, який вибрали без кнопки «Далі»
    void Do(Action step)
    {
        step();
        SaveSystem.Save();
        Show();
    }

    // ---- Порядок денний ----

    void ShowAgenda()
    {
        Scene(ElectionTexts.Picture("hall_" + S.level));
        Rating();
        States(T("agenda"), null);

        int worst = 0;
        for (int i = 1; i < Council.AREAS; i++) if (S.areas[i] < S.areas[worst]) worst = i;
        int mood = S.areas[worst] >= Council.GOOD ? 2 : S.areas[worst] >= Council.POOR ? 1 : 0;
        Talk(Face(Faces[worst]), ElectionTexts.T(Names[worst]), T($"talk_{worst}_{mood}"));

        var forecast = UIFactory.Card(_list);
        Heading(forecast, T("forecast"));
        Note(forecast, ForecastText(), Theme.Ink);
        if (S.carry > 0) Note(forecast, T("carry", S.carry), Theme.Positive);
        MainButton(T("propose"), Next);
    }

    static string ForecastText() =>
        T("forecast_text", Happening.forecast, Math.Round(Council.Event.chance * 100), Council.Event.cost);

    void ShowProjects()
    {
        Scene(CouncilTexts.Picture("session"));
        Rating();
        Heading(UIFactory.Card(_list), T("projects"));
        foreach (int offered in S.offer)
        {
            int project = offered;
            var text = CouncilTexts.Current.projects[project];
            int area = (int)Council.AreaOf(project);
            var tile = Tile(_list, () => Do(() => Council.Choose(project)), true, Theme.Card);
            Caption(tile, text.name, $"{text.text}. {T("area_" + area)}: {T("of_100", S.areas[area])}");
        }
    }

    void ShowShare()
    {
        Scene(CouncilTexts.Picture("share"));
        Rating();
        var card = UIFactory.Card(_list);
        Heading(card, T("share"));
        Note(card, T("share_text", Project.name, Loc.Dollars(Game.CouncilDollars(Council.PROJECT))), Theme.Ink);
        foreach (int offered in Council.Shares)
        {
            int share = offered;
            string text = share == 0 ? T("share_0_text")
                : T($"share_{share}_text", Loc.Dollars(Game.CouncilDollars(Council.Kickback(share))));
            int risk = Council.Risk(share);
            if (share > 0) text += $"\n<color=#C9202F>{T("risk", risk)}</color>";
            else if (S.earned > 0) text += $"\n{T("risk", risk)}";
            var tile = Tile(_list, () => Do(() => Council.SetShare(share)), true, Theme.Card);
            Caption(tile, share == 0 ? T("share_0") : share + "%", text);
        }
    }

    // ---- Бюджет ----

    void ShowBudget()
    {
        for (int i = 0; i < Council.AREAS; i++) AreaSlider((CouncilArea)i);

        var reserve = UIFactory.Card(_list);
        var left = UIFactory.Pair(reserve, 38, T("reserve"), true);
        left.color = Theme.Accent;
        var line = UIFactory.Line(reserve);
        Small(line, ForecastText());
        var enough = UIFactory.Title(line, 30, UIFactory.AUTO);
        _refresh.Add(() =>
        {
            bool covered = Council.Reserve >= Council.Event.cost;
            left.text    = Council.Reserve + "%";
            enough.text  = T(covered ? "enough" : "short");
            enough.color = covered ? Theme.Positive : Theme.Alert;
        });

        Factions();
        Refresh();
        MainButton(T("vote"), Next);
        var change = Tile(_list, () => Do(Council.Reconsider), true, Theme.Card);
        Caption(change, T("change"), T("project_share", Project.name, S.share));
        Note(UIFactory.Card(_list), T("budget_text"), Theme.Muted);
    }

    void Refresh()
    {
        foreach (var refresh in _refresh) refresh();
    }

    void AreaSlider(CouncilArea area)
    {
        int index = (int)area;
        var card = UIFactory.Card(_list);
        card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset((int)UIFactory.ROW_PADDING, (int)UIFactory.ROW_PADDING, 18, 20);
        card.GetComponent<VerticalLayoutGroup>().spacing = 4;
        var percent = UIFactory.Pair(card, 38, T("area_" + index), true);
        percent.color = Theme.Accent;

        // Повзунок рухається кроками по 5%, далі вільних грошей не йде
        Stepper(card, 0, Council.Total / Council.STEP, () => S.plan[index] / Council.STEP, step =>
        {
            Council.SetPlan(area, step * Council.STEP);
            Refresh();
        });

        var line  = UIFactory.Line(card);
        var state = Small(line, "");
        var mood  = UIFactory.Title(line, 30, UIFactory.AUTO);
        _refresh.Add(() =>
        {
            int after = Council.After(area), change = Council.Mood(after);
            percent.text = S.plan[index] + "%";
            state.text   = T(Council.AreaOf(S.project) == area ? "state_project" : "state", S.areas[index], after);
            mood.text    = change == 0 ? T("mood_0") : T("mood", Signed(change));
            mood.color   = change > 0 ? Theme.Positive : change < 0 ? Theme.Alert : Theme.Muted;
        });
    }

    static TMP_Text Small(Transform line, string words)
    {
        var text = UIFactory.Text(line, 30);
        text.color = Theme.Muted;
        text.text  = words;
        return text;
    }

    void Factions()
    {
        var card = UIFactory.Card(_list);
        card.GetComponent<Image>().color = Theme.Ink;
        card.GetComponent<VerticalLayoutGroup>().spacing = 12;
        for (int i = 0; i < Council.Factions; i++)
        {
            int faction = i;
            var line = UIFactory.Line(card);
            var name = UIFactory.Text(line, 32);
            name.color = Color.white;
            var vote = UIFactory.Title(line, 32, UIFactory.AUTO);
            _refresh.Add(() =>
            {
                var now = Council.Faction(faction);
                name.text = $"{T("faction_" + faction)}\n<size=88%><color=#C5D5EE>{Reason(now)}</color></size>";
                vote.text = $"{now.seats} {Colored(T(now.yes ? "yes" : "no"), now.yes)}";
                vote.color = Color.white;
            });
        }
        var total  = UIFactory.Pair(card, 36, "", true);
        var needed = total.transform.parent.GetChild(0).GetComponent<TMP_Text>();
        needed.color = Color.white;
        _refresh.Add(() =>
        {
            int votes = Council.Votes, short_ = Council.Majority - votes;
            needed.text = T("votes", votes, Council.Majority);
            total.text  = Colored(short_ <= 0 ? T("votes_enough") : T("votes_short", short_), short_ <= 0);
        });
    }

    static string Colored(string text, bool good) => $"<color=#{(good ? "8BE59A" : "FF9D9D")}>{text}</color>";

    static string Reason(FactionVote vote) => vote.reason == VoteReason.Wish
        ? T("why_wish", T("area_" + (int)vote.area), vote.percent)
        : T("why_" + vote.reason.ToString().ToLowerInvariant());

    // ---- Голосування й наслідки ----

    void ShowVote()
    {
        Scene(CouncilTexts.Picture(S.passed ? "vote_yes" : "vote_no"));
        Rating();
        var card = UIFactory.Card(_list);
        Verdict(card, S.passed
            ? T("passed", S.votes, Council.AllSeats - S.votes)
            : T("rejected", S.votes, Council.Majority));
        Note(card, S.passed ? T("passed_text", Project.name) : T("rejected_text", Council.FALLBACK), Theme.Ink);
        if (S.gained > 0) Note(card, T("gained", Loc.Dollars(Game.CouncilDollars(S.gained))), Theme.Accent);
        States(null, S.before);
        Talk(Face("rival"), ElectionTexts.T("pykhatyi"), T(S.passed ? "rival_" + S.share : "rival_no"));
        MainButton(T("what_next"), Next);
        ShowFact((IsParliament ? "state_" : "local_") + (S.passed ? S.held.ToString() : "no"));
    }

    void ShowEvent()
    {
        var picture = S.struck ? Council.Event.picture : "calm";
        Scene(CouncilTexts.Picture(picture));
        Rating();
        var card = UIFactory.Card(_list);
        string title = S.struck ? Happening.title : Happening.missTitle;
        if (S.change != 0) Verdict(card, title);
        else Heading(card, title);
        Note(card, S.struck ? Happening.text : Happening.missText, Theme.Ink);

        var reserve = UIFactory.Card(_list);
        Heading(reserve, T("reserve"));
        Note(reserve, !S.struck ? T("reserve_unused", S.reserve)
            : S.missing > 0 ? T("reserve_short", Council.Event.cost, S.reserve, T("area_" + (int)Council.Event.area))
            : T("reserve_enough", Council.Event.cost, S.reserve), Theme.Ink);
        if (S.carry > 0 && Council.Number < Council.SESSIONS) Note(reserve, T("carry_next", S.carry), Theme.Positive);
        MainButton(S.passed ? T("winter") : Finish(), Next);
    }

    // Напис на кнопці, якою закінчують сесію
    static string Finish() => T(Council.Number < Council.SESSIONS ? "close" : "to_summary");

    void ShowLater()
    {
        int share  = Array.IndexOf(Council.Shares, S.share);
        var result = Project.results[share];
        string[] places = { "road", "school", "med" };
        Scene(CouncilTexts.Picture(places[(int)Council.AreaOf(S.project)] + S.share));
        Rating();
        var card = UIFactory.Card(_list);
        Note(card, T("project_share", Project.name, S.share), Theme.Muted);
        Verdict(card, result.title);
        Note(card, result.text, Theme.Ink);
        MainButton(S.caught ? T("knock") : Finish(), Next);
        if (Council.IsAsphalt(S.project)) ShowFact("asphalt");
    }

    // ---- Викриття ----

    void ShowCase()
    {
        string who = IsNabu ? "nabu" : "press";
        double debt = Game.CouncilDollars(S.earned);
        Scene(CouncilTexts.Picture(who));
        Rating();
        var card = UIFactory.Card(_list);
        Heading(card, T("case_" + who));
        Note(card, T($"case_{who}_text"), Theme.Ink);
        Note(card, T("case_sum", Loc.Dollars(debt)), Theme.Alert);

        bool rich = Game.dollars >= debt;
        Answer(CaseAnswer.Return, T(rich ? "return_text" : "return_poor", Loc.Dollars(debt), Council.RETURN_LOSS), rich);
        Answer(CaseAnswer.Deny, T("deny_text", Math.Round(Council.DENY_CHANCE * 100), Council.DENY_LOSS), true);
        Answer(CaseAnswer.Blame, T("blame_text", Council.BLAME_LOSS), true);
        ShowFact("bribe");
    }

    void Answer(CaseAnswer answer, string text, bool usable)
    {
        var tile = Tile(_list, () => { if (Game.AnswerCouncilCase(answer)) Show(); }, usable, Theme.Card);
        Caption(tile, T(answer.ToString().ToLowerInvariant()), text);
    }

    void ShowCaseEnd()
    {
        string end = S.answer == CaseAnswer.Return ? "end_return"
            : S.answer == CaseAnswer.Blame ? "end_blame"
            : S.believed ? "end_believed" : "end_doubted";
        Scene(CouncilTexts.Picture(IsNabu ? "nabu" : "press"));
        Rating();
        var card = UIFactory.Card(_list);
        Verdict(card, T(end));
        Note(card, T(end + "_text"), Theme.Ink);
        MainButton(Finish(), Next);
        if (IsNabu) ShowFact("nabu");
    }

    // ---- Підсумок мандата ----

    void ShowEnd()
    {
        bool good = S.rating >= S.start, paid = S.earned > 0;
        bool took = S.shares.Exists(share => share > 0);
        Scene(S.lost ? CouncilTexts.Picture("out") : ElectionTexts.Picture((good ? "win_" : "lose_") + S.level));
        Rating();
        string end = S.lost ? "sum_lost" : paid ? good ? "sum_plus" : "sum_rich"
            : took ? "sum_returned" : good ? "sum_good" : "sum_weak";
        var card = UIFactory.Card(_list);
        Heading(card, T(end));
        Note(card, T(end + "_text"), Theme.Ink);

        var sum = UIFactory.Card(_list);
        UIFactory.Pair(sum, 34, T("sum_rating"), true).text = $"{S.start}% → {S.rating}%";
        UIFactory.Pair(sum, 34, T("sum_earned"), true).text = Loc.Dollars(Game.CouncilDollars(S.earned));
        if (S.lost) Note(sum, T("start_lost"), Theme.Alert);
        else
        {
            var start = UIFactory.Pair(sum, 34, T("sum_start"), true);
            start.text  = Signed(Council.StartBonus);
            start.color = Council.StartBonus < 0 ? Theme.Alert : Theme.Positive;
        }

        if (S.built.Count > 0)
        {
            var left = UIFactory.Card(_list);
            Heading(left, T("left_behind"));
            for (int i = 0; i < S.built.Count; i++)
            {
                var project = CouncilTexts.Current.projects[S.built[i]];
                Note(left, T("project_share", project.name, S.shares[i]), Theme.Muted);
                Note(left, project.results[Array.IndexOf(Council.Shares, S.shares[i])].title, Theme.Ink);
            }
        }
        MainButton(T("done"), Next);
    }

    // ---- Елементи ----

    static string T(string key) => CouncilTexts.T(key);
    static string T(string key, params object[] args) => CouncilTexts.T(key, args);

    static Sprite Face(string name) => ElectionTexts.Picture("face_" + name);

    static string Signed(int percent) => (percent > 0 ? "+" : percent < 0 ? "−" : "") + Math.Abs(percent) + "%";

    // Заголовок і поруч зміна рейтингу
    static void Verdict(Transform card, string name)
    {
        string color = S.change > 0 ? "17663A" : S.change < 0 ? "C9202F" : "44587C";
        Heading(card, $"{name}  <color=#{color}>{Signed(S.change)}</color>");
    }

    void ShowFact(string key)
    {
        var fact = CouncilTexts.Current.facts.Find(f => f.key == key);
        var card = UIFactory.Card(_list);
        Note(card, $"<color=#17663A>{T("fact")}</color> {fact.text}", Theme.Ink);
        Note(card, fact.source, Theme.Muted);
    }

    void Rating()
    {
        var line = UIFactory.Line(UIFactory.Card(_list));
        UIFactory.Text(line, 34, UIFactory.AUTO).text = T("rating");
        Meter(line, S.rating, S.rating < Council.POOR ? Theme.Alert : Theme.Accent);
        UIFactory.Title(line, 38, UIFactory.AUTO).text = S.rating + "%";
    }

    // Стан сфер; before: показати ще й зміну
    void States(string title, List<int> before)
    {
        var card = UIFactory.Card(_list);
        if (title != null) Heading(card, title);
        for (int i = 0; i < Council.AREAS; i++)
        {
            int state = S.areas[i];
            var line = UIFactory.Line(card);
            var name = UIFactory.Text(line, 34, 230);
            name.text = T("area_" + i);
            UIFactory.ShrinkToFit(name, 24); // німецькі «Krankenhäuser» довші
            Meter(line, state, state >= Council.GOOD ? Theme.Positive : state < Council.POOR ? Theme.Alert : Theme.Money);
            var number = UIFactory.Title(line, 32, 170);
            number.alignment = TextAlignmentOptions.MidlineRight;
            UIFactory.ShrinkToFit(number, 24);
            int change = before == null ? 0 : state - before[i];
            number.text = before == null ? T("of_100", state)
                : change == 0 ? state.ToString()
                : $"{state} <color=#{(change > 0 ? "17663A" : "C9202F")}>{Signed(change).TrimEnd('%')}</color>";
        }
    }

    static void Meter(Transform line, int percent, Color color)
    {
        var place = UIFactory.Create("Meter", line, typeof(LayoutElement));
        place.GetComponent<LayoutElement>().flexibleWidth = 1;
        place.GetComponent<LayoutElement>().minHeight = METER;
        var fill  = UIFactory.Bar(place, color, METER / 2);
        var track = (RectTransform)fill.parent;
        track.anchorMin = new Vector2(0, 0.5f);
        track.anchorMax = new Vector2(1, 0.5f);
        track.sizeDelta = new Vector2(0, METER);
        UIFactory.SetFill(fill, percent / 100.0);
    }
}
