using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Початок гри: історія про бабусин спадок або продану імперію і вибір першої гілки
public class StartScreenUI : MonoBehaviour
{
    private const float ROW_HEIGHT   = 170f;
    private const float ACTION_WIDTH = 220f;
    private const float LOGO_HEIGHT  = 560f;

    public static void Create(Transform parent, Action onChosen)
    {
        var rect = UIFactory.Create("StartScreen", parent);
        UIFactory.Stretch(rect);
        rect.gameObject.AddComponent<StartScreenUI>().Build(onChosen);
    }

    void Build(Action onChosen)
    {
        var content = UIFactory.ScrollList(transform);

        var logoCard = UIFactory.Card(content);
        logoCard.GetComponent<Image>().color = Theme.Paper;
        LaunchScreenUI.Logo(logoCard).gameObject.AddComponent<LayoutElement>().preferredHeight = LOGO_HEIGHT;
        LanguageUI.Create(content, () => GetComponentInParent<MainUI>().Rebuild());

        if (SaveSystem.WasReset && GameManager.Instance.Sale.State.sales == 0)
        {
            var note = UIFactory.Card(content);
            UIFactory.Title(note, 41).text = Loc.T("reset_title");
            UIFactory.Text(note, 34).text  = Loc.T("reset_text");
        }

        if (GameManager.Instance.Sale.State.sales > 0) SaleUI.BuildStory(content);
        else
        {
            var story = UIFactory.Card(content);
            UIFactory.Title(story, 50).text = Loc.T("start_title");
            UIFactory.Text(story, 36).text  = Loc.T("start_story", FullMoney(GameManager.INHERITANCE));
        }

        UIFactory.Title(content, 41).text = Loc.T("start_question");
        UIFactory.Text(content, 32).text  = Loc.T("start_hint");
        foreach (var branch in GameManager.Instance.branches)
            if (branch != null && branch.data != null) BuildRow(content, branch, onChosen);
    }

    // В історії сума повністю: "10 000 грн", а не "10.0K грн"
    public static string FullMoney(double amount) =>
        $"{amount.ToString("#,0", new NumberFormatInfo { NumberGroupSeparator = " " })} {Loc.T("currency")}";

    void BuildRow(Transform content, Branch branch, Action onChosen)
    {
        var first = branch.Businesses[0];
        var row   = UIFactory.Row(content, ROW_HEIGHT);
        BusinessCard.BuildThumbnail(row, first.data, 138);
        UIFactory.Caption(row, branch.GetLocalizedName()).text =
            Loc.T("start_first", Loc.T(first.data.businessName), first.data.cycleTime);

        var choose = UIFactory.Button(row, () =>
        {
            gameObject.SetActive(false); // Destroy спрацює лише в кінці кадру
            Destroy(gameObject);
            GameManager.Instance.StartWith(branch);
            onChosen();
        }, ACTION_WIDTH);
        UIFactory.SetLabel(choose, Loc.T("start_choose"));
    }
}
