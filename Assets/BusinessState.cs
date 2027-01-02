using System;
using UnityEngine;

// Стан одного бізнесу. Живе у Branch, а не в UI-панелі:
// панелі знищуються при зміні таба, а бізнес має працювати далі.
public class BusinessState
{
    // У скільки разів росте дохід на кожній цілі. Від цього залежить темп, див. GameManager.BranchCosts
    public static readonly double[] TargetFactors = { 2, 2, 3, 3 };

    public const double MANAGER_COLLECT_INTERVAL = 10;  // як часто менеджер забирає касу, поки гру відкрито

    // GDD 10.3: касу розширюють окремою покупкою, для кіоску "до 2000 за 300"
    private const double TILL_GROWTH     = 2;
    private const double TILL_COST_SHARE = 0.3; // частка від поточного розміру каси
    private const double TILL_CUSTOMERS  = 10;  // на стількох клієнтів розрахована каса, від якої починає бізнес

    // Премія: дохід за стільки секунд, але не менше за мінімум (GDD 10.3 і 10.5)
    private const double SAD_BONUS_SECONDS    = 5 * 60;
    private const double SAD_BONUS_MIN        = 500;
    private const double STRIKE_BONUS_SECONDS = 15 * 60;
    private const double STRIKE_BONUS_MIN     = 2000;

    private const double BOREDOM_SECONDS = 5 * 60; // за стільки часу в грі нудьга минає

    public readonly BusinessData data;

    public string signName; // назва на вивісці, своя в кожного гравця

    public bool   isUnlocked;
    public int    customers = 1;
    public double cashRegister;
    public bool   hasManager;
    public ManagerMood mood;
    public int    tillLevel;    // скільки разів розширено касу
    public bool   ownsPremises; // приміщення викуплено: замість оренди невеликий податок

    // Бонуси синергій і подій, їх виставляє GameManager.RefreshBonuses
    public double incomeFactor      = 1;
    public double customerCostFactor = 1;
    public double profitFactor      = 1; // див. Branch.ProfitFactor
    public double cashFactor        = 1; // знахідки збільшують і касу, інакше більший дохід у неї не вмістився б

    // Наслідки подій: до якого часу (unix), 0 = не діє
    public long stoppedUntil;
    public long frozenUntil;

    public bool IsStopped    => stoppedUntil > 0; // не заробляє
    public bool IsCashFrozen => frozenUntil > 0;  // касу не можна забрати

    private double _cycleTimer;
    private double _managerTimer;
    private double _moodTimer;

    public BusinessState(BusinessData data)
    {
        this.data = data;
        signName  = BusinessNames.Pick(data.businessName);
    }

    // ---- Клієнти й цілі ----

    // На скількох клієнтах можна відкрити наступний бізнес гілки: на другій цілі
    public int  OpensNextAt => data.targets[1];
    public bool OpensNext   => isUnlocked && customers >= OpensNextAt;
    public int MaxCustomers => data.targets[data.targets.Length - 1];

    // Скільки цілей уже досягнуто
    public int TargetsReached
    {
        get
        {
            int count = 0;
            while (count < data.targets.Length && customers >= data.targets[count]) count++;
            return count;
        }
    }

    // Усі цілі досягнуто, далі бізнес не росте
    public bool IsLegendary => isUnlocked && customers >= MaxCustomers;

    // Скільки шляху від попередньої цілі до наступної пройдено, 0…1
    public double TargetProgress
    {
        get
        {
            int reached = TargetsReached;
            if (reached == data.targets.Length) return 1;
            double from = reached > 0 ? data.targets[reached - 1] : 0;
            return (customers - from) / (data.targets[reached] - from);
        }
    }

    private double TargetFactor
    {
        get
        {
            double factor = 1;
            for (int i = TargetsReached - 1; i >= 0; i--) factor *= TargetFactors[i];
            return factor;
        }
    }

    // Кожен клієнт дорожчий за попереднього, тож ціна гурту — сума геометричної прогресії
    public double CustomersCost(int count) => NextCustomerCost
        * (Math.Pow(data.customerCostGrowth, count) - 1) / (data.customerCostGrowth - 1);

    private double NextCustomerCost =>
        data.customerCost * Math.Pow(data.customerCostGrowth, customers) * customerCostFactor;

    // На скількох клієнтів вистачить грошей
    public int AffordableCustomers(double money)
    {
        double growth = data.customerCostGrowth;
        double count  = Math.Floor(Math.Log(1 + money * (growth - 1) / NextCustomerCost) / Math.Log(growth));
        int result = (int)Math.Min(MaxCustomers - customers, Math.Max(0, count));
        if (result > 0 && CustomersCost(result) > money) result--; // похибка логарифма
        return result;
    }

    // ---- Приміщення ----

    // Однакова ціна, хоч скільки зараз клієнтів: маленькому бізнесу зависока, великий окупить за день
    public double PremisesCost
    {
        get
        {
            const int TARGET = 2;
            if (data.cycleTime <= 0) return 0;
            double factor = 1;
            for (int i = 0; i <= TARGET; i++) factor *= TargetFactors[i];
            return Expenses.PremisesCost(data.baseIncome * data.targets[TARGET] * factor / data.cycleTime);
        }
    }

    public double MonthlyRent => IncomePerSecond * Expenses.MONTH * Expenses.Share(Expense.Rent);

