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
    static string T(string k) => ElectionTexts.T(k);
    static bool Shown => GameObject.Find("ElectionPopup") != null;
    static void Want(bool shown, string what) { if (Shown != shown) Debug.Log("CISTATE Exception popup " + !shown + " " + what); else Debug.Log("CISTATE ok " + what); }
    static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);

    IEnumerator Start()
    {
        yield return Wait(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null) { yield return Wait(2); Want(false, "loaded, answered before"); yield return See("z_loaded"); Application.Quit(); yield break; }
        Language.Choose("uk"); gm.TutorialDone = true; yield return Wait(1);
        gm.StartWith(gm.branches[0]); Main.Rebuild(); yield return Wait(2); Want(false, "one branch");
        Tab(3); SettingsPopup.Show(); gm.branches[1].isUnlocked = true; gm.NotifyBusinessesChanged();
        yield return Wait(2); Want(false, "settings are open"); Tap(Loc.T("close")); yield return Wait(2); Want(true, "settings closed, finds tab");
        Popup("ElectionPopup"); yield return See("01_poor"); Tap(T("call_save")); yield return Wait(2); Want(false, "collecting"); yield return See("02_exchange");
        Tab(0); gm.SetCurrentBranch(gm.branches[0]); Main.Rebuild(); yield return Wait(1); yield return See("02_banner");
        Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null; Want(false, "lobby"); GameObject.Find("ElectionScreen").GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = .4f; yield return See("02_lobby_poor");
        ByText(T("call_save")).onClick.Invoke(); yield return Wait(1); if (ElectionScreenUI.IsOpen) Debug.Log("CISTATE Exception screen still open");
        gm.branches[0].AddMoney(2e7); Tap(Loc.T("own_withdraw")); yield return null;
        FindObjectsOfType<Button>().First(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(Loc.T("own_rate", Loc.Money(OwnAccount.DOLLAR_RATE))))).onClick.Invoke(); yield return Wait(2); Want(true, "fund saved"); Popup("ElectionPopup"); yield return See("03_ready");
        Tap(T("call_join")); yield return Wait(2); Want(false, "joined"); if (!ElectionScreenUI.IsOpen) Debug.Log("CISTATE Exception screen not open"); yield return See("04_screen");
        Press(GameObject.Find("ElectionScreen").GetComponentsInChildren<Button>().First(b => b.name == "Close"), "close"); yield return Wait(2); Want(false, "screen closed");
        foreach (var l in new[] { "de", "en", "uk" })
        {
            Language.Choose(l); yield return Wait(1); Main.Rebuild();
            for (int i = 0; i < 12; i++) gm.branches[i].isUnlocked = i < (l == "uk" ? 10 : 7);
            gm.dollars = 2e9; gm.Elections.State.calledLevel = 0; gm.Elections.State.campaign.level = l == "uk" ? 4 : 0; gm.NotifyBusinessesChanged();
            yield return Wait(2); Want(true, l); Popup("ElectionPopup"); yield return See("05_" + l);
            Tap(T(gm.dollars >= Elections.MinFund(Elections.LevelFor(gm.OpenBranchCount)) ? "call_no" : "call_no")); yield return Wait(2); Want(false, l + " no");
        }
        SaveSystem.Save(); Application.Quit();
    }
}
