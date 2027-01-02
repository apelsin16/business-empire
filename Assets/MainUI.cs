using UnityEngine;
using UnityEngine.UI;

// Будує весь інтерфейс у безпечній зоні екрана: шапка, екрани, нижнє меню
public class MainUI : MonoBehaviour
{
    // Тло шапки, меню й екрана виходить за безпечну зону, під виріз камери й заокруглені кути
    public const float BLEED = 600f;

    public  const int BUSINESS_SCREEN = 0;
    public  const int MANAGERS_SCREEN = 1;
    public  const int FINANCES_SCREEN = 2;

    private BottomNavUI _nav;

    void Start()
    {
        Application.targetFrameRate = 60; // на телефоні Unity сама тримає лише 30
        Build(BUSINESS_SCREEN);
        LaunchScreenUI.Create(transform);
    }

    // Після зміни мови: тексти ставляться один раз, тож будуємо все заново
    // й лишаємося на тому самому екрані. На початку гри меню ще немає
    public void Rebuild()
    {
        int screen = _nav != null ? _nav.Current : BUSINESS_SCREEN;
        UIFactory.Clear(transform);
        Build(screen);
    }

    public GameObject ShowProtection() =>
        _nav.ShowScreen(MANAGERS_SCREEN).GetComponent<TeamScreenUI>().ShowProtection();

    // Картка з виводом грошей і обміном на долари перша в списку, тож прокручуємо вгору
    public void ShowExchange()
    {
        var list = _nav.ShowScreen(FINANCES_SCREEN).GetComponentInChildren<ScrollRect>();
        list.StopMovement();
        list.content.anchoredPosition = Vector2.zero;
    }

    void Build(int screen)
    {
        var background = UIFactory.Create("Background", transform, typeof(Image));
        UIFactory.Stretch(background);
        background.offsetMin = new Vector2(-BLEED, -BLEED);
        background.offsetMax = new Vector2(BLEED, BLEED);
        background.GetComponent<Image>().color = Theme.Sky;

        if (GameManager.Instance.OpenBranchCount > 0) BuildGame(screen);
        else StartScreenUI.Create(transform, () => BuildGame(BUSINESS_SCREEN));
    }

    void BuildGame(int screen)
    {
        var header = UIFactory.Create("Header", transform);
        UIFactory.Top(header, 0, HeaderUI.HEIGHT);
        header.gameObject.AddComponent<HeaderUI>();

        var screens = new[]
        {
            Screen<BranchUI>(),
            Screen<TeamScreenUI>(),
            Screen<FinancesScreenUI>(),
            Screen<FindsScreenUI>(),
            Screen<ForbesScreenUI>()
        };

        var nav = UIFactory.Create("BottomNavigation", transform);
        UIFactory.Bottom(nav, 0, BottomNavUI.HEIGHT);
        _nav = nav.gameObject.AddComponent<BottomNavUI>();
        _nav.Init(screens, screen);

        if (!GameManager.Instance.TutorialDone) ShowTutorial();
    }

    // Будуємо все заново, бо в «Бізнесах» могла лишитися закрита гілка, а навчання показує відкриту
    public void RepeatTutorial()
    {
        UIFactory.Clear(transform);
        Build(BUSINESS_SCREEN);
        ShowTutorial();
    }

    void ShowTutorial() => Tutorial.Show(transform, _nav);

    GameObject Screen<T>() where T : Component
    {
        var rect = UIFactory.Create(typeof(T).Name, transform);
        UIFactory.Stretch(rect);
        rect.offsetMin = new Vector2(0, BottomNavUI.HEIGHT);
        rect.offsetMax = new Vector2(0, -HeaderUI.HEIGHT);
        rect.gameObject.AddComponent<T>();
        return rect.gameObject;
    }
}
