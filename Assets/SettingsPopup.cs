using UnityEngine;
using UnityEngine.UI;

// Вікно налаштувань за шестірнею в шапці: мова, повтор навчання, політика конфіденційності
public static class SettingsPopup
{
    private const string PRIVACY_URL = "https://apelsin16.github.io/business-empire/privacy.html";

    public static void Show()
    {
        var panel = UIFactory.PopupFitted("SettingsPopup", out var root);
        if (panel == null) return;
        var main = Object.FindFirstObjectByType<MainUI>();

        UIFactory.PopupTitle(panel, Loc.T("settings_title"));
        var language = LanguageUI.Create(panel, () =>
        {
            Object.Destroy(root);
            main.Rebuild();
            Show(); // те саме вікно вже новою мовою
        });
        // У вікні свої поля, другі лише звужують кнопки
        language.GetComponent<VerticalLayoutGroup>().padding = new RectOffset();

        QuietButton(panel, "tutorial_repeat", () =>
        {
            Object.Destroy(root);
            main.RepeatTutorial();
        });
        // Google Play вимагає посилання на політику в самій грі
        QuietButton(panel, "privacy_policy", () => Application.OpenURL(PRIVACY_URL));

        TestTools.Build(panel, () =>
        {
            Object.Destroy(root);
            main.Rebuild();
        });

        var close = UIFactory.Button(panel, () => Object.Destroy(root));
        UIFactory.SetLabel(close, Loc.T("close"));
    }

    static void QuietButton(Transform panel, string key, UnityEngine.Events.UnityAction onClick)
    {
        var button = UIFactory.Button(panel, onClick);
        button.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(button, Loc.T(key));
    }
}
