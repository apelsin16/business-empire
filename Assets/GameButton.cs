using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Об'ємна кнопка: від натискання опускається на свою нижню грань
public class GameButton : Button
{
    private const float EDGE   = 9f;
    private const float RADIUS = 30f;

    private ButtonStyle _style = Theme.Spend;
    private Image _face;
    private TMP_Text _label;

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

        bool pressed = state == SelectionState.Pressed;
        _face.rectTransform.offsetMin = new Vector2(0, pressed ? EDGE / 3 : EDGE);
        _face.rectTransform.offsetMax = new Vector2(0, pressed ? -EDGE * 2 / 3 : 0);
    }
}
