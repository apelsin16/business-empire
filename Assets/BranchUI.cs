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
        GameManager.Instance.OnMoneyChanged += RefreshBalance;
        // Показуємо першу гілку при старті
        ShowBranch(0);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= RefreshBalance;
    }

    void RefreshBalance()
    {
        Branch current = branches[currentBranchIndex];
        if (branchBalanceText != null && current != null)
            branchBalanceText.text = Loc.Money(current.branchMoney);
    }

    // Викликається при натисканні на таб
    public void ShowBranch(int index)
    {
        Branch branch = branches[index];
        if (branch == null || branch.data == null) return;
        currentBranchIndex = index;

        // Видаляємо старі панелі. Стан бізнесів лишається в Branch
        if (spawnedPanels != null)
            foreach (var panel in spawnedPanels)
                if (panel != null) Destroy(panel);

        // Оновлюємо назву гілки
        if (branchNameText != null)
            branchNameText.text = branch.GetLocalizedName();

        // Створюємо панелі для кожного бізнесу в гілці
        spawnedPanels = new GameObject[branch.Businesses.Count];
        for (int i = 0; i < spawnedPanels.Length; i++)
        {
            spawnedPanels[i] = Instantiate(businessPanelPrefab, businessListContainer);
            spawnedPanels[i].GetComponent<Business>().Bind(branch, branch.Businesses[i]);
        }

        // Тап і шапка мають працювати з гілкою, яку видно
        GameManager.Instance.SetCurrentBranch(branch);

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
