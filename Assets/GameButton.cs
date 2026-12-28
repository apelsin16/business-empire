using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Об'ємна кнопка: від натискання опускається на свою нижню грань
public class GameButton : Button
{
    private const float EDGE   = 9f;
    private const float RADIUS = 30f;
    private const float ICON_SIZE = 1.3f; // відносно літер
    private const float ICON_GAP  = 14f;

    private ButtonStyle _style = Theme.Spend;
    private Image _face;
    private TMP_Text _label;
    private Image _icon;
    private bool _tintIcon;

    protected override void Awake()
    {
        base.Awake();
        transition = Transition.None;
        targetGraphic = GetComponent<Image>();
        UIFactory.Round(image, Color.white, RADIUS);

        _face = UIFactory.Create("Face", transform, typeof(Image)).GetComponent<Image>();
        _face.raycastTarget = false;
        UIFactory.Stretch(_face.rectTransform);
        UIFactory.Round(_face, Color.white, RADIUS);

        _label = UIFactory.Text(_face.transform, 32);
        _label.alignment = TextAlignmentOptions.Center;
        UIFactory.Stretch(_label.rectTransform);
        Apply(currentSelectionState);
    }

    public void SetStyle(ButtonStyle style)
    {
        _style = style;
        Apply(currentSelectionState);
    }

    public void SetFont(TMP_FontAsset font, float size)
    {
        _label.font     = font;
        _label.fontSize = size;
    }

    // Напис з іконкою перед ним або після нього; біла іконка-силует бере колір напису
    public void SetContent(string text, Sprite icon, bool before)
    {
        if (_icon == null)
        {
            _icon = UIFactory.Create("Icon", _face.transform, typeof(Image)).GetComponent<Image>();
            _icon.raycastTarget  = false;
            _icon.preserveAspect = true;
        }
        _label.text  = text;
        _icon.sprite = icon;
        _tintIcon    = icon == Theme.Icon("play");

        float size = _label.fontSize * ICON_SIZE;
        float side = before ? -1 : 1;
        float room = size + ICON_GAP;
        // Напис з'їжджає вбік, щоб посередині кнопки були вони обоє
        _label.rectTransform.offsetMin = _label.rectTransform.offsetMax = new Vector2(-side * room / 2, 0);
        _icon.rectTransform.sizeDelta        = new Vector2(size, size);
        _icon.rectTransform.anchoredPosition = new Vector2(side * _label.GetPreferredValues(text).x / 2, 0);
        Apply(currentSelectionState);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        Apply(state);
    }

    void Apply(SelectionState state)
    {
        if (_label == null) return; // викликається ще до Awake

        var style = state == SelectionState.Disabled ? Theme.Disabled : _style;
        image.color  = style.edge;
        _face.color  = style.face;
        _label.color = style.ink;
        if (_icon != null) _icon.color = _tintIcon ? style.ink : Color.white;

        bool pressed = state == SelectionState.Pressed;
        _face.rectTransform.offsetMin = new Vector2(0, pressed ? EDGE / 3 : EDGE);
        _face.rectTransform.offsetMax = new Vector2(0, pressed ? -EDGE * 2 / 3 : 0);
    }
}
