using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Прості UI-елементи для екранів, які будуються кодом
public static class UIFactory
{
    public const float LIST_PADDING = 27f;
    public const float ROW_PADDING  = 32f;

    // Для Text: ширина за самим текстом
    public const float AUTO = -1f;

    private const float CARD_RADIUS = 40f;

    // Вертикальний список зі скролом на весь батьківський елемент; повертає контейнер для рядків
    public static RectTransform ScrollList(Transform parent)
    {
        var view = Create("ScrollList", parent, typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        Stretch(view);
        view.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f); // ловить перетягування

        var content = Create("Content", view, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot     = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;

        var layout = content.GetComponent<VerticalLayoutGroup>();
        const int padding = (int)LIST_PADDING;
        layout.padding = new RectOffset(padding, padding, padding, padding * 2);
        layout.spacing = LIST_PADDING;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = view.GetComponent<ScrollRect>();
        scroll.viewport   = view;
        scroll.content    = content;
        scroll.horizontal = false;
        return content;
    }

    public static RectTransform Row(Transform parent, float height)
    {
        var row = Create("Row", parent, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        Round(row.GetComponent<Image>(), Theme.Card, CARD_RADIUS);
        row.GetComponent<LayoutElement>().preferredHeight = height;

        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)ROW_PADDING, (int)ROW_PADDING, 16, 16);
        layout.spacing = 20;
        layout.childForceExpandWidth = false;
        return row;
    }

    // Картка, висота якої залежить від вмісту; рядки йдуть зверху вниз
    public static RectTransform Card(Transform parent)
    {
        var card = Create("Card", parent, typeof(Image), typeof(VerticalLayoutGroup));
        Round(card.GetComponent<Image>(), Theme.Card, CARD_RADIUS);

        var layout = card.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset((int)ROW_PADDING, (int)ROW_PADDING, 28, 32);
        layout.spacing = 18;
        layout.childForceExpandHeight = false;
        return card;
    }

    // Рядок без тла: елементи поруч, висота за найвищим
    public static RectTransform Line(Transform parent)
    {
        var line = Create("Line", parent, typeof(HorizontalLayoutGroup));
        var layout = line.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 20;
        layout.childForceExpandWidth = false;
        return line;
    }

    // Рядок "назва — значення": назва зліва, значення справа
    public static TMP_Text Pair(Transform parent, float size, string name, bool bold = false)
    {
        var line = Line(parent);
        Text(line, size).text = name;
        return bold ? Title(line, size, AUTO) : Text(line, size, AUTO);
    }

    // Назва й підпис під нею; займає вільне місце рядка
    public static TMP_Text Caption(Transform row, string name)
    {
        var stack = Create("Caption", row, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        SetSize(stack, 0, 0);
        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment         = TextAnchor.MiddleLeft;
        layout.childForceExpandHeight = false;

        var title = Title(stack, 36, 0, 46);
        ShrinkToFit(title, 24);
        title.text = name;
        var caption = Text(stack, 30);
        caption.color = Theme.Muted;
        return caption;
    }

    // Смужка, заповнена на частину; повертає заповнення, частку задає SetFill
    public static RectTransform Bar(Transform parent, Color color, float radius)
    {
        var track = Create("Track", parent, typeof(Image), typeof(Mask));
        Round(track.GetComponent<Image>(), Theme.Track, radius);
        var fill = Create("Fill", track, typeof(Image));
        Stretch(fill);
        fill.GetComponent<Image>().color = color;
        return fill;
    }

    public static void SetFill(RectTransform fill, double part) =>
        fill.anchorMax = new Vector2(Mathf.Clamp01((float)part), 1);

    // Прибирає всі дочірні елементи перед повторною побудовою
    public static void Clear(Transform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(false); // Destroy спрацює лише в кінці кадру
            Object.Destroy(child.gameObject);
        }
    }

    // width = 0: елемент займає вільне місце рядка, AUTO: рівно стільки, скільки текст
    public static TMP_Text Text(Transform parent, float size, float width = 0, float height = 0)
    {
        var rect = Create("Text", parent, typeof(TextMeshProUGUI), typeof(LayoutElement));
        SetSize(rect, width, height);
        var text = rect.GetComponent<TextMeshProUGUI>();
        text.font          = Theme.Regular;
        text.fontSize      = size;
        text.color         = Theme.Ink;
        text.alignment     = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        return text;
    }

    public static TMP_Text Title(Transform parent, float size, float width = 0, float height = 0)
    {
        var text = Text(parent, size, width, height);
        text.font = Theme.Bold;
        return text;
    }

    // Довгий текст зменшується, щоб лишитися в один рядок
    public static void ShrinkToFit(TMP_Text text, float minSize)
    {
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = minSize;
        text.enableAutoSizing = true;
    }

    public static GameButton Button(Transform parent, UnityAction onClick, float width = 0)
    {
        var rect = Create("Button", parent, typeof(Image), typeof(GameButton), typeof(LayoutElement));
        SetSize(rect, width, 110);
        var button = rect.GetComponent<GameButton>();
        button.onClick.AddListener(onClick);
        return button;
    }

