using System;

// Стан одного бізнесу. Живе у Branch, а не в UI-панелі:
// панелі знищуються при зміні таба, а бізнес має працювати далі.
public class BusinessState
{
    public const int    LEVEL_TO_UNLOCK_NEXT     = 10;  // GDD 2.2: наступний бізнес після 10 рівня
    public const double MANAGER_COLLECT_INTERVAL = 60;  // менеджер збирає касу раз на хвилину

    public readonly BusinessData data;

    public bool   isUnlocked;
    public int    level = 1;
    public double cashRegister;
    public bool   hasManager;

    // Бонуси синергій, їх виставляє Synergies.Refresh
    public double incomeFactor      = 1;
    public double upgradeCostFactor = 1;

    private double _cycleTimer;
    private double _managerTimer;

    public BusinessState(BusinessData data) => this.data = data;

    public double IncomePerCycle  => data.baseIncome * level * incomeFactor;
    public double IncomePerSecond => data.cycleTime > 0 ? IncomePerCycle / data.cycleTime : 0;
    public double UpgradeCost     => data.upgradeCost * level * upgradeCostFactor;
    public double ManagerCost     => data.managerHireCost * level;
    public bool   IsCashFull      => cashRegister >= data.cashRegisterMax;

    // Просуває бізнес на dt секунд. Повертає суму, яку менеджер переніс на рахунок гілки.
    public double Tick(double dt)
    {
        if (!isUnlocked || data.cycleTime <= 0) return 0;

        if (IsCashFull)
        {
            _cycleTimer = 0; // каса повна — бізнес стоїть
        }
        else
        {
            _cycleTimer += dt;
            double cycles = Math.Floor(_cycleTimer / data.cycleTime);
            if (cycles > 0)
            {
                _cycleTimer -= cycles * data.cycleTime;
                AddToCash(IncomePerCycle * cycles);
            }
        }

        if (!hasManager) return 0;

        _managerTimer += dt;
        if (_managerTimer < MANAGER_COLLECT_INTERVAL) return 0;
        _managerTimer = 0;
        return TakeCash();
    }

    // Дохід за час, коли гра була закрита. Без менеджера росте лише каса (до ліміту),
    // з менеджером — каса щохвилини переноситься на рахунок, тож повертаємо зібране.
    public double ApplyOffline(double seconds)
    {
        if (!isUnlocked || seconds <= 0) return 0;

        if (!hasManager)
        {
            AddToCash(IncomePerSecond * seconds);
            return 0;
        }

        // Каса обмежує те, скільки можна зібрати за один прихід менеджера.
        // Якщо цикл довший за хвилину, за один прихід буває цілий цикл.
        double interval = Math.Max(MANAGER_COLLECT_INTERVAL, data.cycleTime);
        double perVisit = Math.Min(IncomePerSecond * interval, data.cashRegisterMax);
        return TakeCash() + perVisit * (seconds / interval);
    }

    public double TakeCash()
    {
        double amount = cashRegister;
        cashRegister = 0;
        return amount;
    }

    private void AddToCash(double amount)
    {
        // Math.Max: якщо ліміт зменшили в балансі, вже накопичене не згорає
        cashRegister = Math.Max(cashRegister, Math.Min(cashRegister + amount, data.cashRegisterMax));
    }
}
