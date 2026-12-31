using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Нацбанк поверх екрана виборів: посада, новина кварталу, рішення з живим прогнозом, результат і підсумок
public class BankScreenUI : StoryScreenUI
{
    private const float CHART_HEIGHT  = 300f;
    private const float ADVICE_HEIGHT = 96f; // два рядки, щоб повзунок не стрибав під пальцем
    private const float CONTROL       = 88f;
    private const float KNOB          = 56f;

    private static readonly Color Good = Theme.Positive;
    private static readonly Color Bad  = Theme.Alert;
    // Хто каже репліку voice_0 … voice_8
    private static readonly string[] Speakers = { "did", "olga", "hanna", "hanna", "did", "olga", "hanna", "olga", "press" };

    private static BankScreenUI _open;

    private Action _onClose;
    private bool _leaving; // перше торкання кнопки «Піти» лише перепитує

    // Те, що змінюється, поки рухають повзунок
    private BankChart _chart;
    private TMP_Text _rate;
    private TMP_Text _advice;
    private readonly List<(TMP_Text text, Func<Economy, double> value, string format)> _next =
        new List<(TMP_Text, Func<Economy, double>, string)>();

    private static GameManager Game => GameManager.Instance;
    private static NationalBank Bank => GameManager.Instance.Bank;
    private static BankTerm Term => Bank.State.term;

    public static void Open(Action onClose)
    {
        var canvas = UIFactory.MainCanvas();
        if (canvas == null || _open != null) return;
        _open = Create<BankScreenUI>("BankScreen", canvas);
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
        _chart  = null;
        _advice = null;
        _next.Clear();
        if (!Bank.State.hasTerm) ShowLobby();
        else
        {
            bool done = Term.scene == BankScene.Result || Term.scene == BankScene.End;
            _title.text = Term.scene == BankScene.End ? T("summary") : T("quarter", done ? Bank.Turn : Bank.Turn + 1, Bank.Limit);
            _money.text = $"<size=70%>{T("rate")}</size> {Percent(Bank.Now.rate, "0")}";
            switch (Term.scene)
            {
                case BankScene.News:     ShowNews();     break;
                case BankScene.Decision: ShowDecision(); break;
                case BankScene.Result:   ShowResult();   break;
                default:                 ShowEnd();      break;
            }
        }
        _list.anchoredPosition = Vector2.zero;
        _leaving = false;
    }

    void Next()
    {
        Game.ContinueBank();
        Show();
    }

    // ---- Посада ----

    void ShowLobby()
    {
        _title.text = T("title");
        _money.text = "";
        Scene(BankTexts.Picture("bank"));

        var card = UIFactory.Card(_list);
        if (!Bank.IsOffered(Game.Elections))
        {
            Heading(card, T("done"));
            Note(card, T("done_text"), Theme.Ink);
            return;
        }
        Heading(card, T("offer"));
        Note(card, T("about"), Theme.Ink);
        Note(card, T("free"), Good);

        for (int post = 1; post <= NationalBank.POSTS; post++)
        {
            if (!Bank.CanTake(post, Game.Elections)) continue;
            int chosen = post;
            var tile = Tile(_list, () => { Game.TakeBank(chosen); Show(); }, true, Theme.Card);
            Caption(tile, T("post_" + post), T($"post_{post}_text", NationalBank.Turns[post - 1]));
            Price(tile, T("up_to", Whole(NationalBank.FullBonus[post - 1])));
        }
        Note(UIFactory.Card(_list), T("reward_text", BranchNames(), NationalBank.BONUS_DAYS), Theme.Muted);
        AdviserSwitch();
    }

    void AdviserSwitch()
    {
        var tile = Tile(_list, () =>
        {
            Bank.State.adviserOff = !Bank.State.adviserOff;
            SaveSystem.Save();
            Show();
        }, true, Theme.Card);
        UIFactory.Picture(tile, BankTexts.Picture("face_adviser"), 84, 84);
        Caption(tile, T("adviser"), T("adviser_text"));
        var state = Price(tile, T(Bank.State.adviserOff ? "off" : "on"));
        state.color = Bank.State.adviserOff ? Theme.Muted : Good;
    }

    // ---- Новина кварталу ----

