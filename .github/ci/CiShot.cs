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

    IEnumerator Start()
    {
        yield return Shot("0_launch");
        yield return new WaitForSecondsRealtime(3);
        var gm = GameManager.Instance;
        State("start");
        if (Arg("-play") != null)
        {
            Language.Choose("uk");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("1_inherit");
            var food = System.Array.Find(gm.branches, b => b.data.branchNameKey == "branch_food");
            gm.StartWith(food);
            food.AddMoney(1e6);
            for (int i = 0; i < 15; i++) food.Upgrade(food.Businesses[0]);
            food.Unlock(food.Businesses[1]);
            food.HireManager(food.Businesses[0]);
            food.ExpandTill(food.Businesses[0]);
            gm.BuyProtection(EventDefinitions.Protections[1]);
            gm.ToggleScheme(food, Schemes.For("branch_food")[1]);
            FindObjectOfType<MainUI>().Rebuild();
            yield return Shot("6_profile");
            Tab(1); yield return Shot("3_managers");
            Tab(2); yield return Shot("4_finances");
            Tab(3); yield return Shot("5_forbes");
            Tab(0); yield return Shot("2_business");
            foreach (var s in FindObjectsOfType<ScrollRect>()) if (s.vertical) s.verticalNormalizedPosition = 0;
            yield return Shot("7_schemes");
            gm.TriggerEvent("labour");
            yield return Shot("8_event");
            gm.Events.State.hasPending = false;
            SaveSystem.Save();
            State("saved");
        }
        else
        {
            Tab(0); yield return Shot("9_loaded");
            Language.Choose("de");
            FindObjectOfType<MainUI>().Rebuild();
            Tab(0); yield return Shot("9_german");
            Language.Choose("uk");
        }
        Application.Quit();
    }
}
