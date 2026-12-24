using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BottomNavUI : MonoBehaviour
{
    [Header("Панелі екранів")]
    public GameObject businessScreen;
    public GameObject managersScreen;
    public GameObject financesScreen;
    public GameObject forbesScreen;
    public GameObject profileScreen;

    [Header("Кнопки навігації")]
    public Button navBusiness;
    public Button navManagers;
    public Button navFinances;
    public Button navForbes;
    public Button navProfile;

    [Header("Кольори табів")]
    public Color activeColor = new Color(0.13f, 0.59f, 0.95f);   // синій
    public Color inactiveColor = new Color(0.6f, 0.6f, 0.6f);     // сірий текст

    private const float BAR_HEIGHT = 100f;

    private Button[] allButtons;
    private GameObject[] allScreens;

    void Start()
    {
        allButtons = new Button[] { navBusiness, navManagers, navFinances, navForbes, navProfile };
        allScreens = new GameObject[] { businessScreen, managersScreen, financesScreen, forbesScreen, profileScreen };

        ExtendToScreenEdge();
        AddScreen<ManagersScreenUI>(managersScreen);
        AddScreen<FinancesScreenUI>(financesScreen);
        AddScreen<ProfileScreenUI>(profileScreen);

        // Показуємо перший екран за замовчуванням
        ShowScreen(0);
    }

    // Кнопки тягнуться до самого низу екрана, а написи лишаються в безпечній зоні
    void ExtendToScreenEdge()
    {
        var safeArea = (RectTransform)transform.parent;
        var screen   = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        float inset  = safeArea.anchorMin.y * screen.rect.height;

        var bar = (RectTransform)transform;
        bar.sizeDelta        = new Vector2(bar.sizeDelta.x, BAR_HEIGHT + inset);
        bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, (BAR_HEIGHT - inset) / 2);

        foreach (var button in allButtons)
        {
            var label = button != null ? button.GetComponentInChildren<TMP_Text>() : null;
            if (label == null) continue;
            UIFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0, inset);
        }
    }

    // Вміст екрана будується кодом; займає те саме місце, що й екран бізнесів
    void AddScreen<T>(GameObject screen) where T : Component
    {
        if (screen == null || businessScreen == null) return;
        var source = (RectTransform)businessScreen.transform;
        var rect   = (RectTransform)screen.transform;
        rect.anchorMin        = source.anchorMin;
        rect.anchorMax        = source.anchorMax;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta        = source.sizeDelta;
        screen.AddComponent<T>();
    }

    public void ShowBusiness()  => ShowScreen(0);
    public void ShowManagers()  => ShowScreen(1);
    public void ShowFinances()  => ShowScreen(2);
    public void ShowForbes()    => ShowScreen(3);
    public void ShowProfile()   => ShowScreen(4);

    void ShowScreen(int index)
    {
        // Ховаємо всі екрани
        for (int i = 0; i < allScreens.Length; i++)
        {
            if (allScreens[i] != null)
                allScreens[i].SetActive(i == index);
        }

        // Підсвічуємо активну кнопку
        for (int i = 0; i < allButtons.Length; i++)
        {
            if (allButtons[i] == null) continue;

            bool active = i == index;

            TMP_Text label = allButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = active ? Color.white : inactiveColor;

            // Image самої кнопки — це її фон, він має відрізнятися від тексту
            if (allButtons[i].image != null)
                allButtons[i].image.color = active ? activeColor : UIFactory.PanelColor;
        }
    }
}