    void ShowNews()
    {
        var card = BankTexts.Current.cards[Bank.Card];
        Scene(BankTexts.Picture(card.picture));
        var news = UIFactory.Card(_list);
        Heading(news, card.title);
        string text = string.Format(card.text, Number(Bank.Now.prices), Bank.Limit / 4);
        if (card.who == "") Note(news, text, Theme.Ink);
        else Talk(ElectionTexts.Picture("face_" + card.who), T("who_" + card.who), text);
        string effect = Effect(Bank.News);
        if (effect != "") Note(news, effect, Theme.Accent);

        if (Bank.IsRequest)
        {
            if (!Bank.State.adviserOff) Adviser(T("advice_request"));
            Answer(1, "give");
            Answer(0.5, "half");
            Answer(0, "refuse");
        }
        else MainButton(T("decide"), Next);

        var fact = UIFactory.Card(_list);
        Note(fact, $"<color=#17663A>{T("fact")}</color> {card.fact}", Theme.Ink);
        if (card.source != "") Note(fact, card.source, Theme.Muted);

        var leave = Tile(_list, Leave, true, Theme.Sky);
        Caption(leave, T(_leaving ? "leave_sure" : "leave"), T("leave_text"));
    }

    void Leave()
    {
        if (!_leaving)
        {
            float place = _list.anchoredPosition.y;
            _leaving = true;
            UIFactory.Clear(_list);
            ShowNews();
            _list.anchoredPosition = new Vector2(0, place);
            return;
        }
        Bank.Resign();
        SaveSystem.Save();
        Show();
    }

    void Answer(double money, string key)
    {
        var tile = Tile(_list, () =>
        {
            Bank.AnswerRequest(money);
            SaveSystem.Save();
            Show();
        }, true, Theme.Card);
        Caption(tile, T(key), T(key + "_text"));
    }

    static string Effect(BankShock shock)
    {
        var parts = new List<string>();
        if (shock.prices != 0) parts.Add(T("effect_prices", Signed(shock.prices)));
        if (shock.demand != 0) parts.Add(T(shock.demand > 0 ? "effect_demand_up" : "effect_demand_down"));
        if (shock.dollar != 0) parts.Add(T("effect_dollar", Signed(shock.dollar)));
        if (shock.reserves != 0) parts.Add(T("effect_reserves", Signed(shock.reserves, "0")));
        return parts.Count == 0 ? "" : T("effect", string.Join(", ", parts));
    }

    // ---- Рішення ----

    void ShowDecision()
    {
        if (Term.guided && Bank.Turn < (Term.post == NationalBank.HEAD ? 3 : 2))
            Note(UIFactory.Card(_list), T("guide_" + Bank.Turn), Theme.Ink);
        Indicators(true);
        Chart(true);
        if (!Bank.State.adviserOff)
        {
            _advice = Adviser("");
            _advice.GetComponent<LayoutElement>().minHeight = ADVICE_HEIGHT;
        }

        var rate = UIFactory.Card(_list);
        _rate = UIFactory.Pair(rate, 38, T("rate_name"), true);
        _rate.color = Theme.Accent;
        RateSlider(rate);

        if (Bank.HasMoney)
        {
            var money = UIFactory.Card(_list);
            if (Bank.IsRequest)
                UIFactory.Pair(money, 36, T("for_government"), true).text = Signed(Term.choice.money * 100, "0");
            else Choices(money, T("money"), NationalBank.MoneyChoices, 100, () => Term.choice.money, Bank.SetMoney);
        }
        if (Bank.HasReserves)
            Choices(UIFactory.Card(_list), T("sell"), NationalBank.SellChoices, 1, () => Term.choice.sell, Bank.SetSell);

        Refresh();
        MainButton(T("approve"), Next);
        AdviserSwitch();
    }

    // Прогноз і порада йдуть за вибором одразу
    void Refresh()
    {
        var forecast = Bank.Forecast();
        _rate.text = Percent(Term.choice.rate, "0");
        _chart.Show(Term.history, forecast, Bank.Limit);
        foreach (var (text, value, format) in _next) text.text = T("will_be", Number(value(forecast[0]), format));
        if (_advice != null) _advice.text = T("advice_" + Bank.Advice().ToString().ToLowerInvariant());
    }

