using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Екран поверх усієї гри, де історію розповідають картками: шапка, список, малюнок, репліки, вибір.
// На ньому стоять вибори, сесія ради й Нацбанк
public abstract class StoryScreenUI : MonoBehaviour
{
    private const float HEADER_HEIGHT = 124f;
    private const float SCENE_RATIO   = 520f / 1024f;
    private const float SCENE_HEIGHT  = 470f; // на планшеті малюнок не ширший за це
    private const float FACE          = 130f;
    private const float RADIUS        = 34f;
    private const float PRICE_WIDTH   = 170f;
    private const float CONTROL       = 88f; // висота повзунка й кнопок біля нього
    private const float KNOB          = 56f;

    protected static readonly Color Right = Theme.Hex("#CFEBD9");
    protected static readonly Color Wrong = Theme.Hex("#F8D5D8");

    protected TMP_Text _title;
    protected TMP_Text _money;
    protected RectTransform _list;
    private RectTransform _safe;

    protected static T Create<T>(string name, Transform canvas) where T : StoryScreenUI
    {
        var root = UIFactory.Create(name, canvas, typeof(Image));
        UIFactory.Stretch(root);
        root.GetComponent<Image>().color = Theme.Sky;
        var screen = root.gameObject.AddComponent<T>();
        screen.Build();
        return screen;
    }

    void Build()
    {
        _safe = UIFactory.Create("Safe", transform, typeof(SafeArea));

        var header = UIFactory.Create("Header", _safe, typeof(Image));
        UIFactory.Top(header, 0, HEADER_HEIGHT);
        header.offsetMin -= new Vector2(MainUI.BLEED, 0);
        header.offsetMax += new Vector2(MainUI.BLEED, MainUI.BLEED);
        header.GetComponent<Image>().color = Theme.Ink;

        var line = UIFactory.Line(_safe);
        UIFactory.Top(line, 14, HEADER_HEIGHT - 28, 36, UIFactory.LIST_PADDING);
        _title = UIFactory.Title(line, 50);
        _title.color = Color.white;
        UIFactory.ShrinkToFit(_title, 30);
        _money = UIFactory.Title(line, 42, UIFactory.AUTO);
        _money.color = Theme.Money;
        UIFactory.CloseButton(line, Close, HEADER_HEIGHT - 28);

        var area = UIFactory.Create("List", _safe);
        UIFactory.Stretch(area);
        area.offsetMax = new Vector2(0, -HEADER_HEIGHT);
        _list = UIFactory.ScrollList(area);
        var layout = _list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 16;
    }

    protected virtual void Close() => Destroy(gameObject);

