using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // Загальний баланс більше не використовується для бізнесів
    // Кожна гілка має свій рахунок (Branch.branchMoney)
    // Цей баланс — "особистий рахунок" гравця (для Forbes і особистих покупок)
    public double personalMoney = 0;

    public TMP_Text totalAssetsText; // показує суму всіх активів для Forbes
    public Branch[] branches;        // всі гілки гри

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (totalAssetsText != null)
        {
            string balanceLabel = LocalizationSettings.StringDatabase
                .GetLocalizedString("GameStrings", "balance");
            totalAssetsText.text = $"{balanceLabel}: {GetTotalAssets():F0}\u20B4";
        }
    }

    // Сума всіх рахунків гілок + особистий (для Forbes)
    public double GetTotalAssets()
    {
        double total = personalMoney;
        if (branches != null)
            foreach (var branch in branches)
                if (branch != null)
                    total += branch.branchMoney;
        return total;
    }

    // Залишаємо для зворотної сумісності зі старим кодом
    public void AddMoney(double amount)
    {
        personalMoney += amount;
    }

    public bool SpendMoney(double amount)
    {
        if (personalMoney >= amount)
        {
            personalMoney -= amount;
            return true;
        }
        return false;
    }
}
