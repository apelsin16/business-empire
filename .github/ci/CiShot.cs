using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    // Справжній дотик через EventSystem: що під пальцем, те й отримує подію
    static bool Press(Button b, string what)
    {
        if (b == null) { Debug.Log("CISTATE Exception no button " + what); return false; }
        var es = UnityEngine.EventSystems.EventSystem.current;
        var c = new Vector3[4];
        ((RectTransform)b.transform).GetWorldCorners(c);
        var e = new UnityEngine.EventSystems.PointerEventData(es) { position = (c[0] + c[2]) / 2 };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(e, hits);
        var got = hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<Button>();
        if (got != b) Debug.Log($"CISTATE Exception {what} covered by {(hits.Count == 0 ? "nothing" : hits[0].gameObject.name)}");
        b.onClick.Invoke();
        return true;
    }
    static Button ByText(string text) => FindObjectsOfType<Button>()
        .LastOrDefault(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == text));
    static void Tap(string text) => Press(ByText(text), text);
    static void Tab(int i) => Press(FindObjectOfType<BottomNavUI>().GetComponentsInChildren<Button>()[i], "nav" + i);
    static BusinessCard Card(int i) => FindObjectsOfType<BusinessCard>().OrderByDescending(c => c.transform.position.y).ElementAt(i);
    static Button In(int card, string name) => Card(card).GetComponentsInChildren<Button>().First(b => b.name == name);
    static void Look(string when)
    {
        var f = GameManager.Instance.currentBranch;
        Debug.Log($"CISTATE {when}: money {f.branchMoney:0} mode {BuyMode.Current} " + string.Join(" ", f.Businesses.Select(b => $"{b.data.businessName}={b.isUnlocked}/{b.customers}/{b.TargetsReached}")));
        foreach (var t in FindObjectsOfType<TMP_Text>()) if (t.isTextOverflowing) Debug.Log($"CISTATE overflow: {t.text}");
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null) { Look("loaded"); yield return Shot("z_loaded"); Application.Quit(); yield break; }
        Language.Choose("uk");
        yield return new WaitForSecondsRealtime(1);
        var food = System.Array.Find(gm.branches, b => b.data.branchNameKey == "branch_food");
        gm.StartWith(food);
        FindObjectOfType<MainUI>().Rebuild();
        yield return new WaitForSecondsRealtime(1);
        var tutorial = FindObjectOfType<Tutorial>();
        if (tutorial == null) Debug.Log("CISTATE Exception no tutorial");
        else
        {
            for (int i = 0; i < 3; i++) { ByText($"{Loc.T("tutorial_next")} {i + 1}/8").onClick.Invoke(); yield return null; }
            yield return Shot("01_tutorial");
            Destroy(tutorial.gameObject); gm.FinishTutorial();
        }
        yield return null;
        yield return Shot("02_start"); Look("start");
        Press(In(0, BusinessCard.CUSTOMERS), "attract"); Look("one");
        Tap("МАКС"); yield return null;
        yield return Shot("03_max");
        Press(In(0, BusinessCard.CUSTOMERS), "attract");
        yield return new WaitForSecondsRealtime(0.45f); yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Arg("-shots") + "/04_banner.png"); yield return new WaitForSecondsRealtime(2);
        yield return Shot("05_after"); Look("max");
        food.AddMoney(5e5); food.HireManager(food.Businesses[0]); food.Unlock(food.Businesses[1]); Tap("×10"); yield return null;
        Press(In(1, BusinessCard.CUSTOMERS), "attract cafe"); Press(In(1, BusinessCard.CUSTOMERS), "attract cafe");
        yield return new WaitForSecondsRealtime(2); yield return Shot("06_two"); Look("ten");
        Press(In(0, "Target"), "target"); yield return Shot("07_targets"); Tap(Loc.T("close")); yield return null;
        food.AddMoney(1e13);
        foreach (var b in food.Businesses) { food.Unlock(b); food.AttractCustomers(b, b.MaxCustomers - b.customers - (b == food.Businesses[0] || b == food.Businesses[2] ? 1 : 0)); }
        yield return null; Press(In(0, BusinessCard.CUSTOMERS), "last");
        yield return new WaitForSecondsRealtime(0.6f); yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Arg("-shots") + "/08_legend.png"); yield return new WaitForSecondsRealtime(5);
        yield return Shot("09_legend_after");
        FindObjectsOfType<ScrollRect>().First(s => s.vertical).verticalNormalizedPosition = 0.45f; yield return Shot("10_lower"); Look("legend");
        FindObjectsOfType<ScrollRect>().First(s => s.vertical).verticalNormalizedPosition = 0; yield return Shot("11_bottom");
        Press(GameObject.Find("AllBranches").GetComponent<Button>(), "all"); yield return Shot("12_all");
        Tab(1); yield return Shot("13_managers"); Tab(0);
        SaveSystem.Save();
        food.Businesses[0].customers = 74; food.Businesses[1].customers = 30;
        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1);
            FindObjectOfType<MainUI>().Rebuild(); yield return null; yield return Shot("14_" + l); Look(l);
        }
        food.Businesses[0].customers = 200; Language.Choose("uk"); SaveSystem.Save();
        Application.Quit();
    }
}
