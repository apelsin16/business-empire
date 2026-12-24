using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Профіль": захист від подій, наслідки, що діють зараз, і журнал подій
public class ProfileScreenUI : MonoBehaviour
{
    private const float REFRESH_SECONDS = 10f; // час, що лишився, показуємо з точністю до хвилини

    private class ProtectionRow
    {
        public ProtectionDefinition definition;
        public TMP_Text label;
        public Button button;
    }

    private readonly List<ProtectionRow> _protections = new List<ProtectionRow>();
    private TMP_Text _protectionTitle;
    private TMP_Text _effects;
    private TMP_Text _journal;
    private float _timer;

    void Awake()
    {
        var content = UIFactory.ScrollList(transform);

        _protectionTitle = UIFactory.Text(content, 34, 0, 100);
        foreach (var definition in EventDefinitions.Protections)
        {
            var row  = UIFactory.Row(content, 130);
            var view = new ProtectionRow { definition = definition, label = UIFactory.Text(row, 35) };
            view.button = UIFactory.Button(row, () => GameManager.Instance.BuyProtection(view.definition), 300);
            _protections.Add(view);
        }

        _effects = UIFactory.Text(UIFactory.Row(content, 0), 31);
        _journal = UIFactory.Text(UIFactory.Row(content, 0), 31);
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
        _timer += Time.deltaTime;
        if (_timer >= REFRESH_SECONDS) Refresh();
    }

    void Refresh()
    {
        _timer = 0;
        var gm     = GameManager.Instance;
        var events = gm.Events;
        long now   = GameManager.Now;
        var payer  = gm.currentBranch;

        _protectionTitle.text = $"{Loc.T("protection_title")}\n<size=80%>" +
            $"{Loc.T("protection_payer", payer.GetLocalizedName(), Loc.Money(payer.branchMoney))}</size>";

        foreach (var row in _protections)
        {
            string id   = row.definition.id;
            bool active = events.HasProtection(id, now);
            long until  = events.GetProtectionUntil(id);
            row.label.text = $"{Loc.T("protection_" + id)}\n<size=80%>{Loc.T($"protection_{id}_text")}</size>";
            UIFactory.SetLabel(row.button, !active
                ? $"{Loc.Money(row.definition.cost)}\n<size=80%>{Period(row.definition)}</size>"
                : until == 0 ? Loc.T("protection_active") : Loc.T("protection_active_for", Loc.Duration(until - now)));
            row.button.interactable = !active && payer.branchMoney >= row.definition.cost;
        }

        var lines = new List<string>();
        foreach (var effect in events.State.effects)
        {
            string time = effect.until == 0 ? Loc.T("forever") : Loc.Duration(effect.until - now);
            lines.Add($"{EventTitle(effect.eventId, effect.business)}: {time}");
        }
        SetList(_effects, "effects_title", lines);

        lines.Clear();
        foreach (var entry in events.State.journal)
        {
            string date = DateTimeOffset.FromUnixTimeSeconds(entry.at).ToLocalTime().ToString("dd.MM HH:mm");
            lines.Add($"{date}  {EventTitle(entry.eventId, entry.business)}: {Loc.T(entry.outcome)}");
        }
        SetList(_journal, "journal_title", lines);
    }

    static string Period(ProtectionDefinition definition) =>
        definition.days > 0 ? Loc.T("days", definition.days) : Loc.T("forever");

    static string EventTitle(string eventId, string business)
    {
        string title = Loc.T("event_" + eventId);
        bool shared  = EventDefinitions.FindEvent(eventId)?.effect == EventEffect.UpgradeCost;
        return shared ? title : $"{title} ({Loc.T(business)})";
    }

    static void SetList(TMP_Text text, string titleKey, List<string> lines)
    {
        var builder = new StringBuilder($"<size=120%>{Loc.T(titleKey)}</size>");
        if (lines.Count == 0) builder.Append('\n').Append(Loc.T("list_empty"));
        foreach (string line in lines) builder.Append('\n').Append(line);
        text.text = builder.ToString();

        // Висота рядка списку — за текстом, довгі рядки переносяться
        var row = (RectTransform)text.transform.parent;
        float width = Mathf.Max(100, ((RectTransform)row.parent).rect.width
            - 2 * (UIFactory.LIST_PADDING + UIFactory.ROW_PADDING));
        row.GetComponent<LayoutElement>().preferredHeight = text.GetPreferredValues(text.text, width, 0).y + 40;
    }
}
