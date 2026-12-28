using UnityEngine;

// Вікно "Поки вас не було": зароблене менеджерами, яке можна подвоїти за діамант
public static class OfflinePopup
{
    private const float PICTURE_HEIGHT = 200f;

    public static void Show(OfflineIncome income)
    {
        var panel = UIFactory.PopupFitted("OfflinePopup", out var root);
        if (panel == null) return;

        UIFactory.Picture(panel, ShopScreenUI.Picture("coins"), 0, PICTURE_HEIGHT);
        UIFactory.PopupTitle(panel, Loc.T("offline_title"));
        int minutes = (int)(income.seconds / 60);
        UIFactory.PopupText(panel).text = Loc.T("offline_text", minutes / 60, minutes % 60);
        var amount = UIFactory.PopupTitle(panel, Loc.Money(income.total));
        amount.fontSize = 80;
        amount.color    = Theme.Positive;

        string doubled = Loc.Money(income.total * 2);
        var twice = DiamondButton.Create(panel, Shop.DOUBLE_COST,
            Loc.T("offline_double", doubled, Shop.DOUBLE_COST), Loc.T("offline_double_video", doubled), () =>
        {
            if (!GameManager.Instance.DoubleOffline(income)) return false;
            Object.Destroy(root);
            return true;
        });
        twice.Button.SetStyle(Theme.Earn);
        twice.Button.SetFont(Theme.Bold, 36);

        // Гроші вже на рахунках, кнопка лише закриває вікно
        var collect = UIFactory.Button(panel, () => Object.Destroy(root));
        collect.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(collect, Loc.T("offline_collect", Loc.Money(income.total)));
    }
}
