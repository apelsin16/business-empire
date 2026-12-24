using System.Collections.Generic;
using UnityEngine;

public class Branch : MonoBehaviour
{
    // Один тап приносить стільки, скільки бізнеси 1 рівня заробляють за 5 секунд
    private const double TAP_SECONDS = 5;

    public BranchData data;

    public double branchMoney = 0;
    [HideInInspector] public bool isUnlocked = false;

    // Першу гілку гравець обирає на старті, решту купує.
    // Закрита гілка не заробляє і не бере участі в синергіях, подіях та переказах
    public bool IsOpen => isUnlocked;

    private List<BusinessState> _businesses;

    // Стани бізнесів у порядку відкриття. Створюються при першому зверненні,
    // бо об'єкт гілки може бути неактивним, коли відкритий інший екран.
    public IReadOnlyList<BusinessState> Businesses
    {
        get
        {
            if (_businesses == null) CreateBusinesses();
            return _businesses;
        }
    }

    void CreateBusinesses()
    {
        _businesses = new List<BusinessState>();
        if (data == null || data.businesses == null) return;

        foreach (var businessData in data.businesses)
            if (businessData != null)
                _businesses.Add(new BusinessState(businessData));

        // Перший бізнес із нульовою ціною відкритий зі старту
        if (_businesses.Count > 0 && _businesses[0].data.unlockCost <= 0)
            _businesses[0].isUnlocked = true;
    }

    // Рівень гілки — сума рівнів відкритих бізнесів (як наскрізні рівні 1–30 у GDD 5)
    public int Level
    {
        get
        {
            int level = 0;
            if (!IsOpen) return level;
            foreach (var business in Businesses)
                if (business.isUnlocked) level += business.level;
            return level;
        }
    }

    // Викликає GameManager для всіх гілок, незалежно від того, яка на екрані
    public void Tick(double dt)
    {
        if (!IsOpen) return;
        double collected = 0;
        foreach (var business in Businesses)
            collected += business.Tick(dt);
        if (collected > 0) AddMoney(collected);
    }

    // Повертає зароблене менеджерами за час відсутності
    public double ApplyOffline(double seconds)
    {
        if (!IsOpen) return 0;
        double collected = 0;
        foreach (var business in Businesses)
            collected += business.ApplyOffline(seconds);
        if (collected > 0) AddMoney(collected);
        return collected;
    }

    public double GetIncomePerTap()
    {
        if (!IsOpen) return 0;
        double perSecond = 0;
        foreach (var business in Businesses)
            if (business.isUnlocked && !business.IsStopped && business.data.cycleTime > 0)
                perSecond += business.data.baseIncome * business.incomeFactor / business.data.cycleTime;
        return perSecond * TAP_SECONDS;
    }

    // ---- Дії з бізнесами ----

    // Попередній бізнес, якщо він ще не дав права відкрити цей; інакше null
    public BusinessState GetBlockingBusiness(BusinessState business)
    {
        int index = IndexOf(business);
        if (index <= 0) return null;
        var previous = Businesses[index - 1];
        bool ready = previous.isUnlocked && previous.level >= BusinessState.LEVEL_TO_UNLOCK_NEXT;
        return ready ? null : previous;
    }

    public bool Unlock(BusinessState business)
    {
        if (business.isUnlocked || GetBlockingBusiness(business) != null) return false;
        if (!SpendMoney(business.data.unlockCost)) return false;
        business.isUnlocked = true;
        GameManager.Instance?.NotifyLevelsChanged();
        return true;
    }

    public bool Upgrade(BusinessState business)
    {
        if (!business.isUnlocked || !SpendMoney(business.UpgradeCost)) return false;
        business.level++;
        GameManager.Instance?.NotifyLevelsChanged();
        return true;
    }

    public bool ExpandTill(BusinessState business)
    {
        if (!business.isUnlocked || !SpendMoney(business.TillCost)) return false;
        business.tillLevel++;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    public bool HireManager(BusinessState business)
    {
        if (!business.isUnlocked || business.hasManager) return false;
        if (!SpendMoney(business.ManagerCost)) return false;
        business.hasManager = true;
        business.mood = ManagerMood.Happy;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    public bool GiveBonus(BusinessState business, double cost)
    {
        if (!business.NeedsBonus || !SpendMoney(cost)) return false;
        business.mood = ManagerMood.Happy;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    // Гравець сам забирає касу — безкоштовно
    public void Collect(BusinessState business)
    {
        if (business.IsCashFrozen) return;
        double amount = business.TakeCash();
        if (amount > 0) AddMoney(amount);
    }

    int IndexOf(BusinessState business)
    {
        for (int i = 0; i < Businesses.Count; i++)
            if (Businesses[i] == business) return i;
        return -1;
    }

    // ---- Відкриття гілки ----

    // Платить інша, вже відкрита гілка. Це покупка, а не переказ, тому без податку
    public bool Open(Branch payer, double cost)
    {
        if (IsOpen || payer == null || !payer.IsOpen || !payer.SpendMoney(cost)) return false;
        isUnlocked = true;
        GameManager.Instance?.NotifyLevelsChanged();
        return true;
    }

    // ---- Рахунок гілки ----

    public void AddMoney(double amount)
    {
        branchMoney += amount;
        GameManager.Instance?.NotifyMoneyChanged();
    }

    public bool SpendMoney(double amount)
    {
        if (branchMoney < amount) return false;
        branchMoney -= amount;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    // Переказ в іншу гілку з прогресивним податком
    public bool TransferTo(Branch target, double amount)
    {
        if (target == null || target == this || !target.IsOpen || !IsOpen || amount <= 0 || branchMoney < amount) return false;
        branchMoney -= amount;
        target.AddMoney(TransferTax.GetReceived(amount, GameManager.Instance.Synergies.TaxFactor));
        return true;
    }

    public string GetLocalizedName() => Loc.T(data.branchNameKey);
}
