using UnityEngine;

// Велика кнопка внизу: кожен тап переносить бізнеси гілки на секунду ближче до прибутку
public class TapController : MonoBehaviour
{
    private const float  SIDE        = 27f;
    private const double TAP_SECONDS = 1;

    private GameButton _button;
    private int _taps;

    void Awake()
    {
        _button = UIFactory.Button(transform, Hurry);
        UIFactory.Stretch((RectTransform)_button.transform);
        ((RectTransform)_button.transform).offsetMin = new Vector2(SIDE, 19);
        ((RectTransform)_button.transform).offsetMax = new Vector2(-SIDE, -23);
        _button.SetStyle(Theme.Earn);
        _button.SetFont(Theme.Bold, 45);
        UIFactory.SetLabel(_button, Loc.T("hurry", TAP_SECONDS));
    }

    // Каса повна або бізнес зупинено: підганяти нікого
    void Update()
    {
        var branch = GameManager.Instance.currentBranch;
        _button.interactable = branch != null && branch.CanHurry;
    }

    void Hurry()
    {
        double earned = GameManager.Instance.currentBranch.Hurry(TAP_SECONDS);
        string message = earned > 0 ? Loc.Money(earned) : Loc.T("seconds_left", TAP_SECONDS);

        // Кожен наступний напис трохи збоку, щоб швидкі тапи не зливалися
        float x = (_taps++ * 97) % 300 - 150;
        FlyingText.Show(transform, "+" + message, new Vector2(x, 100));
    }
}
