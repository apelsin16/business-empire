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
    static Button Tile(string text)
    {
        var t = Top().GetComponentsInChildren<Button>().LastOrDefault(b => b.interactable && b.GetComponentsInChildren<TMP_Text>().Any(x => x.text == text));
        return t;
    }
    // Прокручує список, щоб кнопку було видно, й натискає її
    static IEnumerator TapTile(string text)
    {
        var b = Tile(text);
        if (b == null) { Debug.Log("CISTATE Exception no tile " + text); yield break; }
        var list = (RectTransform)b.GetComponentInParent<ScrollRect>().content;
        Canvas.ForceUpdateCanvases();
        float y = -list.InverseTransformPoint(((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center)).y;
        float view = ((RectTransform)list.parent).rect.height;
        list.anchoredPosition = new Vector2(0, Mathf.Clamp(y - view / 2, 0, Mathf.Max(0, list.rect.height - view)));
        yield return null;
        Press(b, text); yield return null;
    }
    static GameObject Top() => GameObject.Find("BankScreen") ?? GameObject.Find("ElectionScreen");
    static ScrollRect List() => Top().GetComponentInChildren<ScrollRect>();
    static string T(string k, params object[] a) => a.Length == 0 ? BankTexts.T(k) : BankTexts.T(k, a);
    static NationalBank B => GameManager.Instance.Bank;
    static void Look(string when)
    {
        var gm = GameManager.Instance;
        Debug.Log($"CISTATE {when}: term {B.State.hasTerm} {B.State.term.scene} turn {B.Turn0()} bonus {B.State.bonus} factor {gm.branches[4].Businesses[0].incomeFactor}");
        foreach (var t in FindObjectsOfType<TMP_Text>()) if (t.isTextOverflowing || t.preferredWidth > t.rectTransform.rect.width + 1 && t.textWrappingMode == TextWrappingModes.NoWrap && !t.enableAutoSizing) Debug.Log($"CISTATE overflow {when}: {t.text}");
        if (Top() != null) Debug.Log($"CISTATE height {when}: {List().content.rect.height:0} of {List().viewport.rect.height:0}");
    }
    IEnumerator Both(string name)
    {
        yield return null; Look(name); yield return Shot(name);
        if (List().content.rect.height > List().viewport.rect.height + 30) { List().verticalNormalizedPosition = 0; yield return Shot(name + "_low"); List().verticalNormalizedPosition = 1; }
    }
    static void Close() => Press(Top().GetComponentsInChildren<Button>().First(b => b.name == "Close"), "close");
    // Палець веде повзунок до потрібної ставки
    static IEnumerator Slide(int rate)
    {
        var slider = Top().GetComponentInChildren<Slider>(); var c = new Vector3[4]; ((RectTransform)slider.handleRect.parent).GetWorldCorners(c);
        var es = UnityEngine.EventSystems.EventSystem.current; var e = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        e.position = new Vector2(Mathf.Lerp(c[0].x, c[2].x, (rate - 5) / 30f), (c[0].y + c[2].y) / 2); e.pressPosition = e.position;
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); es.RaycastAll(e, hits);
        if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Slider>() != slider) Debug.Log("CISTATE Exception slider covered by " + (hits.Count == 0 ? "nothing" : hits[0].gameObject.name)); else e.pointerPressRaycast = hits[0];
        e.pointerCurrentRaycast = e.pointerPressRaycast;
        slider.OnPointerDown(e); slider.OnDrag(e); slider.OnPointerUp(e); yield return null;
        if (B.State.term.choice.rate != rate) Debug.Log($"CISTATE Exception slider gave {B.State.term.choice.rate} not {rate}");
    }
    static void Rada()
    {
        var gm = GameManager.Instance; foreach (var b in gm.branches) b.isUnlocked = true;
        gm.Elections.State.level = 4; gm.Elections.State.mandateUntil = GameManager.Now + 3 * 86400; gm.NotifyBusinessesChanged();
    }
    // Квартал від новини до результату; ставку ведемо за порадою
    IEnumerator Quarter(string shots, bool give)
    {
        if (shots != null) yield return Both(shots + "_news");
        yield return TapTile(T(B.IsRequest ? give ? "give" : "refuse" : "decide"));
        for (int i = 0; i < 25 && B.Advice() != BankAdvice.Hold; i++) B.SetRate(B.State.term.choice.rate + (B.Advice() == BankAdvice.Raise ? 1 : -1));
        yield return Slide((int)B.State.term.choice.rate);
        if (shots != null) yield return Both(shots + "_decision");
        yield return TapTile(T("approve"));
        if (shots != null) yield return Both(shots + "_result");
        yield return TapTile(B.Fate != BankFate.Working || B.Turn >= B.Limit ? T("to_summary") : T("next_quarter", B.Turn + 1));
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null)
        {
            Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null;
            yield return Both("z_loaded_lobby"); yield return TapTile(T("continue")); yield return Both("z_loaded_bank"); Application.Quit(); yield break;
        }
        Language.Choose("uk"); gm.TutorialDone = true;
        yield return new WaitForSecondsRealtime(1);
        gm.StartWith(gm.branches[0]); gm.branches[0].AddMoney(5e6); Rada(); FindObjectOfType<MainUI>().Rebuild();
        yield return new WaitForSecondsRealtime(1); yield return Shot("01_banner");
        Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null;
        yield return Both("02_election_lobby"); yield return TapTile(T("look")); yield return Both("03_lobby");
        yield return TapTile(T("post_1")); yield return Quarter("04_q1", false); yield return Quarter("05_q2", false);
        yield return Quarter(null, false); yield return Quarter("06_q4", true);
        while (B.State.term.scene != BankScene.End) yield return Quarter(null, false);
        yield return Both("07_end"); yield return TapTile(T("finish")); yield return Both("08_after");
        Close(); yield return null; yield return null; yield return Both("09_election_after");
        if (!B.CanTake(2, gm.Elections)) { B.State.wonMandate = 0; }
        yield return TapTile(T("look")); yield return TapTile(T("post_2"));
        for (int i = 0; i < 4; i++) yield return Quarter(null, false);
        yield return Quarter("10_head", false);
        yield return TapTile(T("leave")); yield return Both("11_leave"); 
        while (B.State.term.scene != BankScene.End) yield return Quarter(null, false);
        yield return Both("12_head_end"); yield return TapTile(T("finish")); Close(); yield return null; yield return null; Close(); yield return null;
        // Невдача й дві інші мови
        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1); FindObjectOfType<MainUI>().Rebuild(); yield return null;
            Rada(); B.State.wonMandate = 0; B.State.terms = l == "de" ? 0 : 1; ElectionScreenUI.Open(); yield return null; yield return Both("20_" + l + "_lobby");
            yield return TapTile(T("look")); yield return Both("21_" + l); yield return TapTile(T("post_2")); yield return Quarter("22_" + l + "_q1", true); yield return Quarter(null, true); yield return Quarter("23_" + l + "_q3", true); yield return Quarter("24_" + l + "_q4", true);
            while (B.State.term.scene != BankScene.End) { if (B.State.term.scene == BankScene.News && B.IsRequest) B.AnswerRequest(1); if (B.State.term.scene == BankScene.Decision) B.SetMoney(1); gm.ContinueBank(); }
            Close(); yield return null; yield return null; yield return TapTile(T("continue")); yield return Both("25_" + l + "_fired"); yield return TapTile(T("finish")); Close(); yield return null; yield return null; Close(); yield return null;
        }
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1); gm.TakeBank(2); gm.ContinueBank(); B.SetRate(22); gm.ContinueBank(); gm.ContinueBank(); B.State.adviserOff = true;
        SaveSystem.Save(); Application.Quit();
    }
}
static class CiX { public static int Turn0(this NationalBank b) => b.State.term.decisions.Count; }
