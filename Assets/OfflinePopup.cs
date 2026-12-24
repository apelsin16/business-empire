using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вікно "Поки вас не було": показує зароблене менеджерами
public static class OfflinePopup
{
    public static void Show(double earned, double seconds)
    {
        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) return;

        var background = UIFactory.Create("OfflinePopup", canvas.rootCanvas.transform, typeof(Image));
        UIFactory.Stretch(background);
        background.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);

        var panel = UIFactory.Create("Panel", background, typeof(Image), typeof(VerticalLayoutGroup));
        panel.sizeDelta = new Vector2(800, 480);
        panel.GetComponent<Image>().color = UIFactory.PanelColor;
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 40, 40);
        layout.spacing = 30;

        int minutes = (int)(seconds / 60);
        var text = UIFactory.Text(panel, 38);
        text.alignment = TextAlignmentOptions.Center;
        text.text = Loc.T("offline_income", minutes / 60, minutes % 60, Loc.Money(earned));

        var button = UIFactory.Button(panel, () => Object.Destroy(background.gameObject));
        UIFactory.SetLabel(button, Loc.T("collect"));
    }
}