    // crop: яку частину висоти малюнка видно, зрізаємо верх
    protected void Scene(Sprite sprite, float crop = 1)
    {
        // Список ще не має розміру в кадрі, коли його створено, тож рахуємо від екрана
        var canvas  = (RectTransform)UIFactory.MainCanvas();
        float width = canvas.rect.width * (_safe.anchorMax.x - _safe.anchorMin.x) - 2 * UIFactory.LIST_PADDING;
        float height = Mathf.Min(width * SCENE_RATIO, SCENE_HEIGHT);

        var place = UIFactory.Create("Scene", _list, typeof(LayoutElement));
        place.GetComponent<LayoutElement>().minHeight = height * crop;
        var frame = UIFactory.Create("Frame", place, typeof(Image), typeof(Mask));
        frame.sizeDelta = new Vector2(height / SCENE_RATIO, height * crop);
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, RADIUS);
        var picture = UIFactory.Create("Picture", frame, typeof(Image));
        UIFactory.Bottom(picture, 0, height);
        picture.GetComponent<Image>().sprite = sprite;
        picture.GetComponent<Image>().raycastTarget = false;
    }

    protected TMP_Text Talk(Sprite face, string name, string words)
    {
        var card = UIFactory.Card(_list);
        var line = UIFactory.Line(card);
        UIFactory.Picture(line, face, FACE, FACE);
        var stack = UIFactory.Create("Words", line, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        stack.GetComponent<LayoutElement>().preferredWidth = 0;
        stack.GetComponent<LayoutElement>().flexibleWidth  = 1;
        stack.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        stack.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        stack.GetComponent<VerticalLayoutGroup>().spacing = 6;
        Note(stack, name, Theme.Muted);
        var text = UIFactory.Text(stack, 36);
        text.text = words;
        return text;
    }

    protected static void Heading(Transform card, string text) => UIFactory.Title(card, 41).text = text;

    protected static void Note(Transform card, string text, Color color)
    {
        var note = UIFactory.Text(card, 32);
        note.color = color;
        note.text  = text;
    }

    // Рядок, на який натискають; висота за текстом
    protected static RectTransform Tile(Transform parent, UnityAction onClick, bool usable, Color color)
    {
        var tile = UIFactory.Create("Tile", parent, typeof(Image), typeof(HorizontalLayoutGroup), typeof(CanvasGroup));
        UIFactory.Round(tile.GetComponent<Image>(), color, RADIUS);
        var layout = tile.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)UIFactory.ROW_PADDING, (int)UIFactory.ROW_PADDING, 18, 20);
        layout.spacing = 20;
        layout.childForceExpandWidth = false;
        if (onClick == null) return tile;

        var button = tile.gameObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);
        button.interactable = usable;
        tile.GetComponent<CanvasGroup>().alpha = usable ? 1 : 0.55f;
        return tile;
    }

    protected static void Caption(Transform tile, string name, string text)
    {
        var caption = UIFactory.Caption(tile, name);
        caption.fontSize = 29;
        caption.text     = text;
    }

    protected static TMP_Text Price(Transform tile, string text)
    {
        var price = UIFactory.Title(tile, 34, PRICE_WIDTH);
        price.alignment = TextAlignmentOptions.MidlineRight;
        price.color     = Theme.Accent;
        price.text      = text;
        return price;
    }

    // Повзунок із кнопками «−» і «+». set може взяти не все, тож рукоятка стає туди, що каже get
    protected static void Stepper(Transform card, int min, int max, Func<int> get, Action<int> set)
    {
        var line = UIFactory.Line(card);
        Slider slider = null;
        void Move(int value)
        {
            set(Mathf.Clamp(value, min, max));
            slider.SetValueWithoutNotify(get());
        }
        SmallButton(line, "−", () => Move(get() - 1), CONTROL);

        var root = UIFactory.Create("Slider", line, typeof(Image), typeof(Slider), typeof(LayoutElement));
        root.GetComponent<Image>().color = new Color(0, 0, 0, 0); // уся висота ловить палець
        var size = root.GetComponent<LayoutElement>();
        size.minHeight = CONTROL;
        size.flexibleWidth = 1;
        var fill = UIFactory.Bar(root, Theme.Accent, 9);
        var track = (RectTransform)fill.parent;
        track.anchorMin = new Vector2(0, 0.5f);
        track.anchorMax = new Vector2(1, 0.5f);
        track.sizeDelta = new Vector2(0, 18);
        track.GetComponent<Image>().raycastTarget = fill.GetComponent<Image>().raycastTarget = false;
        var area = UIFactory.Create("Area", root);
        UIFactory.Stretch(area);
        area.offsetMin = new Vector2(KNOB / 2, 0);
        area.offsetMax = new Vector2(-KNOB / 2, 0);
        var knob = UIFactory.Create("Knob", area, typeof(Image));
        knob.sizeDelta = new Vector2(KNOB, KNOB - CONTROL); // висоту рукоятки Slider розтягує
        UIFactory.Round(knob.GetComponent<Image>(), Theme.Accent, KNOB / 2);

        slider = root.GetComponent<Slider>();
        slider.transition   = Selectable.Transition.None;
        slider.fillRect     = fill;
        slider.handleRect   = knob;
        slider.wholeNumbers = true;
        slider.minValue     = min;
        slider.maxValue     = max;
        slider.SetValueWithoutNotify(get());
        slider.onValueChanged.AddListener(value => Move((int)value));

        SmallButton(line, "+", () => Move(get() + 1), CONTROL);
    }

    protected static GameButton SmallButton(Transform line, string text, UnityAction onClick, float width = 0)
    {
        var button = UIFactory.Button(line, onClick, width);
        button.GetComponent<LayoutElement>().preferredHeight = CONTROL;
        button.SetStyle(Theme.Quiet);
        button.SetFont(Theme.Bold, 34);
        UIFactory.SetLabel(button, text);
        return button;
    }

    protected void MainButton(string text, UnityAction onClick)
    {
        var button = UIFactory.Button(_list, onClick);
        button.SetFont(Theme.Bold, 40);
        UIFactory.SetLabel(button, text);
    }
}
