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
    static GameObject Top() => GameObject.Find("CouncilScreen") ?? GameObject.Find("ElectionScreen");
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
        if (Arg("-play") == null)
        {
            yield return Bar(); yield return Both("z_loaded_lobby"); yield return TapTile(T("continue")); yield return Both("z_loaded_budget"); Application.Quit(); yield break;
        }
        Language.Choose("uk"); gm.TutorialDone = true; yield return new WaitForSecondsRealtime(1);
        gm.StartWith(gm.branches[0]); gm.branches[0].AddMoney(5e6); gm.dollars = 5e6; Mandate(1, 2); FindObjectOfType<MainUI>().Rebuild();
        yield return new WaitForSecondsRealtime(1); yield return Shot("01_banner"); yield return Bar(); yield return Both("02_lobby");
        // Чесна сесія в селі
        yield return Session("03_uk", 0, true);
        yield return TapTile(T("winter")); yield return Both("03_uk_8later"); yield return TapTile(End()); yield return null; yield return null; yield return Both("04_tomorrow");
        // Відхилений бюджет
        NextDay(); Close(); yield return null; yield return Bar(); yield return Session(null, 0, false); yield return Both("05_rejected_event"); yield return TapTile(End()); yield return null; yield return null;
        // Відкат і викриття
        NextDay(); Close(); yield return null; yield return Bar(); yield return Session("06_kick", 30, false); S.trace = 100; yield return TapTile(T("winter")); yield return Both("06_kick_8later");
        yield return TapTile(T("knock")); yield return Both("07_case"); yield return TapTile(T("return")); yield return Both("08_case_end"); yield return TapTile(T("to_summary")); yield return Both("09_end"); yield return TapTile(T("done")); yield return null; yield return null; yield return Both("10_all_held");
        Close(); yield return null; Mandate(0, 2); yield return Bar(); yield return Both("11_fund"); Close(); yield return null;
        // Дві інші мови: Верховна Рада, мандат забирають
        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1); FindObjectOfType<MainUI>().Rebuild(); yield return null;
            Mandate(l == "de" ? 4 : 3, 12); yield return Bar(); yield return Both("20_" + l + "_lobby");
            yield return Session("21_" + l, 10, true); S.trace = 100; yield return TapTile(T("winter")); yield return Both("21_" + l + "_8later");
            yield return TapTile(T("knock")); yield return Both("22_" + l + "_case"); yield return TapTile(T("deny")); yield return Both("23_" + l + "_case_end"); yield return TapTile(T("close")); yield return null; yield return null;
            NextDay(); Close(); yield return null; yield return Bar(); yield return Session(null, 30, false); S.trace = 100; yield return TapTile(T("winter")); yield return TapTile(T("knock")); yield return Both("24_" + l + "_lost");
            if (gm.Elections.HasMandate) Debug.Log("CISTATE Exception mandate not lost");
            yield return TapTile(T("done")); yield return null; yield return null; Close(); yield return null;
        }
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1); Mandate(2, 5); gm.MeetCouncil(); gm.ContinueCouncil(); C.Choose(S.offer[2]); C.SetShare(10); C.SetPlan(CouncilArea.Roads, 45);
        SaveSystem.Save(); Application.Quit();
    }
}
