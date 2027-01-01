using UnityEngine;

// Вікно "Поки вас не було": зароблене менеджерами, яке можна подвоїти за діамант
public static class OfflinePopup
{
    private const float PICTURE_HEIGHT = 200f;

    // "Кінець місяця: рахунки сплачено…" або скільком гілкам не вистачило
    public static string PaydayText(Payday payday) => payday.unpaid > 0
        ? Loc.T("payday_short", payday.unpaid)
        : Loc.T("payday_paid", Loc.Money(payday.paid));

    // payday: null, якщо місяць ще триває
    public static void Show(OfflineIncome income, Payday payday)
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

        if (payday != null)
        {
            var bills = UIFactory.Text(panel, 32);
            bills.alignment = TMPro.TextAlignmentOptions.Center;
            bills.color     = payday.unpaid > 0 ? Theme.Alert : Theme.Muted;
            bills.text      = PaydayText(payday);
        }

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
