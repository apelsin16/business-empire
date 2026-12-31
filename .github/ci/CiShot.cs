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
    static GameObject Top() => GameObject.Find("CouncilScreen") ?? GameObject.Find("BankScreen") ?? GameObject.Find("ElectionScreen");
    static ScrollRect List() => Top().GetComponentInChildren<ScrollRect>();
    static string T(string k, params object[] a) => a.Length == 0 ? CouncilTexts.T(k) : CouncilTexts.T(k, a);
    static Council C => GameManager.Instance.Council;
    static CouncilState S => C.State;
    static void Look(string when)
    {
        var gm = GameManager.Instance;
        Debug.Log($"CISTATE {when}: {S.hasSession} {S.scene} held {S.held} rating {S.rating} earned {S.earned} dollars {gm.dollars}");
        foreach (var t in FindObjectsOfType<TMP_Text>()) if (t.isTextOverflowing || t.preferredWidth > t.rectTransform.rect.width + 1 && t.textWrappingMode == TextWrappingModes.NoWrap && !t.enableAutoSizing) Debug.Log($"CISTATE overflow {when}: {t.text}");
        if (Top() != null) Debug.Log($"CISTATE height {when}: {List().content.rect.height:0} of {List().viewport.rect.height:0}");
    }
    IEnumerator Both(string name)
    {
        yield return null; Look(name); yield return Shot(name);
        if (List().content.rect.height > List().viewport.rect.height + 30) { List().verticalNormalizedPosition = 0; yield return Shot(name + "_low"); List().verticalNormalizedPosition = 1; }
    }
    static void Close() => Press(Top().GetComponentsInChildren<Button>().First(b => b.name == "Close"), "close");
    // Палець веде повзунок сфери до потрібного відсотка
    static IEnumerator Slide(int area, int percent, int expect)
    {
        var slider = Top().GetComponentsInChildren<Slider>()[area]; var c = new Vector3[4]; ((RectTransform)slider.handleRect.parent).GetWorldCorners(c);
        var es = UnityEngine.EventSystems.EventSystem.current; var e = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left, position = new Vector2(Mathf.Lerp(c[0].x, c[2].x, percent / 5 / slider.maxValue), (c[0].y + c[2].y) / 2) };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); es.RaycastAll(e, hits);
        if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Slider>() != slider) Debug.Log("CISTATE Exception slider covered by " + (hits.Count == 0 ? "nothing" : hits[0].gameObject.name)); else e.pointerPressRaycast = hits[0];
        e.pointerCurrentRaycast = e.pointerPressRaycast;
        slider.OnPointerDown(e); slider.OnDrag(e); slider.OnPointerUp(e); yield return null;
        if (S.plan[area] != expect || (int)slider.value * 5 != expect) Debug.Log($"CISTATE Exception slider {area} gave {S.plan[area]} shows {slider.value * 5} not {expect}");
    }
    static void Mandate(int level, int branches)
    {
        var gm = GameManager.Instance; for (int i = 0; i < gm.branches.Length; i++) gm.branches[i].isUnlocked = i < branches;
        gm.Elections.State.level = level; gm.Elections.State.mandateUntil = GameManager.Now + 3 * 86400 - level; gm.Elections.State.promisesLevel = level; gm.Elections.State.campaign.you = 57;
        gm.SyncCouncil(); gm.NotifyBusinessesChanged();
    }
    static void NextDay() { S.mandate -= 86400; GameManager.Instance.Elections.State.mandateUntil -= 86400; }
    static IEnumerator Bar() { Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null; }
    static string Project(int i) => CouncilTexts.Current.projects[S.offer[i]].name;
    static string End() => T(C.Number < Council.SESSIONS ? "close" : "to_summary");
    // Сесія: проєкт, частка, повзунки за побажаннями фракцій
    IEnumerator Session(string shots, int share, bool honest)
    {
        yield return TapTile(S.hasSession ? T("continue") : T("open"));
        if (shots != null) yield return Both(shots + "_1agenda");
        yield return TapTile(T("propose")); if (shots != null) yield return Both(shots + "_2projects");
        yield return TapTile(Project(share == 0 ? 0 : 1)); if (shots != null) yield return Both(shots + "_3share");
        yield return TapTile(share == 0 ? T("share_0") : share + "%"); if (shots != null) yield return Both(shots + "_4budget");
        if (honest)
        {
            for (int i = 0; i < 3; i++) yield return Slide(i, 0, 0);
            for (int i = 0; i < 4; i += 2) yield return Slide(S.wishes[i], S.wishes[i + 1], S.wishes[i + 1]);
            if (shots != null) yield return Both(shots + "_5budget");
        }
        yield return TapTile(T("vote")); if (shots != null) yield return Both(shots + "_6vote");
        yield return TapTile(T("what_next")); if (shots != null) yield return Both(shots + "_7event");
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null) { Application.Quit(); yield break; }
        Language.Choose("de"); gm.TutorialDone = true; yield return new WaitForSecondsRealtime(1);
        gm.StartWith(gm.branches[0]); gm.dollars = 5e6; Mandate(4, 12); FindObjectOfType<MainUI>().Rebuild(); yield return new WaitForSecondsRealtime(1);
        yield return Bar(); yield return Session("31_de", 0, true); Close(); yield return null; yield return null; yield return Both("32_de_lobby");
        yield return TapTile(T("continue")); yield return TapTile(S.passed ? T("winter") : End()); if (S.hasSession) yield return TapTile(End()); yield return null; yield return null; yield return Both("33_de_after"); Close(); yield return null;
        yield return Bar(); yield return TapTile(BankTexts.T("look")); yield return TapTile(BankTexts.T("post_1")); yield return TapTile(BankTexts.T(gm.Bank.IsRequest ? "refuse" : "decide"));
        double was = gm.Bank.State.term.choice.rate; var line = Top().GetComponentInChildren<Slider>().transform.parent.GetComponentsInChildren<Button>();
        Press(line[line.Length - 1], "plus"); Press(line[line.Length - 1], "plus"); if (gm.Bank.State.term.choice.rate != was + 2) Debug.Log("CISTATE Exception plus gave " + gm.Bank.State.term.choice.rate);
        Press(line[0], "minus"); if (gm.Bank.State.term.choice.rate != was + 1 || Top().GetComponentInChildren<Slider>().value != (float)was + 1) Debug.Log("CISTATE Exception minus gave " + gm.Bank.State.term.choice.rate);
        yield return Both("34_bank"); Application.Quit();
    }
}