    void RateSlider(Transform card)
    {
        var line = UIFactory.Line(card);
        Slider slider = null;
        void Shift(int change)
        {
            Bank.SetRate(Term.choice.rate + change);
            slider.SetValueWithoutNotify((float)Term.choice.rate);
            Refresh();
        }
        Small(line, "−", () => Shift(-1), CONTROL);

        var root = UIFactory.Create("Slider", line, typeof(Image), typeof(Slider), typeof(LayoutElement));
        root.GetComponent<Image>().color = new Color(0, 0, 0, 0); // уся висота ловить палець
        var size = root.GetComponent<LayoutElement>();
        size.minHeight = CONTROL;
        size.flexibleWidth = 1;
        var fill = UIFactory.Bar(root, Theme.Accent, 9);
        var track = (RectTransform)fill.parent;
        track.anchorMin = new Vector2(0, 0.5f);
        track.anchorMax = new Vector2(1, 0.5f);
        track.sizeDelta = new Vector2(0, 18);
        track.GetComponent<Image>().raycastTarget = fill.GetComponent<Image>().raycastTarget = false;
        var area = UIFactory.Create("Area", root);
        UIFactory.Stretch(area);
        area.offsetMin = new Vector2(KNOB / 2, 0);
        area.offsetMax = new Vector2(-KNOB / 2, 0);
        var knob = UIFactory.Create("Knob", area, typeof(Image));
        knob.sizeDelta = new Vector2(KNOB, KNOB - CONTROL); // висоту рукоятки Slider розтягує
        UIFactory.Round(knob.GetComponent<Image>(), Theme.Accent, KNOB / 2);

        slider = root.GetComponent<Slider>();
        slider.transition   = Selectable.Transition.None;
        slider.fillRect     = fill;
        slider.handleRect   = knob;
        slider.wholeNumbers = true;
        slider.minValue     = NationalBank.MIN_RATE;
        slider.maxValue     = NationalBank.MAX_RATE;
        slider.SetValueWithoutNotify((float)Term.choice.rate);
        slider.onValueChanged.AddListener(value => { Bank.SetRate(value); Refresh(); });

        Small(line, "+", () => Shift(1), CONTROL);
    }

    static GameButton Small(Transform line, string text, UnityAction onClick, float width = 0)
    {
        var button = UIFactory.Button(line, onClick, width);
        button.GetComponent<LayoutElement>().preferredHeight = CONTROL;
        button.SetStyle(Theme.Quiet);
        button.SetFont(Theme.Bold, 34);
        UIFactory.SetLabel(button, text);
        return button;
    }

    void Choices(Transform card, string name, double[] values, double scale, Func<double> chosen, Action<double> choose)
    {
        UIFactory.Text(card, 34).text = name;
        var line = UIFactory.Line(card);
        line.GetComponent<HorizontalLayoutGroup>().spacing = 12;
        var buttons = new List<GameButton>();
        void Paint()
        {
            for (int i = 0; i < values.Length; i++)
                buttons[i].SetStyle(values[i] == chosen() ? Theme.Spend : Theme.Quiet);
        }
        foreach (double value in values)
        {
            double picked = value;
            buttons.Add(Small(line, Signed(value * scale, "0"), () => { choose(picked); Paint(); Refresh(); }));
        }
        Paint();
    }

    // ---- Результат ----

    void ShowResult()
    {
        double change = Bank.Now.prices - Bank.Before.prices;
        var result = UIFactory.Card(_list);
        Heading(result, Math.Abs(change) < 0.05 ? T("prices_same") : T(change > 0 ? "prices_up" : "prices_down", Number(Bank.Now.prices)));
        Indicators(false);
        int voice = Voice();
        Talk(ElectionTexts.Picture("face_" + Speakers[voice]), T("who_" + Speakers[voice]), T("voice_" + voice));
        MainButton(Bank.Fate != BankFate.Working || Bank.Turn >= Bank.Limit ? T("to_summary") : T("next_quarter", Bank.Turn + 1), Next);

        var why = UIFactory.Card(_list);
        Heading(why, T("why"));
        double most = 1.5;
        foreach (double cause in Term.causes) most = Math.Max(most, Math.Abs(cause));
        for (int i = 0; i < Term.causes.Count; i++) Change(why, T("cause_" + i), Term.causes[i], most);
        Chart(false);
    }

    int Voice()
    {
        Economy was = Bank.Before, now = Bank.Now;
        if (now.jobless > NationalBank.JOBLESS && now.jobless > was.jobless) return 0;
        if (now.prices > 20) return 1;
        if (Term.causes[(int)BankCause.Money] > 0.5) return 2;
        if (now.dollar / was.dollar > 1.04) return 3;
        if (now.prices < 2) return 4;
        if (Bank.PricesHeld) return 5;
        if (now.prices < was.prices - 0.4) return 6;
        return now.prices > was.prices + 0.4 ? 7 : 8;
    }

