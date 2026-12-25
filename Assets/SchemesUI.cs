using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Сірі схеми гілки під картками бізнесів: увімкнути, вимкнути, побачити, хто на них полює
public class SchemesUI : MonoBehaviour
{
    private const float ROW_HEIGHT   = 200f;
    private const float BUTTON_WIDTH = 230f;

    private readonly List<(Scheme scheme, GameButton button)> _rows = new List<(Scheme, GameButton)>();
    private Branch _branch;

    public static GameObject Create(Transform list, Branch branch)
    {
        var rect = UIFactory.Create("Schemes", list, typeof(VerticalLayoutGroup));
        var layout = rect.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 10, 0);
        layout.spacing = 18;
        layout.childForceExpandHeight = false;

        var view = rect.gameObject.AddComponent<SchemesUI>();
        view._branch = branch;
        view.Build();
        view.Refresh();
        return rect.gameObject;
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    void Build()
    {
        UIFactory.Title(transform, 36, 0, 50).text = Loc.T("schemes_title");
        var about = UIFactory.Text(transform, 30);
        about.text  = Loc.T("schemes_text");
        about.color = Theme.Muted;

        foreach (var scheme in Schemes.For(_branch.data.branchNameKey))
        {
            var row = UIFactory.Row(transform, ROW_HEIGHT);
            var inspections = System.Array.ConvertAll(scheme.inspections, id => Loc.T("event_" + id));
            UIFactory.Caption(row, Loc.T("scheme_" + scheme.id)).text =
                Loc.T("scheme_info", scheme.income * 100, string.Join(", ", inspections));

            var button = UIFactory.Button(row, () => GameManager.Instance.ToggleScheme(_branch, scheme), BUTTON_WIDTH);
            _rows.Add((scheme, button));
        }
    }

    // Після перевірки схеми вимикаються самі
    void Refresh()
    {
        foreach (var (scheme, button) in _rows)
        {
            bool active = GameManager.Instance.Events.IsSchemeActive(_branch, scheme);
            button.SetStyle(active ? Theme.Quiet : Theme.Earn);
            UIFactory.SetLabel(button, Loc.T(active ? "scheme_off" : "scheme_on"));
        }
    }
}
