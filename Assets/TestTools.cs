using UnityEngine;
using UnityEngine.SceneManagement;

// Кнопки для перевірки на телефоні: без них до Нацбанку й продажу імперії довелося б грати кілька тижнів.
// Є лише у збірках, де workflow Android або iPhone запущено з test_tools: він створює файл Resources/TestTools
public static class TestTools
{
    private const double MONEY = 1e12;

    private static bool Enabled => Resources.Load<TextAsset>("TestTools") != null;

    // rebuild будує екран заново: змінилося все одразу
    public static void Build(Transform panel, System.Action rebuild)
    {
        if (!Enabled) return;
        if (GameManager.Instance.OpenBranchCount > 0)
            Button(panel, "Перевірка: відкрити все", () =>
            {
                OpenEverything();
                rebuild();
            });
        if (SaveSystem.HasBackup)
            Button(panel, "Перевірка: повернути мій прогрес", () =>
            {
                SaveSystem.RestoreBackup();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
    }

    // Усі гілки, гроші й мандат Верховної Ради. Справжній прогрес лишається в копії
    static void OpenEverything()
    {
        var gm = GameManager.Instance;
        SaveSystem.Save();
        SaveSystem.Backup();
        foreach (var branch in gm.branches)
        {
            branch.isUnlocked   = true;
            branch.branchMoney += MONEY;
        }
        gm.dollars += MONEY;
        gm.Elections.State.level        = Elections.LEVELS;
        gm.Elections.State.mandateUntil = GameManager.Now + Elections.MANDATE_DAYS * 24 * 3600;
        gm.SyncCouncil();
        gm.NotifyBusinessesChanged();
        SaveSystem.Save();
    }

    static void Button(Transform panel, string text, UnityEngine.Events.UnityAction onClick)
    {
        var button = UIFactory.Button(panel, onClick);
        button.SetStyle(Theme.Earn);
        UIFactory.SetLabel(button, text);
    }
}
