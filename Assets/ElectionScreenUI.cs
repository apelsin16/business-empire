using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Вибори поверх усієї гри: рада, фонд, день кампанії, ефір, дебати, двір, компромат, підсумок і мандат.
// Після кожного кроку список будується заново зі збереженого стану
public class ElectionScreenUI : MonoBehaviour
{
    private const float HEADER_HEIGHT = 124f;
    private const float SCENE_RATIO   = 520f / 1024f;
    private const float SCENE_HEIGHT  = 470f; // на планшеті малюнок не ширший за це
    private const float DAY_CROP      = 0.8f; // у день кампанії малюнок нижчий, щоб усі дії були на екрані
    private const float FACE          = 130f;
    private const float RADIUS        = 34f;
    private const float PRICE_WIDTH   = 170f;

    private static readonly Color Right = Theme.Hex("#CFEBD9");
    private static readonly Color Wrong = Theme.Hex("#F8D5D8");
    private static readonly string[] Faces = { "olga", "did", "hanna" };
    private static readonly string[] Names = { "olga", "stepan", "hanna" };

    private static ElectionScreenUI _open;

    private TMP_Text _title;
    private TMP_Text _money;
    private RectTransform _safe;
    private RectTransform _list;
    private RectTransform _timer; // смужка часу на відповідь; null, коли відповідати не треба
    private float _timeLeft;
    private int _shownLevel;

    private static GameManager Game => GameManager.Instance;
    private static Elections Elections => GameManager.Instance.Elections;
    private static Campaign C => Elections.State.campaign;

    public static bool IsOpen => _open != null;

