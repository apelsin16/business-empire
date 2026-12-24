using UnityEngine;

public static class SaveSystem
{
    private const string KEY_MONEY    = "personalMoney";
    private const string KEY_DIAMONDS = "diamonds";
    private const string KEY_FORBES   = "forbesRank";

    public static void Save()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        PlayerPrefs.SetString(KEY_MONEY,    gm.personalMoney.ToString("R"));
        PlayerPrefs.SetInt   (KEY_DIAMONDS, gm.diamonds);
        PlayerPrefs.SetInt   (KEY_FORBES,   gm.forbesRank);

        if (gm.branches == null) { PlayerPrefs.Save(); return; }

        for (int i = 0; i < gm.branches.Length; i++)
        {
            var branch = gm.branches[i];
            if (branch == null) continue;

            PlayerPrefs.SetString($"branch_{i}_money",    branch.branchMoney.ToString("R"));
            PlayerPrefs.SetInt   ($"branch_{i}_unlocked", branch.isUnlocked ? 1 : 0);

            var businesses = branch.GetComponentsInChildren<Business>(true);
            for (int j = 0; j < businesses.Length; j++)
            {
                string prefix = $"b_{i}_{j}";
                var b = businesses[j];
                PlayerPrefs.SetInt   ($"{prefix}_unlocked",    b.isUnlocked    ? 1 : 0);
                PlayerPrefs.SetInt   ($"{prefix}_level",       b.level);
                PlayerPrefs.SetString($"{prefix}_cash",        b.cashRegister.ToString("R"));
                PlayerPrefs.SetInt   ($"{prefix}_manager",     b.hasManager    ? 1 : 0);
                PlayerPrefs.SetInt   ($"{prefix}_collection",  b.hasCollection ? 1 : 0);
            }
        }

        PlayerPrefs.Save();
        Debug.Log("[SaveSystem] Збережено");
    }

    public static void Load()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.personalMoney = ParseDouble(PlayerPrefs.GetString(KEY_MONEY, "0"));
        gm.diamonds      = PlayerPrefs.GetInt(KEY_DIAMONDS, 0);
        gm.forbesRank    = PlayerPrefs.GetInt(KEY_FORBES,   999);

        if (gm.branches == null) return;

        for (int i = 0; i < gm.branches.Length; i++)
        {
            var branch = gm.branches[i];
            if (branch == null) continue;

            branch.branchMoney = ParseDouble(PlayerPrefs.GetString($"branch_{i}_money", "0"));
            branch.isUnlocked  = PlayerPrefs.GetInt($"branch_{i}_unlocked", 0) == 1;

            var businesses = branch.GetComponentsInChildren<Business>(true);
            for (int j = 0; j < businesses.Length; j++)
            {
                string prefix = $"b_{i}_{j}";
                var b = businesses[j];
                b.isUnlocked    = PlayerPrefs.GetInt   ($"{prefix}_unlocked",   0) == 1;
                b.level         = PlayerPrefs.GetInt   ($"{prefix}_level",      1);
                b.cashRegister  = ParseDouble(PlayerPrefs.GetString($"{prefix}_cash", "0"));
                b.hasManager    = PlayerPrefs.GetInt   ($"{prefix}_manager",    0) == 1;
                b.hasCollection = PlayerPrefs.GetInt   ($"{prefix}_collection", 0) == 1;
            }
        }

        Debug.Log($"[SaveSystem] Завантажено");
    }

    public static void DeleteAll()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("[SaveSystem] Дані видалені");
    }

    private static double ParseDouble(string s)
    {
        return double.TryParse(s,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out double val) ? val : 0;
    }
}