    // За скільки місяців окупиться викуп із теперішнім доходом
    public int PremisesPayback
    {
        get
        {
            double saving = IncomePerSecond * Expenses.MONTH * Expenses.Saving;
            return saving > 0 ? (int)Math.Min(999, Math.Ceiling(PremisesCost / saving)) : 999;
        }
    }

    // ---- Дохід ----

    // Без синергій, подій і настрою менеджера: від нього рахують штрафи
    public double BaseIncomePerSecond => data.cycleTime > 0 ? OwnIncomePerCycle / data.cycleTime : 0;

    private double OwnIncomePerCycle => data.baseIncome * customers * TargetFactor;

    // Дохід, коли менеджер задоволений
    private double FullIncomePerCycle => OwnIncomePerCycle * incomeFactor;

    public double IncomePerCycle  => FullIncomePerCycle * (hasManager ? ManagerMoods.IncomeFactor(mood) : 1);
    public double IncomePerSecond => data.cycleTime > 0 ? IncomePerCycle / data.cycleTime : 0;
    public double ManagerCost     => data.managerHireCost * customers;

    public bool NeedsBonus => isUnlocked && hasManager && mood >= ManagerMood.Sad;

    public double BonusCost
    {
        get
        {
            if (!NeedsBonus || data.cycleTime <= 0) return 0;
            double perSecond = FullIncomePerCycle / data.cycleTime * profitFactor;
            return mood == ManagerMood.Strike
                ? Math.Max(STRIKE_BONUS_MIN, perSecond * STRIKE_BONUS_SECONDS)
                : Math.Max(SAD_BONUS_MIN, perSecond * SAD_BONUS_SECONDS);
        }
    }

    // Росте разом із доходом, інакше після кількох цілей він у касу не вмістився б
    private double OwnCashMax => data.cashRegisterMax * Math.Max(1, customers / TILL_CUSTOMERS)
        * TargetFactor * Math.Pow(TILL_GROWTH, tillLevel);
    public double CashMax    => OwnCashMax * cashFactor;
    public double TillCost   => OwnCashMax * TILL_COST_SHARE;
    public bool   IsCashFull => cashRegister >= CashMax;

    // "Кав'ярня «Друга кава»"; назву, що вже має лапки, у другі не беремо
    public string FullName => signName.Contains("«")
        ? $"{Loc.T(data.businessName)}: {signName}"
        : $"{Loc.T(data.businessName)} «{signName}»";

    // Скільки лишилося до наступних грошей у касі; 0, коли бізнес стоїть
    public double SecondsToIncome => IsCashFull || IsStopped || data.cycleTime <= 0
        ? 0 : data.cycleTime - _cycleTimer;

    // Просуває бізнес на dt секунд. Повертає суму, яку менеджер переніс на рахунок гілки.
    public double Tick(double dt)
    {
        if (!isUnlocked || data.cycleTime <= 0) return 0;

        if (CanHurry) Hurry(dt);
        else _cycleTimer = 0; // бізнес стоїть

        if (hasManager) PassBoredom(dt);
        if (!hasManager || IsCashFrozen) return 0;

        _managerTimer += dt;
        // Повної каси менеджер не чекає: забирає, щойно наступні гроші не вмістяться
        bool noRoom = cashRegister > 0 && cashRegister + IncomePerCycle > CashMax;
        if (_managerTimer < MANAGER_COLLECT_INTERVAL && !noRoom) return 0;
        _managerTimer = 0;
        return TakeCash();
    }

    // Чи йде зараз час до прибутку
    public bool CanHurry => isUnlocked && !IsCashFull && !IsStopped && data.cycleTime > 0;

    // Просуває лише час до прибутку. Повертає гроші, що від цього прийшли в касу
    public double Hurry(double seconds)
    {
        if (!CanHurry) return 0;
        _cycleTimer += seconds;
        double cycles = Math.Floor(_cycleTimer / data.cycleTime);
        if (cycles <= 0) return 0;

        _cycleTimer -= cycles * data.cycleTime;
        double before = cashRegister;
        AddToCash(IncomePerCycle * cycles);
        return cashRegister - before;
    }

    void PassBoredom(double dt)
    {
        if (mood != ManagerMood.Bored) return;
        _moodTimer += dt;
        if (_moodTimer < BOREDOM_SECONDS) return;
        _moodTimer = 0;
        mood = ManagerMood.Happy;
    }

    // Власника довго не було. Настрій може лише погіршитися, повертає його премія
    public void MissOwner(double seconds)
    {
        var after = ManagerMoods.AfterAway(seconds);
        if (!isUnlocked || !hasManager || after <= mood) return;
        mood = after;
        _moodTimer = 0;
    }

    // Дохід за час, коли гра була закрита. Без менеджера росте лише каса (до ліміту),
    // з менеджером — каса одразу переноситься на рахунок, тож повертаємо зібране.
    public double ApplyOffline(double seconds)
    {
        if (!isUnlocked || seconds <= 0) return 0;

        if (!hasManager || IsCashFrozen)
        {
            AddToCash(IsStopped ? 0 : IncomePerSecond * seconds);
            return 0;
        }

        // З менеджером каса обмежує лише дохід за один цикл
        double earned = IsStopped || data.cycleTime <= 0
            ? 0 : Math.Min(IncomePerCycle, CashMax) * (seconds / data.cycleTime);
        return TakeCash() + earned;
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
        cashRegister = Math.Max(cashRegister, Math.Min(cashRegister + amount, CashMax));
    }
}
