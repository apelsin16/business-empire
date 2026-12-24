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
    public Color inactiveColor = new Color(0.6f, 0.6f, 0.6f);     // сірий

    private Button[] allButtons;
    private GameObject[] allScreens;

    void Start()
    {
        allButtons = new Button[] { navBusiness, navManagers, navFinances, navForbes, navProfile };
        allScreens = new GameObject[] { businessScreen, managersScreen, financesScreen, forbesScreen, profileScreen };

        AddScreen<ManagersScreenUI>(managersScreen);
        AddScreen<FinancesScreenUI>(financesScreen);

        // Показуємо перший екран за замовчуванням
        ShowScreen(0);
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

            // Змінюємо колір тексту кнопки
            TMP_Text label = allButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = (i == index) ? activeColor : inactiveColor;

            // Змінюємо колір іконки
            Image icon = allButtons[i].GetComponentInChildren<Image>();
            if (icon != null)
                icon.color = (i == index) ? activeColor : inactiveColor;
        }
    }
}
