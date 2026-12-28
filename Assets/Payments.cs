using System;
using UnityEngine;
using UnityEngine.UI;

// Справжні гроші й реклама. Поки акаунтів у Google Play, App Store та AdMob немає, усе
// працює пробно: гроші не списуються, замість реклами — коротке вікно. Коли акаунти будуть,
// зміниться лише цей файл. У магазини гру з IS_TEST = true віддавати не можна
public static class Payments
{
    public const bool IS_TEST = true;

    private const int TEST_VIDEO_SECONDS = 3;

    public static string Price(ShopItem item) => Loc.T("price", item.price);

    // onPaid спрацює, лише коли покупка вдалася
    public static void Buy(ShopItem item, string name, Action onPaid)
    {
        var panel = UIFactory.PopupFitted("TestPurchase", out var root);
        if (panel == null) return;

        UIFactory.PopupTitle(panel, name);
        UIFactory.PopupText(panel).text = Loc.T("shop_test_purchase");
        var buy = UIFactory.Button(panel, () =>
        {
            UnityEngine.Object.Destroy(root);
            onPaid();
        });
        UIFactory.SetLabel(buy, Loc.T("shop_buy", Price(item)));
        var cancel = UIFactory.Button(panel, () => UnityEngine.Object.Destroy(root));
        cancel.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(cancel, Loc.T("cancel"));
    }

    public static void Restore() => Toast.Show(Loc.T("shop_test_restore"));

    // onWatched спрацює, лише коли відео додивилися
    public static void ShowVideo(Action onWatched)
    {
        var panel = UIFactory.PopupFitted("TestVideo", out var root);
        if (panel == null) return;

        UIFactory.PopupTitle(panel, Loc.T("shop_test_video"));
        root.AddComponent<TestVideo>().Init(UIFactory.PopupText(panel), TEST_VIDEO_SECONDS, onWatched);
    }

    private class TestVideo : MonoBehaviour
    {
        private TMPro.TMP_Text _text;
        private float _left;
        private Action _onWatched;

        public void Init(TMPro.TMP_Text text, float seconds, Action onWatched)
        {
            _text      = text;
            _left      = seconds;
            _onWatched = onWatched;
            Refresh();
        }

        void Update()
        {
            _left -= Time.unscaledDeltaTime;
            Refresh();
            if (_left > 0) return;
            enabled = false;
            Destroy(gameObject);
            _onWatched();
        }

        void Refresh() => _text.text = Loc.T("shop_test_video_left", Mathf.CeilToInt(Mathf.Max(0, _left)));
    }
}
