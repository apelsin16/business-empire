using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Час від часу випускає гусака-посильного на малюнок відкритого бізнесу.
// Живе на екрані "Бізнеси", тож на інших екранах час до гусака не йде
public class Courier : MonoBehaviour
{
    private const float FIRST_SECONDS  = 20f;
    private const float CAUGHT_SECONDS = 90f;
    private const float MISSED_SECONDS = 30f; // утік: скоро спробує ще раз
    private const float BADGE_WIDTH    = 330f;
    private const float BADGE_HEIGHT   = 68f;

    private RectTransform _view;
    private List<GameObject> _cards;
    private CourierRunner _runner;
    private bool _running;
    private float _wait = FIRST_SECONDS;

    private GameObject _badge;
    private TMP_Text _badgeText;
    private long _shownSeconds = -1;

    // cards — картки, які зараз на екрані; список той самий, змінюється лише вміст
    public static void Create(RectTransform view, List<GameObject> cards)
    {
        var courier = view.gameObject.AddComponent<Courier>();
        courier._view  = view;
        courier._cards = cards;
        courier.BuildBadge();
    }

    // Плашка прискорення лежить поверх списку, щоб картки не стрибали під пальцем
    void BuildBadge()
    {
        var badge = UIFactory.Create("Boost", _view, typeof(Image));
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0.5f, 1);
        badge.sizeDelta        = new Vector2(BADGE_WIDTH, BADGE_HEIGHT);
        badge.anchoredPosition = new Vector2(0, -8);
        var image = badge.GetComponent<Image>();
        UIFactory.Round(image, Theme.Money, BADGE_HEIGHT / 2);
        image.raycastTarget = false;

        _badgeText = UIFactory.Title(badge, 34);
        UIFactory.Stretch(_badgeText.rectTransform);
        _badgeText.alignment = TextAlignmentOptions.Center;
        _badge = badge.gameObject;
        _badge.SetActive(false);
    }

    void Update()
    {
        RefreshBadge();

        if (_running)
        {
            if (_runner != null) return;
            _running = false; // утік або картку прибрали
            _wait    = MISSED_SECONDS;
        }

        if (!GameManager.Instance.TutorialDone || ElectionScreenUI.IsOpen) return; // під виборами гусака не видно
        _wait -= Time.deltaTime;
        if (_wait > 0) return;

        var art = PickPicture();
        if (art == null) return; // жодного малюнка не видно, гусак чекає
        if (GameManager.Instance.Finds.State.parcels == 0) Toast.Show(Loc.T("courier_hint"));
        _runner  = CourierRunner.Create(art, () => Catch(art));
        _running = true;
    }

    void RefreshBadge()
    {
        long left = System.Math.Max(0, GameManager.Instance.Finds.State.boostUntil - GameManager.Now);
        if (left == _shownSeconds) return;
        _shownSeconds = left;
        _badge.SetActive(left > 0);
        if (left > 0) _badgeText.text = Loc.T("finds_boost_left", Finds.BOOST_FACTOR, left);
    }

    // Випадковий відкритий бізнес, чий малюнок видно повністю
    RectTransform PickPicture()
    {
        var visible = new List<RectTransform>();
        foreach (var card in _cards)
        {
            if (card == null) continue;
            var art = card.GetComponentInChildren<BusinessArt>(); // у закритого бізнесу неактивний
            if (art != null && IsVisible((RectTransform)art.transform)) visible.Add((RectTransform)art.transform);
        }
        return visible.Count > 0 ? visible[Random.Range(0, visible.Count)] : null;
    }

    bool IsVisible(RectTransform art)
    {
        var corners = new Vector3[4]; // від лівого нижнього за годинниковою стрілкою
        art.GetWorldCorners(corners);
        const float slack = 30f; // список із відступом, тож трохи за край не страшно
        return _view.InverseTransformPoint(corners[0]).y >= _view.rect.yMin - slack &&
               _view.InverseTransformPoint(corners[1]).y <= _view.rect.yMax + slack;
    }

    void Catch(RectTransform art)
    {
        float x  = Mathf.Clamp(_runner.X, -260, 260);
        _running = false;
        _wait    = CAUGHT_SECONDS;

        var parcel = GameManager.Instance.OpenParcel();
        if (parcel.kind == ParcelKind.Find)
        {
            FindPopup.ShowNew(parcel);
            return;
        }
        string message = parcel.kind == ParcelKind.Cash
            ? "+" + Loc.Money(parcel.cash)
            : Loc.T("finds_boost", Finds.BOOST_FACTOR, Finds.BOOST_SECONDS);
        // Не всередині малюнка: там напис обрізала б маска
        FlyingText.Show(art.parent, message, new Vector2(x, -BusinessArt.Height * 0.5f), 1.6f);
    }
}
