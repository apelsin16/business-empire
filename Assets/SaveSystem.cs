using System;
using System.Collections.Generic;
using UnityEngine;

// Збереження одним JSON у PlayerPrefs. Гілки й бізнеси шукаються за ключем,
// а не за індексом, тож нові гілки можна додавати, не ламаючи старі збереження.
public static class SaveSystem
{
    private const string KEY_SAVE   = "save_v1";
    private const string KEY_BACKUP = "save_v1_backup";

    // Збереження зі старшим номером не читаємо, і гра починається спочатку. Після виходу гри
    // в магазині номер не збільшувати: гравці втратять прогрес.
    // 2 — скинуто прогрес тестувальників, бо змінилися ціни, клієнти й темп гри
    // 3 — менший дохід великих бізнесів, більше клієнтів до відкриття наступного
    private const int VERSION = 4;

    // Прогрес щойно скинуто: гравцеві треба пояснити, куди він подівся
    public static bool WasReset { get; private set; }

    [Serializable]
    private class SaveData
    {
        public int version;
        public long savedAtUnix;
        public double personalMoney;
        public double dollars;
        public bool tutorialDone;
        public int diamonds;
        public int forbesRank;
        public bool freeBonus;
        public EventsState events;
        public ShopState shop;
        public LuxuryState luxury;
        public FindsState finds;
        public ElectionsState elections;
        public BankState bank;
        public CouncilState council;
        public SaleState sale;
        public long monthStart;
        public long payday;
        public int months;
        public List<BranchSave> branches = new List<BranchSave>();
    }

    [Serializable]
    private class BranchSave
    {
        public string key;
        public double money;
        public bool unlocked;
        public ExpensesState expenses;
        public List<BusinessSave> businesses = new List<BusinessSave>();
    }

    [Serializable]
    private class BusinessSave
    {
        public string key;
        public bool unlocked;
        public int customers;
        public double cash;
        public bool manager;
        public int till;
        public int mood;
        public string sign;
        public bool premises;
    }

    public static void Save()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        var save = new SaveData
        {
            version       = VERSION,
            savedAtUnix   = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            personalMoney = gm.personalMoney,
            dollars       = gm.dollars,
            tutorialDone  = gm.TutorialDone,
            diamonds      = gm.diamonds,
            forbesRank    = gm.forbesRank,
            freeBonus     = gm.HasFreeBonus,
            events        = gm.Events.State,
            shop          = gm.Shop.State,
            luxury        = gm.Luxury.State,
            finds         = gm.Finds.State,
            elections     = gm.Elections.State,
            bank          = gm.Bank.State,
            council       = gm.Council.State,
            sale          = gm.Sale.State,
            monthStart    = gm.MonthStart,
            payday        = gm.NextPayday,
            months        = gm.MonthsPassed
        };

        foreach (var branch in gm.branches)
        {
            if (branch == null || branch.data == null) continue;
            var branchSave = new BranchSave
            {
                key = branch.data.branchNameKey,
                money = branch.branchMoney,
                unlocked = branch.isUnlocked,
                expenses = branch.Expenses.State
            };
            foreach (var b in branch.Businesses)
                branchSave.businesses.Add(new BusinessSave
                {
                    key = b.data.businessName,
                    unlocked = b.isUnlocked,
                    customers = b.customers,
                    cash = b.cashRegister,
                    manager = b.hasManager,
                    till = b.tillLevel,
                    mood = (int)b.mood,
                    sign = b.signName,
                    premises = b.ownsPremises
                });
            save.branches.Add(branchSave);
        }

        PlayerPrefs.SetString(KEY_SAVE, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    // Повертає, скільки секунд минуло від збереження (0, якщо збереження немає)
    public static double Load()
    {
        var gm = GameManager.Instance;
        if (gm == null) return 0;

        var save = PlayerPrefs.HasKey(KEY_SAVE)
            ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KEY_SAVE))
            : null;
        WasReset = save != null && save.version < VERSION;
        if (WasReset) save = null;
        gm.Events.Init(save?.events, GameManager.Now);
        if (save == null) return 0;

        gm.personalMoney = save.personalMoney;
        gm.dollars       = save.dollars;
        gm.TutorialDone  = save.tutorialDone;
        gm.diamonds      = save.diamonds;
        gm.forbesRank    = save.forbesRank;
        gm.HasFreeBonus  = save.freeBonus;
        gm.Shop.Init(save.shop);
        gm.Luxury.Init(save.luxury);
        gm.Finds.Init(save.finds);
        gm.Elections.Init(save.elections);
        gm.Bank.Init(save.bank);
        gm.Council.Init(save.council);
        gm.Sale.Init(save.sale);
        gm.MonthStart    = save.monthStart;
        gm.NextPayday    = save.payday;
        gm.MonthsPassed  = save.months;

        foreach (var branch in gm.branches)
        {
            if (branch == null || branch.data == null) continue;
            var branchSave = save.branches.Find(s => s.key == branch.data.branchNameKey);
            if (branchSave == null) continue;

            branch.branchMoney = branchSave.money;
            branch.isUnlocked  = branchSave.unlocked;
            branch.Expenses.Init(branchSave.expenses);
            foreach (var b in branch.Businesses)
            {
                var businessSave = branchSave.businesses.Find(s => s.key == b.data.businessName);
                if (businessSave == null) continue;
                b.isUnlocked   = businessSave.unlocked;
                b.customers    = Math.Min(b.MaxCustomers, Math.Max(1, businessSave.customers));
                b.cashRegister = businessSave.cash;
                b.hasManager   = businessSave.manager;
                b.tillLevel    = businessSave.till;
                b.ownsPremises = businessSave.premises;
                b.mood         = (ManagerMood)businessSave.mood;
                // У старих збереженнях назви немає, тоді лишається щойно обрана
                if (!string.IsNullOrEmpty(businessSave.sign)) b.signName = businessSave.sign;
            }
        }

        // Годинник на пристрої могли перевести назад
        return Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - save.savedAtUnix);
    }

    // ---- Для меню перевірки: почати спочатку, не втративши прогрес ----

    public static bool HasBackup => PlayerPrefs.HasKey(KEY_BACKUP);

    // Копію робимо лише раз, щоб повторний початок не затер справжній прогрес
    public static void Backup()
    {
        if (!HasBackup) PlayerPrefs.SetString(KEY_BACKUP, PlayerPrefs.GetString(KEY_SAVE));
        PlayerPrefs.Save();
    }

    public static void StartOver()
    {
        Backup();
        PlayerPrefs.SetString(KEY_SAVE, ""); // порожнє = нова гра
        PlayerPrefs.Save();
    }

    public static void RestoreBackup()
    {
        PlayerPrefs.SetString(KEY_SAVE, PlayerPrefs.GetString(KEY_BACKUP));
        PlayerPrefs.DeleteKey(KEY_BACKUP);
        PlayerPrefs.Save();
    }
}
