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

    // Проба шрифтів: той самий напис, зроблений різними способами, і самі атласи
    static string Try(string label, System.Func<TMPro.TMP_FontAsset> make, Transform parent, int row)
    {
        TMPro.TMP_FontAsset f;
        try { f = make(); }
        catch (System.Exception e) { return $"CISTATE font {label} {e.Message}"; }
        var o = new GameObject(label, typeof(RectTransform));
        o.transform.SetParent(parent, false);
        var r = (RectTransform)o.transform;
        r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(0, 1);
        r.sizeDelta = new Vector2(0, 80); r.anchoredPosition = new Vector2(10, -10 - row * 84);
        var t = o.AddComponent<TMPro.TextMeshProUGUI>();
        t.font = f; t.fontSize = 44; t.color = Color.black; t.text = "899.1K грн Їжа " + label;
        t.ForceMeshUpdate();
        var tex = f.atlasTexture;
        var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(tex, rt);
        var old = RenderTexture.active; RenderTexture.active = rt;
        var c = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false, true);
        c.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
        RenderTexture.active = old;
        var px = c.GetPixels32();
        for (int i = 0; i < px.Length; i++) { var a = px[i].a; px[i] = new Color32(a, a, a, 255); }
        c.SetPixels32(px); c.Apply();
        System.IO.File.WriteAllBytes(Arg("-shots") + "/atlas_" + label + ".png", c.EncodeToPNG());
        var ch = f.characterLookupTable['8'];
        var g = ch.glyph;
        return $"CISTATE font {label} {tex.format} {tex.width}x{tex.height} pad{f.atlasPadding} rect {g.glyphRect.x},{g.glyphRect.y},{g.glyphRect.width},{g.glyphRect.height} m {g.metrics.width},{g.metrics.height},{g.metrics.horizontalBearingX},{g.metrics.horizontalBearingY} shader {f.material.shader.name} grad {f.material.GetFloat("_GradientScale")}";
    }

    static TMPro.TMP_FontAsset Make(string file, int size, int pad, UnityEngine.TextCore.LowLevel.GlyphRenderMode mode, bool bulk)
    {
        var f = TMPro.TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Fonts/" + file), size, pad, mode, 512, 512);
        if (bulk) f.TryAddCharacters("0123456789.KгрнЇжа ");
        return f;
    }

    IEnumerator Fonts()
    {
        yield return new WaitForSecondsRealtime(3);
        var o = new GameObject("Fonts", typeof(Canvas), typeof(Image));
        var cv = o.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 999;
        int n = 0;
        Debug.Log(Try("game", () => Theme.Bold, o.transform, n++));
        foreach (var m in new[] { "SDFAA", "SDFAA_HINTED", "SDF", "SDF8", "SDF16", "SDF32", "SMOOTH" })
        {
            var mode = (UnityEngine.TextCore.LowLevel.GlyphRenderMode)System.Enum.Parse(typeof(UnityEngine.TextCore.LowLevel.GlyphRenderMode), m);
            Debug.Log(Try(m, () => Make("Rubik-ExtraBold", 64, 7, mode, true), o.transform, n++));
        }
        var aa = UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA;
        Debug.Log(Try("single", () => Make("Rubik-ExtraBold", 64, 7, aa, false), o.transform, n++));
        Debug.Log(Try("90_9", () => Make("Rubik-ExtraBold", 90, 9, aa, true), o.transform, n++));
        Debug.Log(Try("64_8", () => Make("Rubik-ExtraBold", 64, 8, aa, true), o.transform, n++));
        Debug.Log(Try("medium", () => Make("Rubik-Medium", 64, 7, aa, true), o.transform, n++));
        Debug.Log(Try("tmpdefault", () => TMPro.TMP_Settings.defaultFontAsset, o.transform, n++));
        yield return Shot("fonts");
        Application.Quit();
    }

    IEnumerator Start()
    {
        if (Arg("-fonts") != null) { yield return Fonts(); yield break; }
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
            for (int i = 0; i < 15; i++) food.Upgrade(food.Businesses[0]);
            food.Unlock(food.Businesses[1]);
            food.HireManager(food.Businesses[0]);
            food.ExpandTill(food.Businesses[0]);
            gm.BuyProtection(EventDefinitions.Protections[1]);
            gm.ToggleScheme(food, Schemes.For("branch_food")[1]);
            FindObjectOfType<MainUI>().Rebuild();
            yield return Shot("6_profile");
            Tab(1); yield return Shot("3_managers");
            Tab(2); yield return Shot("4_finances");
            Tab(3); yield return Shot("5_forbes");
            Tab(0); yield return Shot("2_business");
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
            Tab(0); yield return Shot("9_german");
            Language.Choose("uk");
        }
        Application.Quit();
    }
}
