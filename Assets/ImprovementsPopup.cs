using UnityEngine;
using UnityEngine.UI;

// Вікно з усіма покращеннями бізнесу: отримані зелені, майбутні сірі
public static class ImprovementsPopup
{
    public static void Show(BusinessState state)
    {
        var panel = UIFactory.Popup("ImprovementsPopup", 0, out var root);
        if (panel == null) return;
        panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var title = UIFactory.Title(panel, 41, 0, 52);
        UIFactory.ShrinkToFit(title, 28);
        title.text = $"{Loc.T("improvements_title")}: {Loc.T(state.data.businessName)}";

        for (int i = 0; i < Improvements.Levels.Length; i++)
        {
            bool done = state.level >= Improvements.Levels[i];

            var item = UIFactory.Create("Improvement", panel, typeof(VerticalLayoutGroup));
            var layout = item.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 4;
            layout.childForceExpandHeight = false;

            var name = UIFactory.Title(item, 34, 0, 44);
            UIFactory.ShrinkToFit(name, 24);
            name.color = done ? Theme.Positive : Theme.Muted;
            name.text  = $"{Loc.T("level")} {Improvements.Levels[i]}: {Improvements.Name(state, i)}";

            var details = UIFactory.Text(item, 30);
            details.color = done ? Theme.Ink : Theme.Muted;
            details.text  = Improvements.Details(state, i);
        }

        var close = UIFactory.Button(panel, () => Object.Destroy(root));
        UIFactory.SetLabel(close, Loc.T("close"));
    }
}
