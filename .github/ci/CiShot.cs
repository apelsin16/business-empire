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
    static void Popup(string name) { var p = (RectTransform)GameObject.Find(name).transform.GetChild(0); Debug.Log($"CISTATE popup {name} height {p.rect.height:0} of {((RectTransform)p.parent).rect.height:0}"); }
    static Button In(int card, string name) => FindObjectsOfType<BusinessCard>().OrderBy(c => c.transform.GetSiblingIndex()).ElementAt(card).GetComponentsInChildren<Button>().First(b => b.name == name);
    static Button Bills() => FindObjectOfType<ExpensesUI>().GetComponentInChildren<Button>();
    static void Month(double part) { var gm = GameManager.Instance; gm.MonthStart = GameManager.Now - (long)(Expenses.MONTH * part); gm.NextPayday = gm.MonthStart + Expenses.MONTH; }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null)
        {
            Debug.Log($"CISTATE loaded debt {gm.branches[0].Expenses.TotalDebt} bill {gm.branches[0].Expenses.Bill} owns {gm.branches[0].Businesses[0].ownsPremises} month {gm.MonthPart}");
            yield return See("z_loaded"); Application.Quit(); yield break;
        }
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1);
        var food = gm.branches.First(b => b.data.branchNameKey == "branch_food");
        gm.StartWith(food); Main.Rebuild(); yield return new WaitForSecondsRealtime(1);
        var tutorial = FindObjectOfType<Tutorial>();
        for (int i = 0; i < 4; i++) { ByText($"{Loc.T("tutorial_next")} {i + 1}/9").onClick.Invoke(); yield return null; }
        yield return See("01_tutorial"); Destroy(tutorial.gameObject); gm.FinishTutorial(); yield return null;
        food.AddMoney(5e5); food.AttractCustomers(food.Businesses[0], 59); food.HireManager(food.Businesses[0]); food.branchMoney = 90000;
        food.Expenses.Charge(300000, false); gm.MonthsPassed = 5; Month(.45); gm.NotifyBusinessesChanged(); yield return See("02_year");
        Press(Bills(), "bills"); yield return null; Popup("ExpensesPopup"); yield return See("03_popup_year"); Tap(Loc.T("close")); yield return null;
        food.Expenses.Charge(45e6, true); food.branchMoney = 1.2e7; Month(.1); gm.NotifyMoneyChanged(); yield return See("04_quarter");
        Press(Bills(), "bills"); yield return null; Popup("ExpensesPopup"); yield return See("05_popup_quarter"); Tap(Loc.T("close")); yield return null;
        Tab(MainUI.FINANCES_SCREEN); yield return See("06_finances"); Tab(MainUI.BUSINESS_SCREEN); yield return null;
        gm.FinishMonth(); yield return new WaitForSecondsRealtime(1.5f); yield return See("07_debt");
        Debug.Log($"CISTATE months {gm.MonthsPassed} tax debt {food.Expenses.State.debt[6]} bills debt {food.Expenses.MonthlyDebt} factor {food.Expenses.WorkFactor} money {food.branchMoney}");
        food.branchMoney = 7e6; gm.NotifyMoneyChanged(); Press(Bills(), "debt"); yield return null; Popup("ExpensesPopup"); yield return See("08_debt_popup"); Tap(Loc.T("close")); yield return null;
        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1); gm.SetCurrentBranch(food); gm.MonthsPassed = 8; Main.Rebuild(); yield return null; yield return null;
            gm.PayDebts(food); food.Expenses.Init(null); food.Expenses.Charge(45e6, false); food.branchMoney = 2e7; gm.NotifyMoneyChanged(); yield return See("09_" + l);
            Press(Bills(), "bills"); yield return null; Popup("ExpensesPopup"); yield return See("10_" + l); Tap(Loc.T("close")); yield return null;
            Tab(MainUI.FINANCES_SCREEN); yield return See("11_" + l); Tab(MainUI.BUSINESS_SCREEN); yield return null;
        }
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1); Main.Rebuild(); yield return null;
        food.Expenses.Init(null); gm.NextPayday = GameManager.Now - 3600; gm.PretendClosed(3); yield return See("12_offline");
        SaveSystem.Save(); Application.Quit();
    }
}
