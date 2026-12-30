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
        UIFactory.ShrinkToFit(title, 24);
        title.text = state.FullName;

        for (int i = 0; i < Improvements.Levels.Length; i++)
            AddItem(panel, state, Improvements.Levels[i], Improvements.Name(state, i), Improvements.Details(state, i));
        AddItem(panel, state, BusinessState.MAX_LEVEL, Loc.T("legendary"),
            Loc.T("legendary_text", BusinessState.LEGENDARY_BONUS * 100));

        var close = UIFactory.Button(panel, () => Object.Destroy(root));
        UIFactory.SetLabel(close, Loc.T("close"));
    }

    static void AddItem(Transform panel, BusinessState state, int level, string title, string text)
    {
        bool done = state.level >= level;

        var item = UIFactory.Create("Improvement", panel, typeof(VerticalLayoutGroup));
        var layout = item.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 4;
        layout.childForceExpandHeight = false;

        var name = UIFactory.Title(item, 34, 0, 44);
        UIFactory.ShrinkToFit(name, 24);
        name.color = done ? Theme.Positive : Theme.Muted;
        name.text  = $"{Loc.T("level")} {level}: {title}";

        var details = UIFactory.Text(item, 30);
        details.color = done ? Theme.Ink : Theme.Muted;
        details.text  = text;
    }
}
