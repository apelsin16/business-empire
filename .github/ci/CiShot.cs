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

    static void Scroll(float to)
    {
        foreach (var s in FindObjectOfType<ForbesScreenUI>().GetComponentsInChildren<ScrollRect>()) s.verticalNormalizedPosition = to;
    }

    static GameButton CardButton(int card) =>
        FindObjectOfType<ForbesScreenUI>().GetComponentsInChildren<LuxuryCard>()[card].GetComponentInChildren<GameButton>(true);

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") != null)
        {
            Language.Choose("uk");
            yield return new WaitForSecondsRealtime(1);
            var food = System.Array.Find(gm.branches, b => b.data.branchNameKey == "branch_food");
            gm.StartWith(food);
            gm.FinishTutorial();
            food.AddMoney(3.2e6);
            FindObjectOfType<MainUI>().Rebuild();
            yield return null;
            Tab(3); yield return Shot("1_poor");
            Debug.Log($"CISTATE poor button {CardButton(0).interactable}");
            gm.AddDollars(400e6);
            double before = gm.GetTotalAssets();
            Debug.Log($"CISTATE rich button {CardButton(0).interactable}");
            for (int i = 0; i < 2; i++) CardButton(0).onClick.Invoke();
            yield return Shot("2_hut_walls_toast");
            for (int i = 0; i < 2; i++) CardButton(0).onClick.Invoke();
            for (int i = 0; i < 2; i++) CardButton(1).onClick.Invoke();
            CardButton(2).onClick.Invoke(); CardButton(3).onClick.Invoke(); CardButton(4).onClick.Invoke();
            Debug.Log($"CISTATE spent {gm.Luxury.State.spent} dollars {gm.dollars} assets kept {System.Math.Abs(before - gm.GetTotalAssets()) < 1}");
            yield return new WaitForSecondsRealtime(4);
            for (int i = 0; i <= 5; i++) { Scroll(1 - i / 5f); yield return Shot("3_scroll" + i); }
            foreach (var group in new[] { Luxury.Building, Luxury.Vehicles, Luxury.Homes })
                foreach (var item in group)
                    for (int k = 0; k <= item.costs.Length; k++)
                        if (Resources.Load<Sprite>("Luxury/" + item.Picture(k)) == null) Debug.Log("CISTATE NO ART Exception " + item.Picture(k));
            Tab(0); yield return Shot("4_business");
            SaveSystem.Save();
            State("saved");
        }
        else
        {
            Debug.Log($"CISTATE loaded spent {gm.Luxury.State.spent}");
            foreach (var l in new[] { "de", "en" })
            {
                Language.Choose(l); yield return new WaitForSecondsRealtime(1);
                FindObjectOfType<MainUI>().Rebuild(); yield return null;
                Tab(3); yield return Shot("5_" + l); Scroll(0.75f); yield return Shot("5_" + l + "_cars");
            }
            Language.Choose("uk");
        }
        Application.Quit();
    }
}
