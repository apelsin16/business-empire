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

    static T Private<T>(object o, string name) => (T)o.GetType()
        .GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(o);

    static void Hasten() => typeof(Courier).GetField("_wait",
        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
        .SetValue(FindObjectOfType<Courier>(), 0f);

    // Справжній дотик через EventSystem: що під пальцем, те й отримує подію
    static string Touch(Component target)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        var corners = new Vector3[4];
        ((RectTransform)target.transform).GetWorldCorners(corners);
        var e = new UnityEngine.EventSystems.PointerEventData(es) { position = (corners[0] + corners[2]) / 2 };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(e, hits);
        if (hits.Count == 0) return "nothing";
        UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, e, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        return hits[0].gameObject.name;
    }

    IEnumerator Catch(string shot)
    {
        Hasten();
        yield return new WaitForSecondsRealtime(2.2f);
        var runner = FindObjectOfType<CourierRunner>();
        if (runner == null) { Debug.Log("CISTATE NO COURIER Exception"); yield break; }
        if (shot != null) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Arg("-shots") + "/" + shot + ".png"); yield return null; yield return null; }
        double before = GameManager.Instance.currentBranch.branchMoney;
        string hit = Touch(runner);
        yield return null;
        var f = GameManager.Instance.Finds;
        Debug.Log($"CISTATE touch {hit} parcels {f.State.parcels} finds {f.State.found.Count} mult {f.Multiplier:0.00} boost {f.IsBoosted(GameManager.Now)} money +{GameManager.Instance.currentBranch.branchMoney - before:0} runner gone {FindObjectOfType<CourierRunner>() == null}");
    }

    static void ClosePopup()
    {
        var p = GameObject.Find("FindPopup");
        if (p != null) p.GetComponentInChildren<GameButton>().onClick.Invoke();
    }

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
            food.AddMoney(2e5);
            var k = food.Businesses[0]; for (int i = 0; i < 10; i++) food.Upgrade(k);
            food.HireManager(k); food.Unlock(food.Businesses[1]);
            FindObjectOfType<MainUI>().Rebuild();
            yield return null;
            Tab(3); yield return Shot("0_empty"); Tab(0);
            yield return Catch("1_courier");
            yield return Shot("2_popup"); ClosePopup();
            yield return Shot("3_badge");
            bool cash = false, boost = false;
            for (int i = 0; i < 25 && !(cash && boost); i++)
            {
                yield return Catch(null);
                bool popup = GameObject.Find("FindPopup") != null;
                bool now = gm.Finds.State.boostUntil - GameManager.Now > 57;
                if (popup) ClosePopup();
                else if (now && !boost) { boost = true; yield return Shot("4_boost"); }
                else if (!cash) { cash = true; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Arg("-shots") + "/5_cash.png"); yield return null; }
            }
            // утік: чи не лишається висіти
            Hasten(); yield return new WaitForSecondsRealtime(8); Debug.Log($"CISTATE missed gone {FindObjectOfType<CourierRunner>() == null}");
            Tab(3); yield return Shot("6_collection");
            Tab(0);
            while (!gm.Finds.IsComplete(Finds.Sets[0]) || !gm.Finds.IsComplete(Finds.Sets[3])) gm.OpenParcel();
            Tab(3); yield return Shot("7_sets");
            foreach (var set in Finds.Sets) foreach (var find in set.finds)
                if (FindPopup.Picture(find) == null) Debug.Log("CISTATE NO ART Exception " + find.id);
            FindPopup.ShowOwned(Finds.Sets[1].finds[1]); yield return Shot("8_owned"); ClosePopup();
            Tab(4); yield return Shot("9_rich");
            SaveSystem.Save();
            State("saved");
        }
        else
        {
            Debug.Log($"CISTATE loaded finds {gm.Finds.State.found.Count} mult {gm.Finds.Multiplier:0.00}");
            foreach (var l in new[] { "de", "en" })
            {
                Language.Choose(l); yield return new WaitForSecondsRealtime(1);
                FindObjectOfType<MainUI>().Rebuild(); yield return null;
                Tab(3); yield return Shot("a_" + l);
            }
            Language.Choose("uk");
        }
        Application.Quit();
    }
}
