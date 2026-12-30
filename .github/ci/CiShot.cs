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
    static void Gear() => Press(GameObject.Find("SettingsButton").GetComponent<Button>(), "gear");

    static void Look(string when)
    {
        var nav = FindObjectOfType<BottomNavUI>();
        var popups = FindObjectsOfType<EventPopup>();
        Debug.Log($"CISTATE {when}: tab {nav.Current} of {nav.GetComponentsInChildren<Button>().Length} settings {GameObject.Find("SettingsPopup") != null} " +
            $"event {popups.Length} visible {popups.Any(p => p.transform.GetChild(0).gameObject.activeSelf)} waiting {EventPopup.IsWaiting} pending {GameManager.Instance.Events.State.hasPending} " +
            $"back {ByText(Loc.T("event_back")) != null} protect {ByText(Loc.T("event_protect")) != null} protection {FindObjectOfType<ProtectionScreenUI>() != null} lang {Language.Current}");
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null) { Look("loaded"); Application.Quit(); yield break; }
        Language.Choose("uk");
        yield return new WaitForSecondsRealtime(1);
        FindObjectOfType<MainUI>().Rebuild(); yield return null; yield return null;
        // Мова на стартовому екрані
        Tap("English"); yield return new WaitForSecondsRealtime(1); yield return Shot("00_start_en");
        Tap("Українська"); yield return new WaitForSecondsRealtime(1);

        var food = System.Array.Find(gm.branches, b => b.data.branchNameKey == "branch_food");
        gm.StartWith(food); gm.FinishTutorial();
        food.AddMoney(9e8);
        var k = food.Businesses[0]; for (int i = 0; i < 10; i++) food.Upgrade(k);
        food.HireManager(k); food.Unlock(food.Businesses[1]);
        FindObjectOfType<MainUI>().Rebuild(); yield return null; yield return null;
        yield return Shot("01_main");
        Tab(2); yield return null;
        Gear(); yield return Shot("02_settings"); Look("settings");
        Tap("Deutsch"); yield return new WaitForSecondsRealtime(1); yield return Shot("03_settings_de"); Look("german");
        Tap("Українська"); yield return new WaitForSecondsRealtime(1); Look("ukrainian");
        Tap(Loc.T("close")); yield return null; yield return null; Look("closed");
        Tab(1); yield return Shot("04_managers");
        Tap(Loc.T("tab_protection")); yield return Shot("05_protection"); Look("protection");
        Tab(0); yield return null;

        Debug.Log("CISTATE sanitary " + gm.TriggerEvent("sanitary")); yield return Shot("06_event"); Look("event");
        Tap(Loc.T("event_protect")); yield return Shot("07_event_protection"); Look("went to protection");
        Tab(2); yield return new WaitForSecondsRealtime(0.5f); Look("left the tab");
        yield return Shot("08_event_again");
        Tap(Loc.T("event_protect")); yield return new WaitForSecondsRealtime(0.5f);
        Tap(Loc.T("event_back")); yield return new WaitForSecondsRealtime(0.5f); Look("back button");
        Tap(Loc.T("event_protect")); yield return new WaitForSecondsRealtime(0.5f);
        gm.BuyProtection(System.Array.Find(EventDefinitions.Protections, p => p.id == "cleaning"));
        // Мова, поки перевірка чекає
        Gear(); yield return new WaitForSecondsRealtime(0.3f); Tap("English"); yield return new WaitForSecondsRealtime(1); Look("language while waiting");
        yield return Shot("09_language_waiting");
        gm.AcceptEvent(); foreach (var p in FindObjectsOfType<EventPopup>()) Destroy(p.gameObject);
        yield return null; yield return null; Look("accepted");
        var close = ByText(Loc.T("close")); if (close != null) Press(close, "close"); yield return null; yield return null;

        // Перевірка зі схемою: захист не допоможе, кнопки немає
        var scheme = Schemes.For("branch_food").First(s => s.inspections.Contains("sanitary") || s.inspections.Contains("tax"));
        gm.ToggleScheme(food, scheme);
        Debug.Log("CISTATE scheme " + gm.TriggerEvent(scheme.inspections[0])); yield return Shot("10_scheme"); Look("scheme");
        gm.AcceptEvent(); foreach (var p in FindObjectsOfType<EventPopup>()) Destroy(p.gameObject); yield return null;

        Language.Choose("de"); yield return new WaitForSecondsRealtime(1);
        FindObjectOfType<MainUI>().Rebuild(); yield return null; yield return null;
        Tab(1); yield return null; Tap(Loc.T("tab_protection")); yield return Shot("11_protection_de");
        Debug.Log("CISTATE fire " + gm.TriggerEvent("fire")); yield return Shot("12_event_de");
        gm.AcceptEvent(); foreach (var p in FindObjectsOfType<EventPopup>()) Destroy(p.gameObject); yield return null; yield return null;

        Gear(); yield return new WaitForSecondsRealtime(0.3f); Tap(Loc.T("tutorial_repeat")); yield return new WaitForSecondsRealtime(0.5f);
        Look("tutorial");
        for (int i = 0; i < 4; i++) { Press(FindObjectOfType<Tutorial>().GetComponentsInChildren<Button>().Last(), "next"); yield return null; }
        yield return Shot("13_tutorial_managers");
        Press(FindObjectOfType<Tutorial>().GetComponentsInChildren<Button>().First(), "skip"); yield return null;
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1);
        ShopScreenUI.Open(ShopScreenUI.HELPERS); yield return Shot("14_shop");
        SaveSystem.Save();
        Debug.Log("CISTATE finished");
        Application.Quit();
    }
}
