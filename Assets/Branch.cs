using UnityEngine;
using UnityEngine.Localization.Settings;

public class Branch : MonoBehaviour
{
    public BranchData data;

    // Окремий рахунок гілки
    public double branchMoney = 0;

    // Список бізнесів цієї гілки
    private Business[] businesses;

    void Start()
    {
        businesses = GetComponentsInChildren<Business>();
    }

    // Додати гроші на рахунок гілки
    public void AddMoney(double amount)
    {
        branchMoney += amount;
        // Сповіщаємо UI що гроші змінились
        GameManager.Instance?.OnMoneyChanged?.Invoke();
    }

    // Витратити гроші з рахунку гілки
    public bool SpendMoney(double amount)
    {
        if (branchMoney >= amount)
        {
            branchMoney -= amount;
            GameManager.Instance?.OnMoneyChanged?.Invoke();
            return true;
        }
        return false;
    }

    // Переказ в іншу гілку з прогресивним податком
    public bool TransferTo(Branch target, double amount)
    {
        if (branchMoney < amount) return false;

        double tax = CalculateTax(amount);
        double received = amount * (1 - tax);

        branchMoney -= amount;
        target.AddMoney(received);

        Debug.Log($"Transfer: {amount:F0} -> tax {tax * 100:F0}% -> received {received:F0}");
        return true;
    }

    // Прогресивний податок згідно GDD
    private double CalculateTax(double amount)
    {
        if (amount < 10000)      return 0.15;
        if (amount < 100000)     return 0.25;
        if (amount < 1000000)    return 0.40;
        if (amount < 10000000)   return 0.55;
        return 0.75;
    }

    // Назва гілки з локалізації
    public string GetLocalizedName()
    {
        return LocalizationSettings.StringDatabase
            .GetLocalizedString("GameStrings", data.branchNameKey);
    }
}
