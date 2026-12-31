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
    static ScrollRect List() => FindObjectsOfType<ScrollRect>().First(x => x.vertical && x.isActiveAndEnabled);
    static MainUI Main => FindObjectOfType<MainUI>();
    static void Look(string when)
    {
        var gm = GameManager.Instance;
        Debug.Log($"CISTATE {when}: open {gm.OpenBranchCount} sales {gm.Sale.State.sales} exp {gm.Sale.State.experience} fund {gm.Sale.State.fund} dollars {gm.dollars} mandate {gm.Elections.HasMandate}");
        foreach (var t in FindObjectsOfType<TMP_Text>()) if (t.isTextOverflowing || t.preferredWidth > t.rectTransform.rect.width + 1 && t.textWrappingMode == TextWrappingModes.NoWrap && !t.enableAutoSizing) Debug.Log($"CISTATE overflow {when}: {t.text}");
    }
    IEnumerator See(string name) { yield return null; Look(name); yield return Shot(name); }
    IEnumerator Card(string name) { Tab(4); yield return null; yield return null; List().verticalNormalizedPosition = 0; yield return See(name); }
    static void Popup(string name) { var p = (RectTransform)GameObject.Find(name).transform.GetChild(0); Debug.Log($"CISTATE popup {name} height {p.rect.height:0} of {((RectTransform)p.parent).rect.height:0}"); }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null)
        {
            yield return See("z_loaded"); GameObject.Find("SettingsButton").GetComponent<Button>().onClick.Invoke(); yield return See("z_settings");
            Tap("Перевірка: повернути мій прогрес"); yield return new WaitForSecondsRealtime(4); yield return See("z_restored"); Application.Quit(); yield break;
        }
        Language.Choose("uk"); gm.TutorialDone = true; yield return new WaitForSecondsRealtime(1);
        gm.StartWith(gm.branches[0]); Main.Rebuild(); yield return null; yield return Card("01_locked");
        for (int i = 0; i < 6; i++) gm.branches[i].isUnlocked = true; gm.NotifyBusinessesChanged(); yield return Card("02_six");
        GameObject.Find("SettingsButton").GetComponent<Button>().onClick.Invoke(); yield return See("03_settings");
        Tap("Перевірка: відкрити все"); yield return null; yield return null; Tab(0); yield return See("04_all_open");
        yield return Card("05_twelve"); double before = gm.branches[0].Businesses[0].IncomePerCycle;
        Tap(Loc.T("sale_button")); yield return null; Popup("SalePopup"); yield return See("06_confirm");
        Tap(Loc.T("sale_stay")); yield return null; if (gm.Sale.State.sales != 0 || GameObject.Find("SalePopup") != null) Debug.Log("CISTATE Exception stay sold");
        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1); Main.Rebuild(); yield return null; yield return Card("07_" + l);
            Tap(Loc.T("sale_button")); yield return null; Popup("SalePopup"); yield return See("08_" + l); Tap(Loc.T("sale_stay")); yield return null;
        }
        // Продаж німецькою, далі мова міняється вже на початку нової гри
        Language.Choose("de"); yield return new WaitForSecondsRealtime(1); Main.Rebuild(); yield return null; yield return Card("09_de");
        Tap(Loc.T("sale_button")); yield return null; Tap(Loc.T("sale_do")); yield return See("10_story_de");
        List().verticalNormalizedPosition = 0; yield return See("10_story_de_low"); Tap("Українська"); yield return new WaitForSecondsRealtime(1); List().verticalNormalizedPosition = 1; yield return See("11_story_uk");
        yield return new WaitForSecondsRealtime(3); Tap(Loc.T("start_choose")); yield return new WaitForSecondsRealtime(1); yield return See("12_new_start");
        Debug.Log($"CISTATE income {gm.currentBranch.Businesses[0].IncomePerCycle} of {gm.currentBranch.Businesses[0].data.baseIncome}");
        for (int i = 1; i < 4; i++) { Tab(i); yield return null; } Tab(4); yield return null; List().verticalNormalizedPosition = 1; yield return See("13_assets"); yield return Card("14_card_again");
        SaveSystem.Save(); Application.Quit();
    }
}