    public static void Open()
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null || _open != null) return;

        var root = UIFactory.Create("ElectionScreen", canvas, typeof(Image));
        UIFactory.Stretch(root);
        root.GetComponent<Image>().color = Theme.Sky;
        _open = root.gameObject.AddComponent<ElectionScreenUI>();
        _open.Build();
        _open.Show();
        Game.Events.Hold = true;
    }

    void OnDestroy()
    {
        if (Game != null) Game.Events.Hold = false;
    }

    void Update()
    {
        // Мандат може скінчитися, поки на нього дивляться
        if (_shownLevel != Elections.State.level) Show();
        if (_timer == null) return;

        _timeLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.1f); // згорнута гра часу не забирає
        UIFactory.SetFill(_timer, _timeLeft / Elections.QUIZ_SECONDS);
        if (_timeLeft <= 0) Do(() => Elections.AnswerQuestion(-1));
    }

    // ---- Побудова ----

    void Build()
    {
        _safe = UIFactory.Create("Safe", transform, typeof(SafeArea));

        var header = UIFactory.Create("Header", _safe, typeof(Image));
        UIFactory.Top(header, 0, HEADER_HEIGHT);
        header.offsetMin -= new Vector2(MainUI.BLEED, 0);
        header.offsetMax += new Vector2(MainUI.BLEED, MainUI.BLEED);
        header.GetComponent<Image>().color = Theme.Ink;

        var line = UIFactory.Line(_safe);
        UIFactory.Top(line, 14, HEADER_HEIGHT - 28, 36, UIFactory.LIST_PADDING);
        _title = UIFactory.Title(line, 50);
        _title.color = Color.white;
        UIFactory.ShrinkToFit(_title, 30);
        _money = UIFactory.Title(line, 42, UIFactory.AUTO);
        _money.color = Theme.Money;
        UIFactory.CloseButton(line, () => Destroy(gameObject), HEADER_HEIGHT - 28);

        var area = UIFactory.Create("List", _safe);
        UIFactory.Stretch(area);
        area.offsetMax = new Vector2(0, -HEADER_HEIGHT);
        _list = UIFactory.ScrollList(area);
        var layout = _list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 16;
    }

    void Show()
    {
        UIFactory.Clear(_list);
        _timer      = null;
        _shownLevel = Elections.State.level;
        if (!Elections.State.hasCampaign) ShowLobby();
        else
        {
            _title.text = T("day", C.day, Elections.DAYS);
            _money.text = $"<size=70%>{T("fund")}</size> {Fund(C.fund)}";
            switch (C.scene)
            {
                case CampaignScene.QuizIntro: ShowQuizIntro(); break;
                case CampaignScene.Quiz:      ShowQuiz();      break;
                case CampaignScene.Debate:    ShowDebate();    break;
                case CampaignScene.Yard:      ShowYard();      break;
                case CampaignScene.Dirt:      ShowDirt();      break;
                case CampaignScene.DirtEnd:   ShowDirtEnd();   break;
                case CampaignScene.Outcome:   ShowOutcome();   break;
                case CampaignScene.End:       ShowEnd();       break;
                default:                      ShowDay();       break;
            }
        }
        _list.anchoredPosition = Vector2.zero;
    }

    // Крок кампанії: зберігаємо одразу, щоб перезапуск не дав переграти невдачу
    void Do(Action step)
    {
        step();
        SaveSystem.Save();
        Show();
    }

    void Next()
    {
        Game.ContinueCampaign();
        Show();
    }

    // ---- До й після кампанії ----

    void ShowLobby()
    {
        var state = Elections.State;
        long now  = GameManager.Now;
        int  open = Game.OpenBranchCount;
        int  next = Elections.LevelFor(open);
        _title.text = T("title");
        _money.text = Loc.Dollars(Game.dollars);

        Scene("hall_" + (Elections.HasMandate ? state.level : Math.Max(1, next)));
        if (Elections.HasMandate)
        {
            var card = UIFactory.Card(_list);
            Heading(card, T("deputy_" + state.level));
            Note(card, T("reward_" + state.level), Theme.Ink);
            Note(card, T("mandate", Loc.Duration(state.mandateUntil - now)), Theme.Positive);
            ShowBoosts();
        }
        ShowPromises();

        if (Elections.CanRun(open, now)) ShowFund(next);
        else if (!Elections.HasMandate && now < state.retryAt)
            Heading(UIFactory.Card(_list), T("wait", Loc.Duration(state.retryAt - now)));
        ShowLadder(open);
    }

    void ShowFund(int level)
    {
        var card = UIFactory.Card(_list);
        Heading(card, T("run_" + level));
        Note(card, T("reward_" + level), Theme.Positive);
        Note(card, T("about", Elections.DAYS), Theme.Ink);
        if (Game.Events.State.schemes.Count > 0) Note(card, T("schemes"), Theme.Alert);
        if (Elections.BrokenPromises > 0) Note(card, T("broken", Elections.BrokenPromises), Theme.Alert);

        var fund = UIFactory.Card(_list);
        Heading(fund, T("fund_title"));
        Note(fund, T("fund_text"), Theme.Muted);
        for (int i = 0; i < Elections.Funds.Length; i++)
        {
            int units   = Elections.Funds[i];
            double cost = Elections.Dollars(level, units);
            var tile = Tile(fund, () => { if (Game.StartCampaign(units)) Show(); }, Game.dollars >= cost, Theme.Track);
            Caption(tile, T("fund_" + i), T($"fund_{i}_text"));
            Price(tile, Loc.Dollars(cost));
        }
        Note(fund, T("wallet", Loc.Dollars(Game.dollars)), Theme.Muted);
    }

    void ShowBoosts()
    {
        var state = Elections.State;
        if (Elections.BoostsLeft == 0 && state.boosted.Count == 0) return;
        var card = UIFactory.Card(_list);
        Heading(card, T("boost_title"));
        Note(card, Elections.BoostsLeft > 0 ? T("boost_left", Elections.BoostsLeft) : T("boost_all"), Theme.Muted);
        foreach (var branch in Game.branches)
        {
            if (!branch.IsOpen) continue;
            bool chosen = state.boosted.Contains(branch.data.branchNameKey);
            if (!chosen && Elections.BoostsLeft == 0) continue;
            UnityAction choose = null;
            if (!chosen) choose = () => { Game.BoostBranch(branch); Show(); };
            var tile = Tile(card, choose, true, chosen ? Right : Theme.Track);
            Caption(tile, branch.GetLocalizedName(), T("per_hour", Loc.Money(branch.IncomePerSecond * 3600)));
            var mark = Price(tile, T("branch_x2"));
            mark.color = chosen ? Theme.Positive : Theme.Accent;
        }
    }

    void ShowPromises()
    {
        var state = Elections.State;
        if (state.promises.Count == 0) return;
        var card = UIFactory.Card(_list);
        Heading(card, T("promises_title"));
        Note(card, T("promises_text", Elections.KEPT_BONUS, Elections.BROKEN_FINE), Theme.Muted);
        foreach (int request in state.promises)
        {
            int promise = request;
            bool kept = state.kept.Contains(request);
            UnityAction pay = null;
            if (!kept) pay = () => { if (Game.KeepPromise(promise)) Show(); };
            var tile = Tile(card, pay, kept || Game.dollars >= Elections.PromiseCost, kept ? Right : Theme.Track);
            Caption(tile, ElectionTexts.Current.requests[request].promise, T(Names[Elections.Person(request)]));
            Price(tile, kept ? T("done") : Loc.Dollars(Elections.PromiseCost));
        }
    }

    void ShowLadder(int open)
    {
        var card = UIFactory.Card(_list);
        Heading(card, T("ladder"));
        for (int level = 1; level <= Elections.LEVELS; level++)
        {
            bool reached = open >= Elections.Branches[level - 1];
            var name = UIFactory.Title(card, 34);
            name.text  = T("council_" + level);
            name.color = reached ? Theme.Accent : Theme.Ink;
            Note(card, T("reward_" + level) + (reached ? "" : ".\n" + T("need", Elections.Branches[level - 1])), Theme.Muted);
        }
    }

    // ---- День кампанії ----

    void ShowDay()
    {
        Scene("hall_" + C.level, DAY_CROP);
        Rating();

        var days = UIFactory.Card(_list);
        Note(days, T("today", T("day_" + (int)Elections.Today)),
            Elections.Today == DayKind.Normal ? Theme.Muted : Theme.Accent);
        Note(days, C.day == Elections.DAYS
            ? T("tomorrow", T("election_day"))
            : T("tomorrow", T("day_" + (int)Elections.Tomorrow)), Theme.Muted);

        foreach (ElectionAction action in Enum.GetValues(typeof(ElectionAction)))
            if (Elections.IsOffered(action)) ActionTile(action);
    }

    void ActionTile(ElectionAction action)
    {
        string key  = "act_" + action.ToString().ToLowerInvariant();
        int left    = Elections.Left(action);
        bool usable = Elections.Can(action);
        string text = left <= 0 ? T("used")
            : !usable ? T("poor")
            : action == ElectionAction.Wheat
                ? T("act_wheat_text", Math.Round(Elections.ScandalChance * 100), Elections.WHEAT_SCANDAL)
            : action == ElectionAction.Quiz ? T("act_quiz_text", Elections.QUIZ_SECONDS)
            : T(key + "_text");
        string name = T(action == ElectionAction.Project ? $"{key}_{C.level}" : key);
        if (left > 0 && !Elections.IsUnlimited(action)) name += $" <size=75%><color=#44587C>{T("left", left)}</color></size>";

        var tile = Tile(_list, () => Do(() => Elections.Do(action)), usable, Theme.Card);
        Caption(tile, name, text);
        int cost = Elections.Cost(action);
        Price(tile, (cost > 0 ? Fund(cost) + "\n" : "") +
            $"<size=80%><color=#17663A>{T("up_to", Elections.Gain(action))}</color></size>");
    }

    // ---- Ефір, дебати, двір ----

    void ShowQuizIntro()
    {
        Scene("interview");
        Talk("press", T("reporter"), T("quiz_intro", Elections.QUIZ_SECONDS));
        MainButton(T("quiz_start"), () => Do(Elections.StartAir));
    }

    void ShowQuiz()
    {
        var question = ElectionTexts.Current.questions[Elections.Item];
        Scene("interview");
        Rating();
        var card = UIFactory.Card(_list);
        Note(card, T("question", C.step + 1), Theme.Muted);
        if (!C.answered)
        {
            _timer    = UIFactory.Bar(card, Theme.Money, 12);
            _timeLeft = Elections.QUIZ_SECONDS;
            _timer.parent.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
        }
        Heading(card, question.text);

        for (int place = 0; place < 3; place++)
        {
            int option = Elections.Option(place);
            Option(question.answers[option], () => Do(() => Elections.AnswerQuestion(option)),
                option == 0 ? Right : option == C.pick ? Wrong : Theme.Card);
        }
        if (!C.answered) return;

        var result = UIFactory.Card(_list);
        Verdict(result, T(C.pick == 0 ? "right" : C.pick < 0 ? "timeout" : "wrong"), C.delta);
        Note(result, question.why, Theme.Ink);
        Note(result, question.source, Theme.Muted);
        MainButton(T("next"), Next);
    }

    void ShowDebate()
    {
        var debate = ElectionTexts.Current.debates[Elections.Item];
        Scene("debates");
        Rating();
        Talk("rival", $"{T("pykhatyi")}. {T("attack", C.step + 1)}", debate.text);
        for (int place = 0; place < 3; place++)
        {
            int option = Elections.Option(place);
            Option(debate.answers[option], () => Do(() => Elections.AnswerDebate(option)),
                option != C.pick ? Theme.Card : C.delta > 0 ? Right : Wrong);
        }
        if (!C.answered) return;

        var result = UIFactory.Card(_list);
        Verdict(result, "", C.delta);
        Note(result, debate.reactions[C.pick], Theme.Ink);
        MainButton(T("next"), Next);
    }

    void ShowYard()
    {
        int item   = Elections.Item;
        int person = Elections.Person(item);
        Scene(YardScene);
        Rating();
        Talk(Faces[person], $"{T(Names[person])}. {T("person", C.step + 1)}", ElectionTexts.Current.requests[item].text);
        if (C.answered)
        {
            var result = UIFactory.Card(_list);
            string key = ((YardAnswer)C.pick).ToString().ToLowerInvariant();
            Verdict(result, T(key), C.delta);
            Note(result, T(key + "_done"), Theme.Ink);
            MainButton(T("next"), Next);
            return;
        }

        Choice(YardAnswer.Promise, T("promise_text", Elections.YardGain(YardAnswer.Promise)), true);
        Choice(YardAnswer.Now, T("now_text", Elections.YardGain(YardAnswer.Now), Fund(Elections.YARD_COST)),
            C.fund >= Elections.YARD_COST);
        Choice(YardAnswer.Honest, $"+{Elections.YardGain(YardAnswer.Honest)}%", true);
    }

    void Choice(YardAnswer answer, string text, bool usable)
    {
        var tile = Tile(_list, () => Do(() => Elections.AnswerYard(answer)), usable, Theme.Card);
        Caption(tile, T(answer.ToString().ToLowerInvariant()), usable ? text : T("poor"));
    }

    // ---- Компромат ----

    void ShowDirt()
    {
        Scene("dirt");
        Rating();
        var card = UIFactory.Card(_list);
        Heading(card, T("dirt"));
        Note(card, T((C.schemes ? "dirt_s_" : "dirt_") + Elections.DirtNumber), Theme.Ink);

        bool rich = C.fund >= Elections.DIRT_PAY;
        DirtChoice(DirtAnswer.Pay, T("dirt_pay"), rich ? T("dirt_pay_text", Fund(Elections.DIRT_PAY)) : T("poor"), rich);
        DirtChoice(DirtAnswer.Deny, T("dirt_deny"), T(C.schemes ? "dirt_deny_bad" : "dirt_deny_good"), true);
        DirtChoice(DirtAnswer.Quiet, T("dirt_quiet"), $"−{Elections.DIRT_QUIET}%", true);
    }

    void DirtChoice(DirtAnswer answer, string name, string text, bool usable)
    {
        var tile = Tile(_list, () => Do(() => Elections.AnswerDirt(answer)), usable, Theme.Card);
        Caption(tile, name, text);
    }

    void ShowDirtEnd()
    {
        Scene("dirt");
        Rating();
        var card = UIFactory.Card(_list);
        Verdict(card, T("out_" + C.outcome), C.delta);
        Note(card, T($"out_{C.outcome}_text"), Theme.Ink);
        MainButton(T("back_to_work"), Next);
    }

    // ---- Підсумки ----

    static string YardScene => C.level == 1 ? "yard_1" : "yard_2";

    static string OutcomeScene()
    {
        switch (C.outcome)
        {
            case "wheat":   return "buckwheat";
            case "quiz":    return "interview";
            case "debate":  return "debates";
            case "project": return "project_" + C.level;
            case "poster":  return "posters";
            case "yard":
            case "walk":    return YardScene;
            default:        return C.outcome; // scandal, tv
        }
    }

    static string OutcomeText()
    {
        switch (C.outcome)
        {
            case "quiz":
                return T(C.sum >= Elections.Gain(ElectionAction.Quiz) ? "out_quiz_good" : C.sum > 0 ? "out_quiz_ok" : "out_quiz_bad");
            case "debate":
                return T(C.sum >= 10 ? "out_debate_good" : C.sum > 0 ? "out_debate_ok" : "out_debate_bad");
            case "yard":
                return C.promises.Count > 0 ? T("out_yard_promises", C.promises.Count) : T("out_yard_clean");
            case "project":
                return T("out_project_" + C.level);
            default:
                return T($"out_{C.outcome}_text");
        }
    }

    void ShowOutcome()
    {
        Scene(OutcomeScene());
        Rating();
        var card = UIFactory.Card(_list);
        Verdict(card, T("out_" + C.outcome), C.delta);
        Note(card, OutcomeText(), Theme.Ink);

        Talk("rival", T("meanwhile", C.nightGain), ElectionTexts.Current.rival[C.moves[C.day - 1]]);
        MainButton(C.day < Elections.DAYS ? T("next_day", C.day + 1) : T("count"), Next);
    }

    void ShowEnd()
    {
        _title.text = T("election_day");
        _money.text = Loc.Dollars(Game.dollars);
        Scene((C.won ? "win_" : "lose_") + C.level);
        Rating();
        var card = UIFactory.Card(_list);
        Heading(card, T(C.won ? "won" : "lost"));
        Note(card, C.won ? T("won_text", C.you, Elections.MANDATE_DAYS) : T("lost_text", C.you), Theme.Ink);
        if (C.won) Note(card, T("reward_" + C.level), Theme.Positive);
        if (C.refund > 0) Note(card, T("refund", Loc.Dollars(C.refund)), Theme.Muted);
        MainButton(T(C.won ? "to_mandate" : "next"), Next);
    }

    // ---- Елементи ----

    static string T(string key) => ElectionTexts.T(key);
    static string T(string key, params object[] args) => ElectionTexts.T(key, args);

    static string Fund(int units) => Loc.Dollars(Elections.Dollars(C.level, units));

    // crop: яку частину висоти малюнка видно, зрізаємо верх
    void Scene(string name, float crop = 1)
    {
        // Список ще не має розміру в кадрі, коли його створено, тож рахуємо від екрана
        var canvas  = (RectTransform)UIFactory.MainCanvas();
        float width = canvas.rect.width * (_safe.anchorMax.x - _safe.anchorMin.x) - 2 * UIFactory.LIST_PADDING;
        float height = Mathf.Min(width * SCENE_RATIO, SCENE_HEIGHT);

        var place = UIFactory.Create("Scene", _list, typeof(LayoutElement));
        place.GetComponent<LayoutElement>().minHeight = height * crop;
        var frame = UIFactory.Create("Frame", place, typeof(Image), typeof(Mask));
        frame.sizeDelta = new Vector2(height / SCENE_RATIO, height * crop);
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, RADIUS);
        var picture = UIFactory.Create("Picture", frame, typeof(Image));
        UIFactory.Bottom(picture, 0, height);
        picture.GetComponent<Image>().sprite = ElectionTexts.Picture(name);
        picture.GetComponent<Image>().raycastTarget = false;
    }

    // Ви зліва, суперник справа, між ними ті, хто вагається; риска посередині: 50%
    void Rating()
    {
        var card = UIFactory.Card(_list);
        var names = UIFactory.Line(card);
        Share(names, $"{T("you")} <b>{C.you}%</b>", Theme.Accent, TextAlignmentOptions.MidlineLeft);
        Share(names, $"{T("undecided")} {100 - C.you - C.rival}%", Theme.Muted, TextAlignmentOptions.Midline);
        Share(names, $"{T("rival")} <b>{C.rival}%</b>", Theme.Alert, TextAlignmentOptions.MidlineRight);

        var you   = UIFactory.Bar(card, Theme.Accent, 18);
        var track = you.parent;
        track.gameObject.AddComponent<LayoutElement>().minHeight = 40;
        UIFactory.SetFill(you, C.you / 100.0);
        var rival = UIFactory.Create("Rival", track, typeof(Image));
        UIFactory.Stretch(rival);
        rival.anchorMin = new Vector2(1 - C.rival / 100f, 0);
        rival.GetComponent<Image>().color = Theme.Alert;
        var half = UIFactory.Create("Half", track, typeof(Image));
        UIFactory.Stretch(half);
        half.anchorMin = new Vector2(0.5f, 0);
        half.anchorMax = new Vector2(0.5f, 1);
        half.offsetMin = new Vector2(-3, 0);
        half.offsetMax = new Vector2(3, 0);
        half.GetComponent<Image>().color = Theme.Ink;
    }

    static void Share(Transform line, string value, Color color, TextAlignmentOptions alignment)
    {
        var text = UIFactory.Text(line, 32);
        text.alignment = alignment;
        text.color     = color;
        text.text      = value;
        UIFactory.ShrinkToFit(text, 22);
    }

    void Talk(string face, string name, string words)
    {
        var card = UIFactory.Card(_list);
        var line = UIFactory.Line(card);
        UIFactory.Picture(line, ElectionTexts.Picture("face_" + face), FACE, FACE);
        var stack = UIFactory.Create("Words", line, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        stack.GetComponent<LayoutElement>().preferredWidth = 0;
        stack.GetComponent<LayoutElement>().flexibleWidth  = 1;
        stack.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        stack.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        stack.GetComponent<VerticalLayoutGroup>().spacing = 6;
        Note(stack, name, Theme.Muted);
        UIFactory.Text(stack, 36).text = words;
    }

    static void Heading(Transform card, string text) => UIFactory.Title(card, 41).text = text;

    static void Note(Transform card, string text, Color color)
    {
        var note = UIFactory.Text(card, 32);
        note.color = color;
        note.text  = text;
    }

    static void Verdict(Transform card, string name, int delta)
    {
        string change = delta == 0 ? T("no_change") : delta > 0 ? $"+{delta}%" : $"−{-delta}%";
        var text = UIFactory.Title(card, 41);
        string color = delta > 0 ? "17663A" : delta < 0 ? "C9202F" : "44587C";
        text.text = (name == "" ? "" : name + "  ") + $"<color=#{color}>{change}</color>";
    }

    // Рядок, на який натискають; висота за текстом
    static RectTransform Tile(Transform parent, UnityAction onClick, bool usable, Color color)
    {
        var tile = UIFactory.Create("Tile", parent, typeof(Image), typeof(HorizontalLayoutGroup), typeof(CanvasGroup));
        UIFactory.Round(tile.GetComponent<Image>(), color, RADIUS);
        var layout = tile.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)UIFactory.ROW_PADDING, (int)UIFactory.ROW_PADDING, 18, 20);
        layout.spacing = 20;
        layout.childForceExpandWidth = false;
        if (onClick == null) return tile;

        var button = tile.gameObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);
        button.interactable = usable;
        tile.GetComponent<CanvasGroup>().alpha = usable ? 1 : 0.55f;
        return tile;
    }

    static void Caption(Transform tile, string name, string text)
    {
        var caption = UIFactory.Caption(tile, name);
        caption.fontSize = 29;
        caption.text     = text;
    }

    static TMP_Text Price(Transform tile, string text)
    {
        var price = UIFactory.Title(tile, 34, PRICE_WIDTH);
        price.alignment = TextAlignmentOptions.MidlineRight;
        price.color     = Theme.Accent;
        price.text      = text;
        return price;
    }

    // Відповідь; після вибору вона лише показує колір
    void Option(string text, UnityAction onClick, Color answered)
    {
        bool open = !C.answered;
        var tile = Tile(_list, open ? onClick : null, true, open ? Theme.Card : answered);
        tile.GetComponent<HorizontalLayoutGroup>().padding.top = tile.GetComponent<HorizontalLayoutGroup>().padding.bottom = 26;
        UIFactory.Text(tile, 35).text = text;
    }

    void MainButton(string text, UnityAction onClick)
    {
        var button = UIFactory.Button(_list, onClick);
        button.SetFont(Theme.Bold, 40);
        UIFactory.SetLabel(button, text);
    }
}
