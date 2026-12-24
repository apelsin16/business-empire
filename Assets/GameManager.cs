using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public double personalMoney = 0;
    public int diamonds = 0;
    public int forbesRank = 999;

    public Branch[] branches;
    public Branch currentBranch;

    // Події — UI підписується і оновлюється тільки при змінах
    public event Action OnMoneyChanged;
    public event Action OnDiamondsChanged;
    public event Action OnBranchChanged;

    private float _saveTimer = 0f;
    private const float AUTO_SAVE_INTERVAL = 30f;

    void Awake()
    {
        Instance = this;
        if (branches != null && branches.Length > 0)
            currentBranch = branches[0];
    }

    void Start()
    {
        SaveSystem.Load();
        // Сповіщаємо UI після завантаження
        OnMoneyChanged?.Invoke();
        OnDiamondsChanged?.Invoke();
    }

    void Update()
    {
        _saveTimer += Time.deltaTime;
        if (_saveTimer >= AUTO_SAVE_INTERVAL)
        {
            _saveTimer = 0f;
            SaveSystem.Save();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save(); // мобільний: гра згорнута
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save(); // ПК / редактор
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

    // Дохід за один тап — сума базових доходів всіх бізнесів поточної гілки
    public double GetIncomePerTap()
    {
        if (currentBranch == null || currentBranch.data == null) return 0;
        double total = 0;
        foreach (var bData in currentBranch.data.businesses)
            if (bData != null) total += bData.baseIncome;
        return total;
    }

    // Публічний метод для зовнішніх класів (Branch тощо)
    public void NotifyMoneyChanged() => OnMoneyChanged?.Invoke();

    public void SetCurrentBranch(Branch branch)
    {
        currentBranch = branch;
        OnBranchChanged?.Invoke();
        OnMoneyChanged?.Invoke(); // каса нової гілки
    }

    public void AddMoney(double amount)
    {
        personalMoney += amount;
        OnMoneyChanged?.Invoke();
    }

    public bool SpendMoney(double amount)
    {
        if (personalMoney >= amount)
        {
            personalMoney -= amount;
            OnMoneyChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void AddDiamonds(int amount)
    {
        diamonds += amount;
        OnDiamondsChanged?.Invoke();
    }

    public bool SpendDiamonds(int amount)
    {
        if (diamonds >= amount)
        {
            diamonds -= amount;
            OnDiamondsChanged?.Invoke();
            return true;
        }
        return false;
    }
}
