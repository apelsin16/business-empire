using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Малюнок бізнесу: основа, назва на вивісці й прикраси, які додаються з рівнями.
// Файли лежать у Resources/Art: <бізнес>, <бізнес>_up1…4 і спільні small_*
public class BusinessArt : MonoBehaviour
{
    private const string FOLDER   = "Art/";
    private const float  RATIO    = 1024f / 358f;
    private const int    CROWDS   = 3;    // скільки є наборів гостей
    private const float  POP_TIME = 0.35f;

    // Висота, за якої малюнок на всю ширину картки видно цілим: екрани бувають вужчі й ширші
    public static float Height =>
        (((RectTransform)UIFactory.MainCanvas()).rect.width - 2 * UIFactory.LIST_PADDING) / RATIO;

    // Місце назви на вивісці, частки малюнка; однакове для всіх бізнесів
    private static readonly Rect SignArea = new Rect(0.305f, 0.505f, 0.39f, 0.14f);

    // Золота дошка легендарного бізнесу; лежить під назвою, а не перед нею, як прикраси
    private const string GOLD_SIGN = "small_legend";

    // Прикраси від дальніх до ближніх. {0} — ключ бізнесу, {1} — набір гостей.
    // Рівні 2, 5, 10 і 20 — це покращення з Improvements, на решті спільні прикраси
    private static readonly (int level, string picture)[] Layers =
    {
        (3,  "small_garland"),
        (6,  "small_band"),
        (7,  "small_lanterns"),
        (9,  "small_awning"),
        (16, "small_bulbs"),
        (18, "small_balloons"),
        (Improvements.Levels[0], "{0}_up1"),
        (Improvements.Levels[1], "{0}_up2"),
        (Improvements.Levels[2], "{0}_up3"),
        (Improvements.Levels[3], "{0}_up4"),
        (14, "small_carpet"),
        (4,  "small_pots"),
        (GUESTS_LEVEL, "small_guests_{1}"),
        (FAMILY_LEVEL, "small_family_{1}"),
        (25, "small_rich"),
    };

    [Serializable]
    private class Places
    {
        public Place[] places;
    }

    // Де на малюнку стоїть обрізана прикраса, у частках від лівого нижнього кута
    [Serializable]
    private class Place
    {
        public string name;
        public float x, y, w, h;
    }

    private static Dictionary<string, Place> _places;

    private const int GUESTS_LEVEL = 8;  // замість цих гусей набір приводить своїх
    private const int FAMILY_LEVEL = 12;

    private readonly GameObject[] _layers = new GameObject[Layers.Length];
    private readonly List<(Transform layer, float start)> _popping = new List<(Transform, float)>();
    private Transform _picture;
    private TMP_Text _sign;
    private GameObject _gold;
    private Image _set;
    private string _shownSet;
    private int _shownLevel;

    public static BusinessArt Create(RectTransform frame) => frame.gameObject.AddComponent<BusinessArt>();

    // Сама основа, без прикрас: для великого малюнка й мініатюр
    public static Image Fill(RectTransform frame, BusinessData business)
    {
        frame.GetComponent<Mask>().showMaskGraphic = false;
        var art = UIFactory.Create("Image", frame, typeof(Image), typeof(AspectRatioFitter)).GetComponent<Image>();
        art.sprite        = Resources.Load<Sprite>(FOLDER + business.businessName);
        art.raycastTarget = false;
        var fitter = art.GetComponent<AspectRatioFitter>();
        fitter.aspectRatio = RATIO;
        fitter.aspectMode  = AspectRatioFitter.AspectMode.EnvelopeParent;
        return art;
    }

    public void Show(BusinessState state)
    {
        bool first = _picture == null;
        if (first)
        {
            _picture = Fill((RectTransform)transform, state.data).transform;
            BuildSign();
        }
        SetSign(state.signName);
        ShowSet(GameManager.Instance.Shop.SetFor(state.data.businessName));
        if (_shownLevel == state.level) return;
        _shownLevel = state.level;
        if (state.IsLegendary && _gold == null) BuildGoldSign(!first);

        for (int i = 0; i < Layers.Length; i++)
        {
            if (_layers[i] != null || state.level < Layers[i].level) continue;
            _layers[i] = BuildLayer(i, state.data.businessName);
            // Нова прикраса вистрибує, а ті, що вже були, просто стоять
            if (!first && _layers[i] != null) _popping.Add((_layers[i].transform, Time.unscaledTime));
        }
        ShowCrowd();
    }

