using UnityEngine;
using UnityEngine.UI;

// Продаж імперії: картка на екрані «Багатії», підтвердження й історія для нового початку
public static class SaleUI
{
    private const float PICTURE_RATIO = 520f / 1024f;
    private const float RADIUS        = 34f;
    private const int   PLACE         = 2; // одразу під активами й доларами

    // Повертає оновлення картки: його викликають, коли змінилися гроші або гілки
    public static System.Action BuildCard(Transform list)
    {
        var card = UIFactory.Card(list);
        UIFactory.Title(card, 41).text = Loc.T("sale_title");
        Picture(card);
        UIFactory.Text(card, 32).text = Loc.T("sale_text");
        var experience = UIFactory.Pair(card, 36, Loc.T("sale_experience"), true);
        var gain       = UIFactory.Pair(card, 36, Loc.T("sale_gain"), true);
        experience.color = gain.color = Theme.Positive;
        var gainLine = gain.transform.parent.gameObject;
        var hint = UIFactory.Text(card, 30);
        hint.color = Theme.Muted;
        var sell = UIFactory.Button(card, ShowConfirmation);
        sell.SetFont(Theme.Bold, 38);
        UIFactory.SetLabel(sell, Loc.T("sale_button"));

        return () =>
        {
            var gm   = GameManager.Instance;
            int open = gm.OpenBranchCount;
            bool can = EmpireSale.CanSell(open);
            experience.transform.parent.gameObject.SetActive(gm.Sale.State.sales > 0);
            experience.text = Percent(gm.Sale.State.experience);
            gainLine.SetActive(can);
            gain.text = Percent(EmpireSale.ExperienceFor(open));
            bool all  = open >= gm.branches.Length;
            hint.gameObject.SetActive(!all);
            hint.text = can
                ? Loc.T("sale_more", Percent(EmpireSale.ExperienceFor(open + 1)), Percent(EmpireSale.MaxExperience))
                : Loc.T("sale_locked", EmpireSale.MIN_BRANCHES, open);
            sell.interactable = can;
            // Поки продавати рано, картка не затуляє розкіш
            card.SetSiblingIndex(can ? PLACE : list.childCount - 1);
        };
    }

    static void ShowConfirmation()
    {
        var gm    = GameManager.Instance;
        var panel = UIFactory.PopupFitted("SalePopup", out var root);
        if (panel == null) return;

        UIFactory.PopupTitle(panel, Loc.T("sale_confirm"));
        Part(panel, "sale_get", Loc.T("sale_get_text", Percent(EmpireSale.ExperienceFor(gm.OpenBranchCount))), Theme.Positive);
        Part(panel, "sale_keep", Loc.T("sale_keep_text"), Theme.Accent);
        Part(panel, "sale_lose", Loc.T("sale_lose_text"), Theme.Alert);

        // Головна кнопка безпечна: продаж не можна скасувати
        var stay = UIFactory.Button(panel, () => Object.Destroy(root));
        UIFactory.SetLabel(stay, Loc.T("sale_stay"));
        var sell = UIFactory.Button(panel, () =>
        {
            Object.Destroy(root);
            if (gm.SellEmpire()) Object.FindFirstObjectByType<MainUI>().Rebuild();
        });
        sell.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(sell, Loc.T("sale_do"));
    }

    static void Part(Transform panel, string title, string text, Color color)
    {
        var part = UIFactory.Create("Part", panel, typeof(VerticalLayoutGroup));
        part.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        var heading = UIFactory.Title(part, 34);
        heading.color = color;
        heading.text  = Loc.T(title);
        UIFactory.Text(part, 32).text = text;
    }

    // Замість історії про спадок, коли гравець починає не вперше
    public static void BuildStory(Transform list)
    {
        var state = GameManager.Instance.Sale.State;
        var card  = UIFactory.Card(list);
        UIFactory.Title(card, 50).text = Loc.T("sale_story_title");
        Picture(card);
        UIFactory.Text(card, 36).text = Loc.T("sale_story",
            StartScreenUI.FullMoney(GameManager.INHERITANCE), Percent(state.experience));
    }

    public static string Percent(int value) => $"+{value}%";

    static void Picture(Transform card)
    {
        float width  = ((RectTransform)UIFactory.MainCanvas()).rect.width - 2 * (UIFactory.LIST_PADDING + UIFactory.ROW_PADDING);
        float height = width * PICTURE_RATIO;
        var frame = UIFactory.Create("Frame", card, typeof(Image), typeof(Mask), typeof(LayoutElement));
        frame.GetComponent<LayoutElement>().preferredHeight = height;
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, RADIUS);
        var picture = UIFactory.Create("Picture", frame, typeof(Image));
        UIFactory.Stretch(picture);
        picture.GetComponent<Image>().sprite        = Resources.Load<Sprite>("Sale/sold");
        picture.GetComponent<Image>().raycastTarget = false;
    }
}
