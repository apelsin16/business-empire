using UnityEngine;
using UnityEngine.UI;

// Екран "Менеджери" з двома вкладками: хто працює на гравця і що береже його від перевірок
public class TeamScreenUI : MonoBehaviour
{
    private const int MANAGERS   = 0;
    private const int PROTECTION = 1;

    private static readonly string[] Tabs = { "nav_managers", "tab_protection" };

    private TabBar _tabs;
    private GameObject[] _lists;

    void Awake()
    {
        var background = UIFactory.Create("Tabs", transform, typeof(Image));
        UIFactory.Top(background, 0, TabBar.HEIGHT);
        background.offsetMin -= new Vector2(MainUI.BLEED, 0);
        background.offsetMax += new Vector2(MainUI.BLEED, 0);
        background.GetComponent<Image>().color = Theme.Ink;

        _tabs  = new TabBar(transform, Tabs, 0, Show);
        _lists = new[] { List<ManagersScreenUI>(), List<ProtectionScreenUI>() };
        Show(MANAGERS);
    }

    GameObject List<T>() where T : Component
    {
        var rect = UIFactory.Create(typeof(T).Name, transform);
        UIFactory.Stretch(rect);
        rect.offsetMax = new Vector2(0, -TabBar.HEIGHT);
        rect.gameObject.AddComponent<T>();
        return rect.gameObject;
    }

    void Show(int tab)
    {
        _tabs.Select(tab);
        for (int i = 0; i < _lists.Length; i++) _lists[i].SetActive(i == tab);
    }

    // Повертає список захисту: поки його видно, вікно перевірки чекає
    public GameObject ShowProtection()
    {
        Show(PROTECTION);
        return _lists[PROTECTION];
    }
}
