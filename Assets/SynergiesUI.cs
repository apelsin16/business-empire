using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Список синергій під картками бізнесів: видно з самого початку, які бонуси можна відкрити
public class SynergiesUI : MonoBehaviour
{
    private const float ROW_HEIGHT = 44f;

    private TMP_Text[] _bonuses;
    private TMP_Text[] _progress;

    public static Transform Create(Transform list)
    {
        var rect = UIFactory.Create("Synergies", list, typeof(VerticalLayoutGroup));
        var layout = rect.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 0);
        layout.spacing = 14;
        layout.childForceExpandHeight = false;
        rect.gameObject.AddComponent<SynergiesUI>();
        return rect;
    }

    void Awake()
    {
        UIFactory.Title(transform, 36, 0, 50).text = Loc.T("synergies_title");

        _bonuses  = new TMP_Text[Synergies.All.Length];
        _progress = new TMP_Text[Synergies.All.Length];
        for (int i = 0; i < _bonuses.Length; i++)
        {
            var row = UIFactory.Create("Row", transform, typeof(HorizontalLayoutGroup));
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _bonuses[i]  = UIFactory.Text(row, 32, 0, ROW_HEIGHT);
            _progress[i] = UIFactory.Text(row, 32, UIFactory.AUTO, ROW_HEIGHT);
            UIFactory.ShrinkToFit(_bonuses[i], 24);
        }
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
        for (int i = 0; i < _bonuses.Length; i++)
        {
            var synergy = Synergies.All[i];
            bool active = synergies.IsActive(synergy);
            _bonuses[i].text  = Loc.T(synergy.textKey, synergy.value * 100, Names(synergy.targetBranches));
            _progress[i].text = $"{Names(synergy.sourceBranches)} " +
                (active ? Loc.T("synergy_active") : $"{synergies.GetSourceCustomers(synergy)}/{synergy.requiredCustomers}");
            _bonuses[i].color = _progress[i].color = active ? Theme.Positive : Theme.Ink;
        }
    }

    static string Names(string[] branchKeys) =>
        string.Join(", ", System.Array.ConvertAll(branchKeys, key => Loc.T(key)));
}