    // Хрестик у шапці екрана, який закриває всю гру
    public static void CloseButton(Transform line, UnityAction onClick, float width)
    {
        var close = Create("Close", line, typeof(Image), typeof(Button), typeof(LayoutElement));
        Round(close.GetComponent<Image>(), Theme.Tab, 30);
        close.GetComponent<LayoutElement>().minWidth = width;
        close.GetComponent<Button>().onClick.AddListener(onClick);
        var cross = Create("Cross", close, typeof(Image));
        cross.sizeDelta = new Vector2(42, 42);
        cross.GetComponent<Image>().sprite = Theme.Icon("close");
        cross.GetComponent<Image>().raycastTarget = false;
    }

    // Заокруглений прямокутник; topOnly — заокруглені лише верхні кути
    public static void Round(Image image, Color color, float radius, bool topOnly = false)
    {
        image.sprite = topOnly ? Theme.RoundTop : Theme.Round;
        image.type   = Image.Type.Sliced;
        image.color  = color;
        image.pixelsPerUnitMultiplier = Theme.RadiusMultiplier(radius);
    }

    public static void SetLabel(Button button, string text) =>
        button.GetComponentInChildren<TMP_Text>(true).text = text;

    public static Transform MainCanvas()
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        return canvas != null ? canvas.rootCanvas.transform : null;
    }

    // Вікно по центру із затемненням. root — що знищити, щоб закрити; null, якщо немає Canvas
    public static RectTransform Popup(string name, float height, out GameObject root)
    {
        root = null;
        var canvas = MainCanvas();
        if (canvas == null) return null;

        var background = Create(name, canvas, typeof(Image));
        Stretch(background);
        background.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.16f, 0.7f);
        root = background.gameObject;

        var panel = Create("Panel", background, typeof(Image), typeof(VerticalLayoutGroup));
        panel.sizeDelta = new Vector2(780, height);
        Round(panel.GetComponent<Image>(), Theme.Card, CARD_RADIUS);
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 40, 40);
        layout.spacing = 30;
        layout.childForceExpandHeight = false;
        return panel;
    }

    // Те саме вікно, але висота за вмістом
    public static RectTransform PopupFitted(string name, out GameObject root)
    {
        var panel = Popup(name, 0, out root);
        if (panel != null)
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return panel;
    }

    public static TMP_Text PopupTitle(Transform panel, string text)
    {
        var title = Title(panel, 48);
        title.alignment = TextAlignmentOptions.Center;
        title.text      = text;
        return title;
    }

    // Малюнок цілим у рядку або колонці; width = 0: займає вільне місце
    public static Image Picture(Transform parent, Sprite sprite, float width, float height)
    {
        var rect = Create("Picture", parent, typeof(Image), typeof(LayoutElement));
        SetSize(rect, width, height);
        var image = rect.GetComponent<Image>();
        image.sprite         = sprite;
        image.preserveAspect = true;
        image.raycastTarget  = false;
        return image;
    }

    // Поле для короткого тексту
    public static TMP_InputField Input(Transform parent, string placeholder, int maxLength)
    {
        var rect = Create("Input", parent, typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
        SetSize(rect, 0, 110);
        Round(rect.GetComponent<Image>(), Theme.Track, 30);
        var input = rect.GetComponent<TMP_InputField>();
        input.enabled = false; // курсор створюється під час увімкнення, коли текст уже призначено

        var area = Create("Area", rect, typeof(RectMask2D));
        Stretch(area);
        area.offsetMin = new Vector2(ROW_PADDING, 0);
        area.offsetMax = new Vector2(-ROW_PADDING, 0);
        var hint = Text(area, 38);
        hint.color = Theme.Muted;
        hint.text  = placeholder;
        var text = Text(area, 38);
        text.richText = false;
        Stretch(hint.rectTransform);
        Stretch(text.rectTransform);

        input.textViewport   = area;
        input.textComponent  = text;
        input.placeholder    = hint;
        input.characterLimit = maxLength;
        input.lineType       = TMP_InputField.LineType.SingleLine;
        input.customCaretColor = true;
        input.caretColor     = Theme.Ink;
        input.caretWidth     = 4;
        input.enabled = true;
        return input;
    }

    // Текст займає у вікні все місце, що лишилося від кнопок
    public static TMP_Text PopupText(Transform panel)
    {
        var text = Text(panel, 36);
        text.alignment = TextAlignmentOptions.Center;
        text.GetComponent<LayoutElement>().flexibleHeight = 1;
        return text;
    }

    public static RectTransform Create(string name, Transform parent, params System.Type[] components)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        foreach (var component in components) rect.gameObject.AddComponent(component);
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Смуга на всю ширину батька: відступ від його верху або низу та висота
    public static void Top(RectTransform rect, float top, float height, float left = 0, float right = 0)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void Bottom(RectTransform rect, float bottom, float height, float left = 0, float right = 0)
    {
        rect.anchorMin = new Vector2(0, 0);
        rect.anchorMax = new Vector2(1, 0);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }

    static void SetSize(RectTransform rect, float width, float height)
    {
        var layout = rect.GetComponent<LayoutElement>();
        if (width > 0) layout.minWidth = layout.preferredWidth = width;
        else if (width == 0) { layout.preferredWidth = 0; layout.flexibleWidth = 1; }
        if (height > 0) layout.preferredHeight = height;
    }
}
