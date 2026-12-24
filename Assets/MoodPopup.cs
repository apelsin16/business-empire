using UnityEngine;

// Після довгої відсутності найсумніший менеджер пише власнику
public static class MoodPopup
{
    public static void Show()
    {
        var gm = GameManager.Instance;
        if (!FindSaddest(out var branch, out var business, out int others)) return;

        var panel = UIFactory.Popup("MoodPopup", 760, out var root);
        if (panel == null) return;

        string name = Loc.T(business.data.businessName + "_manager");
        string text = $"<size=130%>{name}</size>\n\n" +
            Loc.T(ManagerMoods.Key(business.mood) + "_text", Loc.T(business.data.businessName));
        if (others > 0) text += "\n\n" + Loc.T("mood_others", others);
        UIFactory.PopupText(panel).text = text;

        var bonus = UIFactory.Button(panel, () =>
        {
            gm.GiveBonus(branch, business);
            Object.Destroy(root);
        });
        UIFactory.SetLabel(bonus, $"{Loc.T("manager_bonus")}: {BonusPrice(business)}");
        bonus.interactable = branch.branchMoney >= gm.GetBonusCost(business);

        var later = UIFactory.Button(panel, () => Object.Destroy(root));
        later.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(later, Loc.T("later"));
    }

    public static string BonusPrice(BusinessState business)
    {
        double cost = GameManager.Instance.GetBonusCost(business);
        return cost > 0 ? Loc.Money(cost) : Loc.T("free");
    }

    static bool FindSaddest(out Branch branch, out BusinessState business, out int others)
    {
        branch   = null;
        business = null;
        others   = -1;
        foreach (var candidate in GameManager.Instance.branches)
            foreach (var state in candidate.Businesses)
            {
                if (!state.NeedsBonus) continue;
                others++;
                if (business != null && state.mood <= business.mood) continue;
                branch   = candidate;
                business = state;
            }
        return business != null;
    }
}
