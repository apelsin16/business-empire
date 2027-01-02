using System.Collections.Generic;
using UnityEngine;

public class Branch : MonoBehaviour
{
    public BranchData data;

    public double branchMoney = 0;
    [HideInInspector] public bool isUnlocked = false;

    // Першу гілку гравець обирає на старті, решту купує.
    // Закрита гілка не заробляє і не бере участі в синергіях, подіях та переказах
    public bool IsOpen => isUnlocked;

    public Expenses Expenses { get; } = new Expenses();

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

    // Гілку продано: закрита, порожня, з новими вивісками
    public void Reset()
    {
        isUnlocked  = false;
        branchMoney = 0;
        _businesses = null;
        Expenses.Init(null);
    }

    // Клієнти всіх відкритих бізнесів, від них залежать синергії
    public int Customers
    {
        get
        {
            int customers = 0;
            if (!IsOpen) return customers;
            foreach (var business in Businesses)
                if (business.isUnlocked) customers += business.customers;
            return customers;
        }
    }

    public int LegendaryCount
    {
        get
        {
            int count = 0;
            if (!IsOpen) return count;
            foreach (var business in Businesses)
                if (business.IsLegendary) count++;
            return count;
        }
    }

    // Дохід відкритих бізнесів разом
    public double IncomePerSecond
    {
        get
        {
            double income = 0;
            foreach (var business in Businesses)
                if (business.isUnlocked && !business.IsStopped) income += business.IncomePerSecond;
            return income;
        }
    }

    // Частка виручки, що лишається після місячних рахунків, якщо всі приміщення свої.
    // Від бонусів не залежить: прискорення не має робити гілку менш вигідною
    public double Margin
    {
        get
        {
            var first = Businesses.Count > 0 ? Businesses[0].data : null;
            if (first == null || first.cycleTime <= 0 || first.baseIncome <= 0) return Expenses.MAX_MARGIN;
            double income = 0;
            foreach (var business in Businesses)
                if (business.isUnlocked) income += business.BaseIncomePerSecond;
            return Expenses.MarginFor(income * first.cycleTime / first.baseIncome);
        }
    }

    // З урахуванням орендованих приміщень
    public double ActualMargin
    {
        get
        {
            double rented = 0, all = 0;
            foreach (var business in Businesses)
            {
                if (!business.isUnlocked) continue;
                all += business.BaseIncomePerSecond;
                if (!business.ownsPremises) rented += business.BaseIncomePerSecond;
            }
            return Margin - (all > 0 ? Expenses.Saving * rented / all : 0);
        }
    }

    // У скільки разів менше гілка заробляє з кожної гривні, ніж маленька: штрафи й премії рахують від прибутку
    public double ProfitFactor => Margin / Expenses.MAX_MARGIN;

    // Гроші, які можна витратити, переказати чи вивести. Більша гілка відкладає на рахунки й податки сама
    public bool   KeepsReserve => Margin < Expenses.RESERVE_MARGIN;
    public double FreeMoney    => KeepsReserve ? System.Math.Max(0, branchMoney - Expenses.Owed) : branchMoney;

    // Викликає GameManager для всіх гілок, незалежно від того, яка на екрані
    public void Tick(double dt)
    {
        if (!IsOpen) return;
        double collected = 0;
        foreach (var business in Businesses)
            collected += Charge(business, business.Tick(dt));
        if (collected > 0) AddMoney(collected);
    }

    // Повертає зароблене менеджерами за час відсутності
    public double ApplyOffline(double seconds)
    {
        if (!IsOpen) return 0;
        double collected = 0;
        foreach (var business in Businesses)
            collected += Charge(business, business.ApplyOffline(seconds));
        if (collected > 0) AddMoney(collected);
        return collected;
    }

    // Частка від виручки бізнесу записується в рахунки, самі гроші спишуться наприкінці місяця
    double Charge(BusinessState business, double income)
    {
        Expenses.Charge(income, business.ownsPremises, Margin);
        return income;
    }