    // Рядок «причина — скільки додала», смужка вправо підіймає ціни, вліво стримує
    static void Change(Transform card, string name, double value, double most)
    {
        var line = UIFactory.Line(card);
        var text = UIFactory.Text(line, 32);
        text.text = name;
        UIFactory.ShrinkToFit(text, 24);

        var track = UIFactory.Create("Track", line, typeof(LayoutElement));
        track.GetComponent<LayoutElement>().minWidth = 260;
        var axis = UIFactory.Create("Axis", track, typeof(Image));
        axis.sizeDelta = new Vector2(3, 40);
        axis.GetComponent<Image>().color = Theme.Muted;
        if (Math.Abs(value) >= 0.05)
        {
            var bar = UIFactory.Create("Bar", track, typeof(Image));
            float end = 0.5f + (float)(value / most) * 0.5f;
            bar.anchorMin = new Vector2(Mathf.Min(0.5f, end), 0.5f);
            bar.anchorMax = new Vector2(Mathf.Max(0.5f, end), 0.5f);
            bar.sizeDelta = new Vector2(0, 26);
            bar.GetComponent<Image>().color = value > 0 ? Bad : Good;
        }
        var number = UIFactory.Title(line, 32, 100);
        number.alignment = TextAlignmentOptions.MidlineRight;
        number.text = Signed(value);
    }

    // ---- Підсумок ----

    void ShowEnd()
    {
        bool fired = Bank.Fate != BankFate.Working;
        bool won   = Bank.Reward > 0;
        bool full  = won && Bank.JobsHeld && Bank.ReservesHeld;
        Scene(BankTexts.Picture(won ? "win" : "lose"));

        var card = UIFactory.Card(_list);
        Heading(card, T(fired ? "fired_" + (int)Bank.Fate : full ? "won_full" : won ? "won" : Bank.Now.prices < NationalBank.LOW ? "frozen" : "lost"));
        Note(card, won ? Reward(Bank.Reward) + ". " + T("for_days", NationalBank.BONUS_DAYS) : T("again"), won ? Good : Theme.Ink);

        var goals = UIFactory.Card(_list);
        Goal(goals, T("goal_prices", Number(NationalBank.LOW), Number(NationalBank.HIGH)), Percent(Bank.Now.prices), Bank.PricesHeld);
        Goal(goals, T("goal_jobs", Number(NationalBank.JOBLESS, "0")), Percent(Bank.Now.jobless), Bank.JobsHeld);
        if (Term.post == NationalBank.HEAD)
            Goal(goals, T("goal_reserves", Number(NationalBank.RESERVES, "0")), T("billions", Number(Bank.Now.reserves, "0.0")), Bank.ReservesHeld);

        Chart(false);
        var why = UIFactory.Card(_list);
        Heading(why, T("what_happened"));
        double money = Bank.Effect(BankCause.Money);
        Note(why, Lesson(money), Theme.Ink);
        Note(why, T("your_effect"), Theme.Muted);
        double rate = Bank.Effect(BankCause.Rate), dollar = Bank.Effect(BankCause.Dollar);
        double most = Math.Max(2, Math.Max(Math.Abs(money), Math.Max(Math.Abs(rate), Math.Abs(dollar))));
        Change(why, T("effect_rate"), rate, most);
        Change(why, T("effect_money"), money, most);
        if (Term.post == NationalBank.HEAD) Change(why, T("effect_sell"), dollar, most);
        MainButton(T("finish"), Next);
    }

    static string Lesson(double money)
    {
        double printed = 0, jobless = 0;
        foreach (var decision in Term.decisions) printed += Math.Max(0, decision.money) * 100;
        foreach (var economy in Term.history) jobless = Math.Max(jobless, economy.jobless);
        if (money > 1.2) return T("lesson_money", Number(printed, "0"), Number(Bank.Now.prices - money));
        if (Bank.Now.prices < NationalBank.LOW) return T("lesson_frozen");
        if (Bank.Now.prices > NationalBank.HIGH) return T("lesson_high");
        return T(jobless > NationalBank.JOBLESS + 0.4 ? "lesson_jobs" : "lesson_good");
    }

