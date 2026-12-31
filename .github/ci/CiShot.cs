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
        var t = GameObject.Find("ElectionScreen").GetComponentsInChildren<Button>().LastOrDefault(b => b.interactable && b.GetComponentsInChildren<TMP_Text>().Any(x => x.text == text));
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
    static ScrollRect List() => GameObject.Find("ElectionScreen").GetComponentInChildren<ScrollRect>();
    static string T(string k, params object[] a) => a.Length == 0 ? ElectionTexts.T(k) : ElectionTexts.T(k, a);
    static Elections E => GameManager.Instance.Elections;
    static Campaign C => E.State.campaign;
    static void Look(string when)
    {
        var gm = GameManager.Instance;
        Debug.Log($"CISTATE {when}: $ {gm.dollars:0} lvl {E.State.level} camp {E.State.hasCampaign} day {C.day} {C.scene} {C.you}/{C.rival} fund {C.fund} factor {gm.branches[0].Businesses[0].incomeFactor} gap {gm.Events.InspectionGap} fine {gm.Events.FineFactor}");
        foreach (var t in FindObjectsOfType<TMP_Text>()) if (t.isTextOverflowing || t.preferredWidth > t.rectTransform.rect.width + 1 && t.textWrappingMode == TextWrappingModes.NoWrap && !t.enableAutoSizing) Debug.Log($"CISTATE overflow {when}: {t.text}");
        var l = GameObject.Find("ElectionScreen"); if (l != null) Debug.Log($"CISTATE height {when}: {List().content.rect.height:0} of {List().viewport.rect.height:0}");
    }
    static void Set(int level)
    {
        var s = E.State; s.hasCampaign = false; s.level = 0; s.retryAt = 0; s.promises.Clear(); s.kept.Clear(); s.promisesLevel = 0;
        for (int i = 0; i < GameManager.Instance.branches.Length; i++) GameManager.Instance.branches[i].isUnlocked = i < Elections.Branches[level - 1];
    }
    IEnumerator Both(string name)
    {
        Look(name); yield return Shot(name);
        if (List().content.rect.height > List().viewport.rect.height + 30) { List().verticalNormalizedPosition = 0; yield return Shot(name + "_low"); List().verticalNormalizedPosition = 1; }
    }
    static void Close() => Press(GameObject.Find("ElectionScreen").GetComponentsInChildren<Button>().First(b => b.name == "Close"), "close");

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        var gm = GameManager.Instance;
        if (Arg("-play") == null)
        {
            yield return Shot("z_loaded"); Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null;
            Look("loaded"); yield return Shot("z_loaded_screen"); Application.Quit(); yield break;
        }
        Language.Choose("uk"); gm.TutorialDone = true;
        yield return new WaitForSecondsRealtime(1);
        gm.StartWith(gm.branches[0]); gm.branches[0].AddMoney(5e6);
        Set(1); gm.AddDollars(2e5); gm.NotifyBusinessesChanged();
        FindObjectOfType<MainUI>().Rebuild();
        yield return new WaitForSecondsRealtime(1);
        yield return Shot("01_banner");
        Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null;
        yield return Both("02_lobby");
        yield return TapTile(T("fund_1")); yield return Both("03_day");
        yield return TapTile(T("act_quiz")); yield return Both("04_intro");
        yield return TapTile(T("quiz_start")); yield return new WaitForSecondsRealtime(3); yield return Both("05_question");
        for (int i = 0; i < 3; i++)
        {
            var q = ElectionTexts.Current.questions[E.Item];
            yield return TapTile(q.answers[i == 1 ? 1 : 0]);
            if (i < 2) yield return Both("06_answer" + i); else Look("answer2");
            yield return TapTile(T("next"));
        }
        yield return Both("07_quiz_end"); yield return TapTile(T("next_day", 2));
        yield return TapTile(T("act_yard")); yield return Both("08_yard");
        yield return TapTile(T("promise")); yield return Both("09_promised"); yield return TapTile(T("next"));
        yield return TapTile(T("now")); yield return TapTile(T("next"));
        yield return TapTile(T("promise")); yield return TapTile(T("next")); yield return TapTile(T("next_day", 3));
        yield return TapTile(T("act_debate")); yield return Both("10_debate");
        for (int i = 0; i < 3; i++)
        {
            var d = ElectionTexts.Current.debates[E.Item];
            yield return TapTile(d.answers[i]); if (i == 0) yield return Both("11_reply");
            yield return TapTile(T("next"));
        }
        yield return TapTile(T("next_day", 4)); yield return Both("12_dirt");
        yield return TapTile(T("dirt_deny")); yield return Both("13_dirt_end"); yield return TapTile(T("back_to_work"));
        yield return TapTile(T("act_wheat")); yield return Both("14_wheat"); yield return TapTile(T("next_day", 5));
        yield return Both("15_day5");
        Close(); yield return null; yield return Shot("16_banner_going");
        Press(GameObject.Find("Elections").GetComponent<Button>(), "banner"); yield return null;
        C.day = 10; C.you = 58; C.rival = 33; C.scene = CampaignScene.Map; Close(); yield return null; ElectionScreenUI.Open(); yield return null;
        yield return TapTile(T("act_poster")); yield return Both("17_last"); yield return TapTile(T("count")); yield return Both("18_won");
        yield return TapTile(T("to_mandate")); yield return Both("19_mandate");
        Close(); yield return null; yield return Shot("20_banner_deputy");

        // Верховна Рада: втричі більше вибору
        Set(4); gm.AddDollars(100e9); gm.branches[0].branchMoney = 1e9; gm.ToggleScheme(gm.branches[0], Schemes.For("branch_food")[0]); FindObjectOfType<MainUI>().Rebuild(); yield return null;
        ElectionScreenUI.Open(); yield return null; yield return Both("21_rada");
        yield return TapTile(T("fund_2")); yield return Both("22_rada_day");
        yield return TapTile(T("act_tv")); yield return Both("23_tv"); yield return TapTile(T("next_day", 2));
        yield return TapTile(T("act_project_4")); yield return Both("24_hospital"); yield return TapTile(T("next_day", 3));
        yield return TapTile(T("act_yard")); yield return Both("25_yard_city"); yield return TapTile(T("honest")); yield return TapTile(T("next"));
        yield return TapTile(T("honest")); yield return TapTile(T("next")); yield return TapTile(T("honest")); yield return TapTile(T("next")); yield return TapTile(T("next_day", 4));
        yield return Both("26_dirt_schemes"); yield return TapTile(T("dirt_pay")); yield return TapTile(T("back_to_work"));
        C.day = 10; C.you = 58; C.rival = 33; yield return TapTile(T("act_walk")); yield return TapTile(T("count")); yield return Both("27_rada_won"); yield return TapTile(T("to_mandate")); yield return Both("28_rada_mandate");
        yield return TapTile(gm.branches[0].GetLocalizedName()); yield return TapTile(gm.branches[2].GetLocalizedName()); yield return TapTile(gm.branches[4].GetLocalizedName()); yield return Both("29_boosted");
        Close(); yield return null; SaveSystem.Save();

        foreach (var l in new[] { "de", "en" })
        {
            Language.Choose(l); yield return new WaitForSecondsRealtime(1);
            FindObjectOfType<MainUI>().Rebuild(); yield return null;
            Set(l == "de" ? 3 : 2); gm.NotifyBusinessesChanged(); ElectionScreenUI.Open(); yield return null; yield return Both("30_" + l);
            yield return TapTile(T("fund_0")); yield return Both("31_" + l + "_day");
            C.you = 20; C.day = 10; yield return TapTile(T("act_walk")); yield return TapTile(T("count")); yield return Both("32_" + l + "_lost"); yield return TapTile(T("next")); yield return Both("33_" + l + "_wait"); Close(); yield return null;
        }
        // Мандат кінчається сам
        Language.Choose("uk"); yield return new WaitForSecondsRealtime(1); FindObjectOfType<MainUI>().Rebuild();
        Set(2); E.Start(2, 60, false); C.day = 10; C.you = 70; C.rival = 20; E.Do(ElectionAction.Walk); gm.ContinueCampaign(); gm.ContinueCampaign(); Look("m2");
        E.State.mandateUntil = GameManager.Now + 1; yield return new WaitForSecondsRealtime(4); Look("ended"); yield return Shot("34_ended");
        SaveSystem.Save(); Application.Quit();
    }
}
