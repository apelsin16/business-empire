using UnityEngine;
using UnityEngine.UI;

// Вікно з усіма цілями бізнесу: досягнуті зелені, майбутні сірі
public static class ImprovementsPopup
{
    public static void Show(BusinessState state)
    {
        var panel = UIFactory.Popup("ImprovementsPopup", 0, out var root);
        if (panel == null) return;
        panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var title = UIFactory.Title(panel, 41, 0, 52);
        UIFactory.ShrinkToFit(title, 24);
        title.text = state.FullName;

        for (int i = 0; i < state.data.targets.Length; i++) AddItem(panel, state, i);

        var close = UIFactory.Button(panel, () => Object.Destroy(root));
        UIFactory.SetLabel(close, Loc.T("close"));
    }

    static void AddItem(Transform panel, BusinessState state, int target)
    {
        bool done = state.TargetsReached > target;
        bool last = target == state.data.targets.Length - 1;

        var item = UIFactory.Create("Improvement", panel, typeof(VerticalLayoutGroup));
        var layout = item.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 4;
        layout.childForceExpandHeight = false;

        var name = UIFactory.Title(item, 34, 0, 44);
        UIFactory.ShrinkToFit(name, 24);
        name.color = done ? Theme.Positive : Theme.Muted;
        name.text  = $"{Loc.Customers(state.data.targets[target])}: {Loc.T("target_reached", BusinessState.TargetFactors[target])}";

        var details = UIFactory.Text(item, 30);
        details.color = done ? Theme.Ink : Theme.Muted;
        details.text  = $"{Improvements.Name(state, target)}. {Improvements.Details(state, target)}." +
                        (last ? "\n" + Loc.T("legendary_text") : "");
    }
}
