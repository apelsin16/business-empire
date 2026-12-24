using System;
using System.Collections.Generic;
using UnityEngine;

// Збереження одним JSON у PlayerPrefs. Гілки й бізнеси шукаються за ключем,
// а не за індексом, тож нові гілки можна додавати, не ламаючи старі збереження.
public static class SaveSystem
{
    private const string KEY_SAVE = "save_v1";

    [Serializable]
    private class SaveData
    {
        public long savedAtUnix;
        public double personalMoney;
        public int diamonds;
        public int forbesRank;
        public EventsState events;
        public List<BranchSave> branches = new List<BranchSave>();
    }

    [Serializable]
    private class BranchSave
    {
        public string key;
        public double money;
        public bool unlocked;
        public List<BusinessSave> businesses = new List<BusinessSave>();
    }

    [Serializable]
    private class BusinessSave
    {
        public string key;
        public bool unlocked;
        public int level;
        public double cash;
        public bool manager;
    }

    public static void Save()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        var save = new SaveData
        {
            savedAtUnix   = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            personalMoney = gm.personalMoney,
            diamonds      = gm.diamonds,
            forbesRank    = gm.forbesRank,
            events        = gm.Events.State
        };

        foreach (var branch in gm.branches)
        {
            if (branch == null || branch.data == null) continue;
            var branchSave = new BranchSave
            {
                key = branch.data.branchNameKey,
                money = branch.branchMoney,
                unlocked = branch.isUnlocked
            };
            foreach (var b in branch.Businesses)
                branchSave.businesses.Add(new BusinessSave
                {
                    key = b.data.businessName,
                    unlocked = b.isUnlocked,
                    level = b.level,
                    cash = b.cashRegister,
                    manager = b.hasManager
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
        gm.Events.Init(save?.events, GameManager.Now);
        if (save == null) return 0;

        gm.personalMoney = save.personalMoney;
        gm.diamonds      = save.diamonds;
        gm.forbesRank    = save.forbesRank;

        foreach (var branch in gm.branches)
        {
            if (branch == null || branch.data == null) continue;
            var branchSave = save.branches.Find(s => s.key == branch.data.branchNameKey);
            if (branchSave == null) continue;

            branch.branchMoney = branchSave.money;
            branch.isUnlocked  = branchSave.unlocked;
            foreach (var b in branch.Businesses)
            {
                var businessSave = branchSave.businesses.Find(s => s.key == b.data.businessName);
                if (businessSave == null) continue;
                b.isUnlocked   = businessSave.unlocked;
                b.level        = Math.Max(1, businessSave.level);
                b.cashRegister = businessSave.cash;
                b.hasManager   = businessSave.manager;
            }
        }

        // Годинник на пристрої могли перевести назад
        return Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - save.savedAtUnix);
    }

    public static void DeleteAll() => PlayerPrefs.DeleteKey(KEY_SAVE);
}
