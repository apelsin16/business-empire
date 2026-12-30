using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вкладка "Захист" на екрані "Менеджери": захист від подій, наслідки, що діють зараз, і журнал подій
public class ProtectionScreenUI : MonoBehaviour
{
    private const float REFRESH_SECONDS = 10f; // час, що лишився, показуємо з точністю до хвилини
    private const float ACTION_WIDTH    = 260f;
    private const float DATE_WIDTH      = 190f;

    private class ProtectionRow
    {
        public ProtectionDefinition definition;
        public GameButton buy;
        public TMP_Text active;
    }

    private readonly List<ProtectionRow> _protections = new List<ProtectionRow>();
    private GameButton _back; // до перевірки, яка чекає на рішення
    private TMP_Text _payer;
    private Transform _effects;
    private Transform _journal;
    private string _shownEffects;
    private string _shownJournal;
    private float _timer;

    void Awake()
    {
        var content = UIFactory.ScrollList(transform);

        _back = UIFactory.Button(content, EventPopup.Return);
        UIFactory.SetLabel(_back, Loc.T("event_back"));
        _back.gameObject.SetActive(false);
        UIFactory.Title(content, 41).text = Loc.T("protection_title");
        _payer = UIFactory.Text(content, 32);
        foreach (var definition in EventDefinitions.Protections)
            _protections.Add(BuildProtection(content, definition));

        _effects = UIFactory.Card(content);
        _journal = UIFactory.Card(content);
    }

    static ProtectionRow BuildProtection(Transform content, ProtectionDefinition definition)
    {
        var row  = UIFactory.Row(content, 162);
        var view = new ProtectionRow { definition = definition };

        var icon = UIFactory.Create("Icon", row, typeof(Image), typeof(LayoutElement));
        icon.GetComponent<Image>().sprite         = Theme.Icon("protection_" + definition.id);
        icon.GetComponent<Image>().preserveAspect = true;
        var iconSize = icon.GetComponent<LayoutElement>();
        iconSize.minWidth = iconSize.preferredWidth = 100;

        UIFactory.Caption(row, Loc.T("protection_" + definition.id)).text =
            Loc.T($"protection_{definition.id}_text");

        view.buy = UIFactory.Button(row, () => GameManager.Instance.BuyProtection(definition), ACTION_WIDTH);

        view.active = UIFactory.Title(row, 32, ACTION_WIDTH);
        view.active.alignment = TextAlignmentOptions.Center;
        view.active.color     = Theme.Positive;
        return view;
    }

    void OnEnable()
    {
        GameManager.Instance.OnMoneyChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh;
    }

    void Update()
    {
        _back.gameObject.SetActive(EventPopup.IsWaiting);
        _timer += Time.deltaTime;
        if (_timer >= REFRESH_SECONDS) Refresh();
    }

    void Refresh()
    {
        _timer = 0;
        var events = GameManager.Instance.Events;
        var payer  = GameManager.Instance.currentBranch;
        long now   = GameManager.Now;

        _payer.text = Loc.T("protection_payer", payer.GetLocalizedName(), Loc.Money(payer.branchMoney));
        foreach (var row in _protections)
        {
            string id   = row.definition.id;
            bool active = events.HasProtection(id, now);
            long until  = events.GetProtectionUntil(id);
            row.buy.gameObject.SetActive(!active);
            row.active.gameObject.SetActive(active);
            double cost = events.ProtectionCost(row.definition);
            row.buy.interactable = payer.branchMoney >= cost;
            UIFactory.SetLabel(row.buy, $"{Loc.Money(cost)}\n<size=85%>" +
                (row.definition.days > 0 ? Loc.T("days", row.definition.days) : Loc.T("forever")) + "</size>");
            if (active)
                row.active.text = until == 0
                    ? Loc.T("protection_active")
                    : Loc.T("protection_active_for", Loc.Duration(until - now));
        }

        ShowEffects(events.State.effects, now);
        ShowJournal(events.State.journal);
    }

    void ShowEffects(List<EventsState.Occurrence> effects, long now)
    {
        var lines = new List<(string, string)>();
        foreach (var effect in effects)
            lines.Add((EventTitle(effect.eventId, effect.business),
                effect.until == 0 ? Loc.T("forever") : Loc.Duration(effect.until - now)));
        if (!Changed(lines, ref _shownEffects)) return;

        StartList(_effects, "effects_title", lines.Count);
        foreach (var (title, time) in lines)
        {
            var value = UIFactory.Pair(_effects, 32, title);
            value.text  = time;
            value.color = Theme.Muted;
        }
    }

    void ShowJournal(List<EventsState.JournalEntry> journal)
    {
        var lines = new List<(string, string)>();
        foreach (var entry in journal)
            lines.Add((DateTimeOffset.FromUnixTimeSeconds(entry.at).ToLocalTime().ToString("dd.MM HH:mm"),
                $"{EventTitle(entry.eventId, entry.business)}: {Loc.T(entry.outcome)}"));
        if (!Changed(lines, ref _shownJournal)) return;

        StartList(_journal, "journal_title", lines.Count);
        foreach (var (date, text) in lines)
        {
            var line = UIFactory.Line(_journal);
            var dateText = UIFactory.Text(line, 30, DATE_WIDTH);
            dateText.alignment = TextAlignmentOptions.TopLeft;
            dateText.color     = Theme.Muted;
            dateText.text      = date;
            UIFactory.Text(line, 30).text = text;
        }
    }

    // Оновлюємося з кожною зміною грошей, а рядки перебудовуємо, лише коли змінився зміст
    static bool Changed(List<(string, string)> lines, ref string shown)
    {
        string content = string.Join("\n", lines);
        if (content == shown) return false;
        shown = content;
        return true;
    }

    static void StartList(Transform card, string titleKey, int count)
    {
        UIFactory.Clear(card);
        UIFactory.Title(card, 41).text = Loc.T(titleKey);
        if (count > 0) return;
        var empty = UIFactory.Text(card, 32);
        empty.text  = Loc.T("list_empty");
        empty.color = Theme.Muted;
    }

    static string EventTitle(string eventId, string business)
    {
        string title = Loc.T("event_" + eventId);
        bool shared  = EventDefinitions.FindEvent(eventId)?.effect == EventEffect.CustomerCost;
        return shared ? title : $"{title} ({Loc.T(business)})";
    }
}