    // Для магазину: бізнес без рівнів, із чужою назвою й набором, якого ще не куплено
    public void ShowPreview(BusinessData business, string signName, string set)
    {
        if (_picture == null)
        {
            _picture = Fill((RectTransform)transform, business).transform;
            BuildSign();
        }
        SetSign(signName);
        ShowSet(set);
    }

    void ShowSet(string set)
    {
        if (set == _shownSet) return;
        _shownSet = set;
        if (_set == null)
        {
            _set = UIFactory.Create("Set", _picture, typeof(Image)).GetComponent<Image>(); // найближче до глядача
            UIFactory.Stretch(_set.rectTransform);
            _set.raycastTarget = false;
        }
        _set.gameObject.SetActive(set != null);
        if (set != null) _set.sprite = Resources.Load<Sprite>(FOLDER + set);
        ShowCrowd();
    }

    void ShowCrowd()
    {
        for (int i = 0; i < Layers.Length; i++)
            if (_layers[i] != null && (Layers[i].level == GUESTS_LEVEL || Layers[i].level == FAMILY_LEVEL))
                _layers[i].SetActive(_shownSet == null);
    }

    void SetSign(string signName) => _sign.text = signName.ToUpper();

    void Update()
    {
        for (int i = _popping.Count - 1; i >= 0; i--)
        {
            var (layer, start) = _popping[i];
            float t = Mathf.Clamp01((Time.unscaledTime - start) / POP_TIME);
            layer.localScale = Vector3.one * (t + 0.35f * Mathf.Sin(t * Mathf.PI)); // трохи більша за себе й назад
            if (t >= 1) _popping.RemoveAt(i);
        }
    }

    void BuildSign()
    {
        var text = UIFactory.Title(_picture, 29);
        SetArea(text.rectTransform, SignArea);
        text.richText         = false;
        text.alignment        = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin      = 14;
        text.fontSizeMax      = 29;
        text.color            = Color.white;
        text.enableVertexGradient = true;
        text.colorGradient    = new VertexGradient(Theme.SignTop, Theme.SignTop, Theme.SignBottom, Theme.SignBottom);
        text.raycastTarget    = false;
        _sign = text;
    }

    void BuildGoldSign(bool pop)
    {
        _gold = BuildPicture(GOLD_SIGN);
        if (_gold == null) return;
        _gold.transform.SetAsFirstSibling();
        _sign.enableVertexGradient = false; // золоті літери на золоті не прочитати
        _sign.color = Theme.Ink;
        if (pop) _popping.Add((_gold.transform, Time.unscaledTime));
    }

    GameObject BuildLayer(int index, string businessKey)
    {
        int crowd = 0;
        foreach (char letter in businessKey) crowd += letter;
        string picture = string.Format(Layers[index].picture, businessKey, crowd % CROWDS);
        var layer = BuildPicture(picture);
        if (layer == null) return null;

        // Порядок накладання не залежить від того, що з'явилося раніше.
        // Назва лежить одразу над основою, тож перед нею стоять лише ближчі прикраси
        int position = _gold == null ? 1 : 2;
        for (int i = 0; i < index; i++)
            if (_layers[i] != null) position++;
        layer.transform.SetSiblingIndex(position);
        return layer;
    }

    // Обрізаний малюнок на своєму місці; null, якщо його немає
    GameObject BuildPicture(string picture)
    {
        if (!FindPlace(picture, out var place)) return null;

        var layer = UIFactory.Create(picture, _picture, typeof(Image));
        SetArea(layer, new Rect(place.x, place.y, place.w, place.h));
        layer.pivot = new Vector2(0.5f, 0); // росте від землі
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        var image = layer.GetComponent<Image>();
        image.sprite        = Resources.Load<Sprite>(FOLDER + picture);
        image.raycastTarget = false;
        return layer.gameObject;
    }

    static void SetArea(RectTransform rect, Rect area)
    {
        rect.anchorMin = area.min;
        rect.anchorMax = area.max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static bool FindPlace(string picture, out Place place)
    {
        if (_places == null)
        {
            _places = new Dictionary<string, Place>();
            foreach (var p in JsonUtility.FromJson<Places>(Resources.Load<TextAsset>(FOLDER + "places").text).places)
                _places[p.name] = p;
        }
        return _places.TryGetValue(picture, out place);
    }
}
