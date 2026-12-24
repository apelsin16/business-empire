using UnityEngine;
using UnityEngine.UI;

// Будує весь інтерфейс у безпечній зоні екрана: шапка, екрани, нижнє меню
public class MainUI : MonoBehaviour
{
    // Тло шапки, меню й екрана виходить за безпечну зону, під виріз камери й заокруглені кути
    public const float BLEED = 600f;

    void Start()
    {
        var background = UIFactory.Create("Background", transform, typeof(Image));
        UIFactory.Stretch(background);
        background.offsetMin = new Vector2(-BLEED, -BLEED);
        background.offsetMax = new Vector2(BLEED, BLEED);
        background.GetComponent<Image>().color = Theme.Sky;

        if (GameManager.Instance.OpenBranchCount > 0) BuildGame();
        else StartScreenUI.Create(transform, BuildGame);
        LaunchScreenUI.Create(transform);
    }

    void BuildGame()
    {
        var header = UIFactory.Create("Header", transform);
        UIFactory.Top(header, 0, HeaderUI.HEIGHT);
        header.gameObject.AddComponent<HeaderUI>();

        var screens = new[]
        {
            Screen<BranchUI>(),
            Screen<ManagersScreenUI>(),
            Screen<FinancesScreenUI>(),
            Screen<ForbesScreenUI>(),
            Screen<ProfileScreenUI>()
        };

        var nav = UIFactory.Create("BottomNavigation", transform);
        UIFactory.Bottom(nav, 0, BottomNavUI.HEIGHT);
        nav.gameObject.AddComponent<BottomNavUI>().Init(screens);
    }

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
