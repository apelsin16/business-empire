using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Заставка з логотипом під час запуску: зникає сама або від дотику
public class LaunchScreenUI : MonoBehaviour, IPointerClickHandler
{
    private const float LOGO_WIDTH   = 1000f;
    private const float SHOW_SECONDS = 1.6f;
    private const float FADE_SECONDS = 0.4f;
    private const int   SORTING      = 100; // над вікнами, які з'являються на старті

    private CanvasGroup _group;
    private float _left = SHOW_SECONDS + FADE_SECONDS;

    public static void Create(Transform parent)
    {
        var rect = UIFactory.Create("LaunchScreen", parent,
            typeof(Canvas), typeof(GraphicRaycaster), typeof(Image), typeof(CanvasGroup));
        UIFactory.Stretch(rect);
        rect.offsetMin = new Vector2(-MainUI.BLEED, -MainUI.BLEED);
        rect.offsetMax = new Vector2(MainUI.BLEED, MainUI.BLEED);
        rect.GetComponent<Image>().color = Theme.Paper;

        var canvas = rect.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder    = SORTING;

        var logo = Logo(rect);
        logo.sizeDelta = new Vector2(LOGO_WIDTH, LOGO_WIDTH);
        rect.gameObject.AddComponent<LaunchScreenUI>()._group = rect.GetComponent<CanvasGroup>();
    }

    // Логотип мовою гри; вписується в розмір, який йому дали
    public static RectTransform Logo(Transform parent)
    {
        var rect  = UIFactory.Create("Logo", parent, typeof(Image));
        var image = rect.GetComponent<Image>();
        image.sprite         = Theme.Icon(Loc.T("logo_image"));
        image.preserveAspect = true;
        image.raycastTarget  = false;
        return rect;
    }

    public void OnPointerClick(PointerEventData eventData) => _left = Mathf.Min(_left, FADE_SECONDS);

    void Update()
    {
        // Перший кадр після завантаження довгий, він не має з'їсти заставку
        _left -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        _group.alpha = Mathf.Clamp01(_left / FADE_SECONDS);
        if (_left <= 0) Destroy(gameObject);
    }
}
