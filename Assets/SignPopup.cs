using System;
using UnityEngine;

// Вікно, де гравець пише назву на вивісці свого бізнесу
public static class SignPopup
{
    private const float ABOVE_KEYBOARD = 420f; // внизу з'явиться клавіатура телефону

    public static void Show(BusinessState business, Action onChanged)
    {
        var panel = UIFactory.PopupFitted("SignPopup", out var root);
        if (panel == null) return;
        panel.anchoredPosition = new Vector2(0, ABOVE_KEYBOARD);

        UIFactory.PopupTitle(panel, Loc.T(business.data.businessName));
        var input = UIFactory.Input(panel, Loc.T("shop_sign_placeholder"), BusinessNames.MAX_LENGTH);

        var save = UIFactory.Button(panel, () =>
        {
            GameManager.Instance.RenameSign(business, input.text);
            UnityEngine.Object.Destroy(root);
            onChanged();
        });
        UIFactory.SetLabel(save, Loc.T("shop_sign_save"));
        input.onValueChanged.AddListener(value => save.interactable = BusinessNames.Clean(value).Length > 0);
        input.text = business.signName;

        var cancel = UIFactory.Button(panel, () => UnityEngine.Object.Destroy(root));
        cancel.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(cancel, Loc.T("cancel"));
    }
}
