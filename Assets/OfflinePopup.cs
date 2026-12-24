using UnityEngine;

// Вікно "Поки вас не було": показує зароблене менеджерами
public static class OfflinePopup
{
    public static void Show(double earned, double seconds)
    {
        var panel = UIFactory.Popup("OfflinePopup", 480, out var root);
        if (panel == null) return;

        int minutes = (int)(seconds / 60);
        UIFactory.PopupText(panel).text =
            Loc.T("offline_income", minutes / 60, minutes % 60, Loc.Money(earned));

        var button = UIFactory.Button(panel, () => Object.Destroy(root));
        button.SetStyle(Theme.Earn);
        UIFactory.SetLabel(button, Loc.T("collect"));
    }
}