    // Виручка не від одного бізнесу: пакунок, подвоєний дохід. За неї теж платять рахунки
    public void AddRevenue(double amount)
    {
        double total = 0, margin = Margin;
        foreach (var business in Businesses)
            if (business.isUnlocked) total += business.BaseIncomePerSecond;
        foreach (var business in Businesses)
            if (business.isUnlocked && total > 0)
                Expenses.Charge(amount * business.BaseIncomePerSecond / total, business.ownsPremises, margin);
        AddMoney(amount);
    }

    // ---- Рахунки за місяць ----

    // Повертає сплачене. Спершу місячні рахунки: якщо на них не вистачило, гравець сам обирає, що гасити.
    // Великий податок на прибуток не заважає сплатити зарплати
    public double EndMonth(int from, int to)
    {
        Expenses.CloseMonth(from, to);
        double bills = Expenses.MonthlyDebt, tax = Expenses.State.debt[(int)Expense.Profit];
        if (branchMoney < bills) return 0;
        branchMoney -= bills;
        Expenses.ForgiveMonthly();
        return PayDebt(Expense.Profit) ? bills + tax : bills;
    }

    public bool PayDebts()
    {
        if (!Expenses.HasDebt || branchMoney < Expenses.TotalDebt) return false;
        branchMoney -= Expenses.TotalDebt;
        Expenses.ForgiveAll();
        return true;
    }

    public bool PayDebt(Expense expense)
    {
        double debt = Expenses.State.debt[(int)expense];
        if (debt <= 0 || branchMoney < debt) return false;
        branchMoney -= debt;
        Expenses.Forgive(expense);
        return true;
    }

    public bool BuyPremises(BusinessState business)
    {
        if (!business.isUnlocked || business.ownsPremises || !SpendMoney(business.PremisesCost)) return false;
        business.ownsPremises = true;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    // ---- Дії з бізнесами ----

    // Попередній бізнес, якщо він ще не набрав досить клієнтів і не дав права відкрити цей; інакше null
    public BusinessState GetBlockingBusiness(BusinessState business)
    {
        int index = IndexOf(business);
        if (index <= 0) return null;
        var previous = Businesses[index - 1];
        return previous.OpensNext ? null : previous;
    }

    public bool Unlock(BusinessState business)
    {
        if (business.isUnlocked || GetBlockingBusiness(business) != null) return false;
        if (!SpendMoney(business.data.unlockCost)) return false;
        business.isUnlocked = true;
        GameManager.Instance?.NotifyBusinessesChanged();
        return true;
    }

    public bool AttractCustomers(BusinessState business, int count)
    {
        if (!business.isUnlocked || count < 1 || business.customers + count > business.MaxCustomers) return false;
        if (!SpendMoney(business.CustomersCost(count))) return false;
        business.customers += count;
        GameManager.Instance?.NotifyBusinessesChanged();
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
        double amount = Charge(business, business.TakeCash());
        if (amount > 0) AddMoney(amount);
    }

    int IndexOf(BusinessState business)
    {
        for (int i = 0; i < Businesses.Count; i++)
            if (Businesses[i] == business) return i;
        return -1;
    }

    // ---- Рахунок гілки ----

    public void AddMoney(double amount)
    {
        branchMoney += amount;
        GameManager.Instance?.NotifyMoneyChanged();
    }

    public bool SpendMoney(double amount) => FreeMoney >= amount && PayFine(amount);

    // Штраф беруть з усіх грошей, навіть відкладених
    public bool PayFine(double amount)
    {
        if (branchMoney < amount) return false;
        branchMoney -= amount;
        GameManager.Instance?.NotifyMoneyChanged();
        return true;
    }

    // Переказ в іншу гілку з прогресивним податком
    public bool TransferTo(Branch target, double amount)
    {
        if (target == null || target == this || !target.IsOpen || !IsOpen || amount <= 0 || !SpendMoney(amount)) return false;
        target.AddMoney(TransferTax.GetReceived(amount, GameManager.Instance.Synergies.TaxFactor));
        return true;
    }

    public string GetLocalizedName() => Loc.T(data.branchNameKey);
}
