using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Прості UI-елементи для екранів, які будуються кодом
public static class UIFactory
{
    public static readonly Color PanelColor  = new Color(0.16f, 0.19f, 0.25f);
    public static readonly Color ButtonColor = new Color(0.13f, 0.59f, 0.95f);

    // Вертикальний список зі скролом на весь екран; повертає контейнер для рядків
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
        layout.padding = new RectOffset(30, 30, 30, 30);
        layout.spacing = 20;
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
        row.GetComponent<Image>().color = PanelColor;
        row.GetComponent<LayoutElement>().preferredHeight = height;

        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 15, 15);
        layout.spacing = 20;
        layout.childForceExpandWidth = false;
        return row;
    }

    // width = 0: елемент займає вільне місце рядка
    public static TMP_Text Text(Transform parent, float size, float width = 0, float height = 0)
    {
        var rect = Create("Text", parent, typeof(TextMeshProUGUI), typeof(LayoutElement));
        SetSize(rect, width, height);
        var text = rect.GetComponent<TextMeshProUGUI>();
        text.fontSize      = size;
        text.color         = Color.white;
        text.alignment     = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        return text;
    }

    public static Button Button(Transform parent, UnityAction onClick, float width = 0)
    {
        var rect = Create("Button", parent, typeof(Image), typeof(Button), typeof(LayoutElement));
        SetSize(rect, width, 0);
        rect.GetComponent<Image>().color = ButtonColor;

        var label = Text(rect, 30);
        label.alignment = TextAlignmentOptions.Center;
        Stretch(label.rectTransform);

        var button = rect.GetComponent<Button>();
        button.onClick.AddListener(onClick);
        return button;
    }

    public static void SetLabel(Button button, string text) =>
        button.GetComponentInChildren<TMP_Text>(true).text = text;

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

    static void SetSize(RectTransform rect, float width, float height)
    {
        var layout = rect.GetComponent<LayoutElement>();
        if (width > 0) layout.minWidth = layout.preferredWidth = width;
        else { layout.preferredWidth = 0; layout.flexibleWidth = 1; }
        if (height > 0) layout.preferredHeight = height;
    }
}