    static void Goal(Transform card, string name, string value, bool held)
    {
        var line = UIFactory.Line(card);
        UIFactory.Text(line, 32).text = name;
        var text = UIFactory.Title(line, 34, UIFactory.AUTO);
        text.text  = value;
        text.color = held ? Good : Bad;
        var mark = UIFactory.Title(line, 28, 190);
        mark.alignment = TextAlignmentOptions.MidlineRight;
        mark.text  = T(held ? "held" : "missed");
        mark.color = held ? Good : Bad;
    }

    // ---- Елементи ----

    static string T(string key) => BankTexts.T(key);
    static string T(string key, params object[] args) => BankTexts.T(key, args);

    // Мінус такої ж ширини, як плюс, і без «−0,0»
    static string Number(double value, string format = "0.0")
    {
        double shown = Math.Round(value, format == "0" ? 0 : 1);
        return (shown < 0 ? "−" : "") + Math.Abs(shown).ToString(format);
    }

    static string Signed(double value, string format = "0.0")
    {
        string text = Number(value, format);
        return Math.Round(value, format == "0" ? 0 : 1) > 0 ? "+" + text : text;
    }

    static string Percent(double value, string format = "0.0") => Number(value, format) + "%";
    static string Whole(double part) => Number(part * 100, "0");

    static string BranchNames()
    {
        var names = Array.ConvertAll(NationalBank.Branches, Loc.T);
        return string.Join(", ", names);
    }

    // «+50% доходу: Авто, Виробництво, Торгівля»
    public static string Reward(double bonus) => T("reward", Whole(bonus), BranchNames());

    TMP_Text Adviser(string words) => Talk(BankTexts.Picture("face_adviser"), T("adviser"), words);

    // Показники в рядок: що зараз, а під ним прогноз на квартал або зміна за квартал
    void Indicators(bool forecast)
    {
        var line = UIFactory.Line(UIFactory.Card(_list));
        line.GetComponent<HorizontalLayoutGroup>().spacing = 8;
        Economy now = Bank.Now, was = Bank.Before;
        Indicator(line, T("prices"), economy => economy.prices, "0.0", "%", Bank.PricesHeld, now, was, forecast);
        Indicator(line, T("jobless"), economy => economy.jobless, "0.0", "%", Bank.JobsHeld, now, was, forecast);
        Indicator(line, T("dollar"), economy => economy.dollar, "0.0", "", true, now, was, forecast);
        if (Term.post == NationalBank.HEAD)
            Indicator(line, T("reserves"), economy => economy.reserves, "0.0", "", Bank.ReservesHeld, now, was, forecast);
    }

    void Indicator(Transform line, string name, Func<Economy, double> value, string format, string unit, bool good,
                   Economy now, Economy was, bool forecast)
    {
        var column = UIFactory.Create("Indicator", line, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        column.GetComponent<LayoutElement>().preferredWidth = 0;
        column.GetComponent<LayoutElement>().flexibleWidth  = 1;
        column.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        var title = Centered(UIFactory.Text(column, 27), Theme.Muted);
        title.text = name;
        UIFactory.ShrinkToFit(title, 20);
        var number = Centered(UIFactory.Title(column, 40), good ? Theme.Ink : Bad);
        number.text = Number(value(now), format) + unit;
        UIFactory.ShrinkToFit(number, 28);
        var below = Centered(UIFactory.Text(column, 27), Theme.Muted);
        UIFactory.ShrinkToFit(below, 20);
        if (forecast) _next.Add((below, value, format));
        else below.text = Signed(value(now) - value(was));
    }

    static TMP_Text Centered(TMP_Text text, Color color)
    {
        text.alignment = TextAlignmentOptions.Center;
        text.color     = color;
        return text;
    }

    void Chart(bool forecast)
    {
        var card = UIFactory.Card(_list);
        _chart = BankChart.Create(card, CHART_HEIGHT);
        _chart.Show(Term.history, new List<Economy>(), Bank.Limit);
        var legend = UIFactory.Text(card, 28);
        legend.alignment = TextAlignmentOptions.Center;
        legend.text = $"<color=#C9202F>—</color> {T("prices")}   <color=#1B4FB4>—</color> {T("rate")}" +
            (forecast ? $"   <color=#44587C>– –</color> {T("forecast")}" : "");
    }
}
