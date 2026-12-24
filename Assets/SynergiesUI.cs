using TMPro;
using UnityEngine;

// Список синергій під картками бізнесів: видно з самого початку, які бонуси можна відкрити
public class SynergiesUI : MonoBehaviour
{
    private static readonly Color ActiveColor   = new Color(0.45f, 0.85f, 0.5f);
    private static readonly Color InactiveColor = new Color(0.75f, 0.75f, 0.75f);

    private const float ROW_HEIGHT = 80f;

    private TMP_Text[] _rows;

    // top — відступ від верху батьківського екрана
    public static void Create(Transform parent, float top)
    {
        var rect = UIFactory.Create("Synergies", parent, typeof(UnityEngine.UI.VerticalLayoutGroup));
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot     = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(0, -top);
        rect.sizeDelta = new Vector2(-20, Synergies.All.Length * (ROW_HEIGHT + 10));

        var layout = rect.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 10;
        layout.childForceExpandHeight = false;
        rect.gameObject.AddComponent<SynergiesUI>();
    }

    void Awake()
    {
        _rows = new TMP_Text[Synergies.All.Length];
        for (int i = 0; i < _rows.Length; i++)
            _rows[i] = UIFactory.Text(UIFactory.Row(transform, ROW_HEIGHT), 28);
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

    void Refresh()
    {
        var synergies = GameManager.Instance.Synergies;
        for (int i = 0; i < _rows.Length; i++)
        {
            var synergy = Synergies.All[i];
            var source  = synergies.FindBranch(synergy.sourceBranch);
            if (source == null) continue;

            bool active = synergies.IsActive(synergy);
            string progress = active
                ? Loc.T("synergy_active")
                : $"{source.Level}/{synergy.requiredLevel}";
            _rows[i].text  = $"{source.GetLocalizedName()} ({progress}): {Loc.T(synergy.textKey, synergy.value * 100)}";
            _rows[i].color = active ? ActiveColor : InactiveColor;
        }
    }
}
