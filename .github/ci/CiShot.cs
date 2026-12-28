using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Лише для пробної збірки: проходить екранами й робить знімки
public class CiShot : MonoBehaviour
{
    static string Arg(string name)
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        if (Arg("-shots") == null) return;
        var o = new GameObject("CiShot");
        DontDestroyOnLoad(o);
        o.AddComponent<CiShot>();
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForSecondsRealtime(0.7f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Arg("-shots") + "/" + name + ".png");
        yield return new WaitForSecondsRealtime(0.7f);
    }

    static void Tab(int i) =>
        FindObjectOfType<BottomNavUI>().GetComponentsInChildren<Button>()[i].onClick.Invoke();

    static void State(string when)
    {
        var gm = GameManager.Instance;
        foreach (var b in gm.branches)
            if (b.IsOpen)
                foreach (var s in b.Businesses)
                    if (s.isUnlocked)
                        Debug.Log($"CISTATE {when} {b.data.branchNameKey} {b.branchMoney:0} {s.data.businessName} L{s.level} till{s.tillLevel} m{s.hasManager} schemes{gm.Events.State.schemes.Count} prot{gm.Events.State.protections.Count} lang {Language.Current}");
        Debug.Log($"CISTATE {when} open {gm.OpenBranchCount} unity {Application.unityVersion} gfx {SystemInfo.graphicsDeviceVersion}");
    }

    static void Press(string text)
    {
        foreach (var b in FindObjectsOfType<Button>())
        {
            var t = b.GetComponentInChildren<TMPro.TMP_Text>();
            if (t != null && t.text.Contains(text)) { b.onClick.Invoke(); return; }
        }
        Debug.Log("CISTATE Exception no button " + text);
    }

    static void Scroll(float to)
    {
        foreach (var s in FindObjectOfType<ShopScreenUI>().GetComponentsInChildren<ScrollRect>()) if (s.vertical) s.verticalNormalizedPosition = to;
    }

    static void Close(string name) { var o = GameObject.Find(name); if (o != null) DestroyImmediate(o); else Debug.Log("CISTATE Exception no " + name); }

    IEnumerator Shop3(string p)
    {
        for (int i = 0; i < 3; i++)
        {
            ShopScreenUI.Open(i); yield return Shot(p + i + "a"); Scroll(0); yield return Shot(p + i + "b");
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        var food = System.Array.Find(gm.branches, b => b.data.branchNameKey == "branch_food");
        var k = food.Businesses[0];
        if (Arg("-play") == null)
        {
            State("loaded");
            Debug.Log($"CISTATE loaded kum {gm.Shop.State.kum} gold {gm.Shop.State.goldManager} sets {gm.Shop.State.sets.Count} active {gm.Shop.State.activeSet} signs {gm.Shop.State.ownSigns} name {k.signName} diamonds {gm.diamonds} gap {gm.Events.InspectionGap}");
            yield return Shot("0_loaded");
            Application.Quit(); yield break;
        }
        Language.Choose("uk");
        yield return new WaitForSecondsRealtime(1);
        gm.StartWith(food); food.AddMoney(1e6);
        FindObjectOfType<MainUI>().Rebuild(); foreach (var t in FindObjectsOfType<Tutorial>()) Destroy(t.gameObject);
        Tab(0); yield return Shot("00_header");
        GameObject.Find("ShopButton").GetComponent<Button>().onClick.Invoke();
        Debug.Log("CISTATE shop open " + FindObjectOfType<ShopScreenUI>());
        Close("Shop");
        yield return Shop3("uk");

        // Вивіска й пробна покупка
        ShopScreenUI.Open(2); yield return null;
        FindObjectOfType<TMPro.TMP_InputField>().text = "Борщ у Галі"; yield return Shot("v0_sign");
        Scroll(0); yield return Shot("v0_sign_low");
        Press("Купити власні"); yield return Shot("v1_buy"); Press("Купити за"); yield return null; Scroll(0); yield return Shot("v2_signs_owned");
        Press("Змінити"); yield return Shot("v3_rename");
        FindObjectOfType<TMPro.TMP_InputField>().text = "Борщ у Галі"; Press("Зберегти"); yield return null;
        Debug.Log("CISTATE renamed " + k.signName);
        ShopScreenUI.Open(1); yield return null; Press("Подивитися"); yield return Shot("v4_video"); yield return new WaitForSecondsRealtime(4);
        Debug.Log($"CISTATE diamonds {gm.diamonds} left {gm.Shop.VideosLeft}");
        ShopScreenUI.Open(0); yield return null; Press("99"); yield return null; Press("Купити за"); yield return Shot("v5_kum_owned");
        Debug.Log("CISTATE kum " + gm.Shop.State.kum + " gap " + gm.Events.InspectionGap);
        Close("Shop");

        // Вікна з діамантами
        gm.diamonds = 0; k.hasManager = true; k.level = 25;
        food.Unlock(food.Businesses[1]); gm.PretendClosed(5); yield return Shot("w1_offline_video");
        double m0 = food.branchMoney; Press("Відео"); yield return new WaitForSecondsRealtime(4.5f); Debug.Log($"CISTATE doubled +{food.branchMoney - m0} diamonds {gm.diamonds} popup {GameObject.Find("OfflinePopup")}");
        yield return Shot("w1_after");
        gm.AddDiamonds(5); gm.PretendClosed(5); yield return Shot("w2_offline_diamond"); Press("Забрати"); yield return null;
        gm.ToggleScheme(food, Schemes.For("branch_food")[1]);
        gm.Shop.State.kum = false;
        gm.TriggerEvent("sanitary"); yield return Shot("w3_fine"); Press("Скасувати"); yield return Shot("w3_after"); 
        gm.diamonds = 0; gm.TriggerEvent("fridge"); yield return Shot("w4_accident"); gm.Events.State.hasPending = false;
        FindObjectOfType<MainUI>().Rebuild();
        foreach (var o in FindObjectsOfType<Canvas>()) Debug.Log("CISTATE canvas " + o.name);
        yield return Shot("w5");

        // Набори на вулиці
        gm.dollars = 1e15;
        foreach (var br in gm.branches) { gm.dollars = 1e15; gm.OpenBranch(br); foreach (var x in br.Businesses) { x.isUnlocked = true; x.level = 25; } }
        foreach (var set in Shop.Sets) gm.Deliver(set);
        string[] where = { "branch_it", "branch_agro", "branch_medicine", "branch_hotels" };
        for (int i = 0; i < 4; i++)
        {
            gm.UseSet(Shop.Sets[i]); gm.SetCurrentBranch(System.Array.Find(gm.branches, b => b.data.branchNameKey == where[i]));
            FindObjectOfType<MainUI>().Rebuild(); Tab(0); yield return Shot("s_" + Shop.Sets[i].id);
        }
        gm.UseSet(null); gm.SetCurrentBranch(food); FindObjectOfType<MainUI>().Rebuild(); Tab(0); yield return Shot("s_none");
        gm.Shop.State.kum = false; gm.UseSet(Shop.Sets[0]); gm.diamonds = 7;
        ShopScreenUI.Open(1); yield return null; Scroll(0); gm.OrderStory(); yield return Shot("s_story"); Close("Shop");

        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1); FindObjectOfType<MainUI>().Rebuild();
            gm.Shop.State.sets.Clear(); gm.Shop.State.ownSigns = false; gm.Shop.State.goldManager = false; gm.Shop.State.storyDay = 0;
            yield return Shop3(l); Close("Shop");
            gm.diamonds = 0; gm.PretendClosed(5); yield return Shot(l + "_offline_video"); 
            foreach (var n in new[] { "OfflinePopup", "MoodPopup" }) { var o = GameObject.Find(n); if (o) DestroyImmediate(o); }
            gm.TriggerEvent("sanitary"); yield return Shot(l + "_fine"); gm.Events.State.hasPending = false; FindObjectOfType<MainUI>().Rebuild();
            { var o = GameObject.Find("EventPopup"); if (o) DestroyImmediate(o); }
        }
        Language.Choose("uk");
        gm.Deliver(Shop.Kum); gm.Deliver(Shop.GoldManager); gm.Deliver(Shop.AllSets); gm.Deliver(Shop.OwnSigns); gm.UseSet(Shop.Sets[2]);
        SaveSystem.Save(); State("saved");
        Application.Quit();
    }
}
