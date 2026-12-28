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
            FindObjectOfType<MainUI>().Rebuild(); foreach (var t in FindObjectsOfType<Tutorial>()) Destroy(t.gameObject); Tab(0); yield return Shot("b_level1");
            {
                var k = food.Businesses[0]; food.HireManager(k); k.level = 13; k.cashRegister = k.CashMax; double was = food.branchMoney;
                yield return null; yield return null;
                Debug.Log($"CISTATE manager took {food.branchMoney - was} till {k.cashRegister} of {k.CashMax}");
                yield return Shot("m_card");
                was = food.branchMoney; yield return new WaitForSecondsRealtime(15);
                Debug.Log($"CISTATE after 15s took {food.branchMoney - was} till {k.cashRegister}");
                k.level = 1; k.hasManager = false; k.cashRegister = 0;
                var tap = GameObject.Find("Hurry").GetComponent<Button>();
                { var ev = UnityEngine.EventSystems.EventSystem.current; var pd = new UnityEngine.EventSystems.PointerEventData(ev) { position = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)tap.transform).TransformPoint(((RectTransform)tap.transform).rect.center)) };
                  var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); ev.RaycastAll(pd, hits);
                  Debug.Log("CISTATE touch hits " + (hits.Count > 0 ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject)?.name : "nothing")); }
                k.cashRegister = 0; double tl = k.SecondsToIncome;
                { var ev = UnityEngine.EventSystems.EventSystem.current; var r = (RectTransform)tap.transform;
                  foreach (var pt in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.8f) }) {
                  var pd = new UnityEngine.EventSystems.PointerEventData(ev) { position = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(new Vector2(Mathf.Lerp(r.rect.xMin, r.rect.xMax, pt.x), Mathf.Lerp(r.rect.yMin, r.rect.yMax, pt.y)))) };
                  var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); ev.RaycastAll(pd, hits);
                  if (hits.Count > 0) UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pd, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                  Debug.Log($"CISTATE a_click {pt} hits {(hits.Count > 0 ? hits[0].gameObject.name : "nothing")} left {tl} -> {k.SecondsToIncome} till {k.cashRegister}"); } }
                double left = k.SecondsToIncome; tap.onClick.Invoke();
                Debug.Log($"CISTATE hurry {left} -> {k.SecondsToIncome} till {k.cashRegister}");
                for (int n = 0; n < 3; n++) { tap.onClick.Invoke(); yield return new WaitForSecondsRealtime(0.18f); }
                yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Arg("-shots") + "/h_tap.png"); yield return new WaitForSecondsRealtime(0.5f);
                k.cashRegister = k.CashMax; yield return null; tap.onClick.Invoke(); yield return new WaitForSecondsRealtime(0.2f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Arg("-shots") + "/h_full.png"); yield return new WaitForSecondsRealtime(0.5f);
                k.cashRegister = 0;
            }
            for (int i = 0; i < 15; i++) food.Upgrade(food.Businesses[0]);
            food.Unlock(food.Businesses[1]);
            food.HireManager(food.Businesses[0]);
            food.ExpandTill(food.Businesses[0]);
            gm.BuyProtection(EventDefinitions.Protections[1]);
            gm.ToggleScheme(food, Schemes.For("branch_food")[1]);
            FindObjectOfType<MainUI>().Rebuild();
            for (int i = 1; i <= 8; i++)
            {
                if (i == 2 || i == 3 || i == 4) yield return Shot("t" + i);
                var b = FindObjectOfType<Tutorial>().GetComponentsInChildren<GameButton>();
                b[b.Length - 1].onClick.Invoke();
            }
            Debug.Log("CISTATE tutorial done " + gm.TutorialDone + " left " + FindObjectOfType<Tutorial>());
            gm.Withdraw(food, 500000);
            gm.BuyDollars();
            gm.Withdraw(food, 100000);
            Debug.Log($"CISTATE own {gm.personalMoney} dollars {gm.dollars}");
            Tab(4); yield return Shot("6_profile");
            Tab(1); yield return Shot("3_managers");
            Tab(2); yield return Shot("4_finances");
            Tab(3); yield return Shot("5_forbes");
            Tab(0); yield return Shot("2_business");
            GameObject.Find("AllBranches").GetComponent<Button>().onClick.Invoke(); yield return Shot("a_all");
            var tabs = System.Array.FindAll(FindObjectsOfType<Button>(), b => b.name == "Tab" && b.transform.GetSiblingIndex() == 1);
            tabs[0].onClick.Invoke(); yield return Shot("a_locked");
            gm.dollars = 30000; gm.OpenBranch(gm.branches[1]);
            foreach (var br in gm.branches)
            {
                gm.dollars = 1e15; gm.OpenBranch(br);
                foreach (var x in br.Businesses)
                {
                    x.isUnlocked = true;
                    if (br != food) x.level = 25;
                    foreach (var n in new[] { "", "_up1", "_up2", "_up3", "_up4" })
                        if (Resources.Load<Sprite>("Art/" + x.data.businessName + n) == null) Debug.Log("CISTATE NO ART Exception " + x.data.businessName + n);
                }
                if (br == food) continue;
                gm.SetCurrentBranch(br); FindObjectOfType<MainUI>().Rebuild(); Tab(0); yield return Shot("b_" + br.data.branchNameKey);
            }
            Tab(1); yield return Shot("4_managers");
            Tab(2); yield return Shot("4_two");
            FindObjectOfType<MainUI>().RepeatTutorial(); yield return Shot("t_repeat");
            { var b = FindObjectOfType<Tutorial>().GetComponentsInChildren<GameButton>(); b[0].onClick.Invoke(); }
            gm.SetCurrentBranch(food); FindObjectOfType<MainUI>().Rebuild(); Tab(0);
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
            Tab(2); yield return Shot("9_german_money");
            FindObjectOfType<MainUI>().RepeatTutorial();
            for (int i = 1; i <= 8; i++)
            {
                if (i == 3 || i == 5) yield return Shot("9_german_t" + i);
                var b = FindObjectOfType<Tutorial>().GetComponentsInChildren<GameButton>();
                b[b.Length - 1].onClick.Invoke();
            }
            Tab(0); yield return Shot("9_german");
            Language.Choose("uk");
        }
        Application.Quit();
    }
}
