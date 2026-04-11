using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BranchUI : MonoBehaviour
{
    [Header("Prefab")]
    public GameObject businessPanelPrefab; // наш BusinessPanel prefab

    [Header("Гілки")]
    public Branch[] branches; // всі три гілки

    [Header("UI елементи")]
    public Transform businessListContainer; // контейнер де з'являються панелі
    public TMP_Text branchNameText;         // назва поточної гілки
    public TMP_Text branchBalanceText;      // баланс поточної гілки
    public Button[] tabButtons;             // кнопки табів (Food, IT, Logistics)

    private int currentBranchIndex = 0;
    private GameObject[] spawnedPanels;

    void Start()
    {
        // Показуємо першу гілку при старті
        ShowBranch(0);
    }

    void Update()
    {
        // Оновлюємо баланс поточної гілки
        if (branchBalanceText != null && branches != null && branches.Length > currentBranchIndex)
        {
            Branch current = branches[currentBranchIndex];
            if (current != null)
                branchBalanceText.text = $"{current.branchMoney:F0}\u20B4";
        }
    }

    // Викликається при натисканні на таб
    public void ShowBranch(int index)
    {
        currentBranchIndex = index;

        // Видаляємо старі панелі
        if (spawnedPanels != null)
            foreach (var panel in spawnedPanels)
                if (panel != null) Destroy(panel);

        Branch branch = branches[index];
        if (branch == null || branch.data == null) return;

        // Оновлюємо назву гілки
        if (branchNameText != null)
            branchNameText.text = branch.GetLocalizedName();

        // Створюємо панелі для кожного бізнесу в гілці
        spawnedPanels = new GameObject[branch.data.businesses.Length];
        for (int i = 0; i < branch.data.businesses.Length; i++)
        {
            GameObject panel = Instantiate(businessPanelPrefab, businessListContainer);
            Business business = panel.GetComponent<Business>();
            if (business != null)
                business.data = branch.data.businesses[i];

            spawnedPanels[i] = panel;
        }

        // Підсвічуємо активний таб
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] != null)
            {
                ColorBlock colors = tabButtons[i].colors;
                colors.normalColor = (i == index) ? new Color(0.2f, 0.6f, 1f) : Color.white;
                tabButtons[i].colors = colors;
            }
        }
    }
}
