using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Кільце з числом клієнтів: заповнюється до наступної цілі
public class CustomerRing : MonoBehaviour
{
    private const float FILL_SPEED = 3f;    // повних кілець за секунду
    private const float PULSE_TIME = 0.6f;
    private const float PULSE_SIZE = 0.25f;

    private Image _fill;
    private TMP_Text _count;
    private float _part = -1;
    private float _pulse = PULSE_TIME;

    public static CustomerRing Create(Transform parent, float size)
    {
        var rect = UIFactory.Create("Customers", parent);
        rect.sizeDelta = new Vector2(size, size);
        return rect.gameObject.AddComponent<CustomerRing>();
    }

    void Awake()
    {
        BuildCircle(Theme.Track);
        _fill = BuildCircle(Theme.Money);
        _fill.type          = Image.Type.Filled;
        _fill.fillMethod    = Image.FillMethod.Radial360;
        _fill.fillOrigin    = (int)Image.Origin360.Top;
        _fill.fillClockwise = true;

        _count = UIFactory.Title(transform, 54);
        UIFactory.Stretch(_count.rectTransform);
        _count.alignment = TextAlignmentOptions.Center;
    }

    Image BuildCircle(Color color)
    {
        var circle = UIFactory.Create("Circle", transform, typeof(Image));
        UIFactory.Stretch(circle);
        var image = circle.GetComponent<Image>();
        image.sprite        = Theme.Icon("ring");
        image.color         = color;
        image.raycastTarget = false;
        return image;
    }

    public void Show(int customers, double part)
    {
        _count.text = customers.ToString();
        if (_part < 0) _fill.fillAmount = (float)part; // щойно відкриту картку показуємо одразу як є
        _part = (float)part;
    }

    // Досягнуто цілі: кільце стрибає й починає нове коло
    public void Pulse()
    {
        _pulse = 0;
        _fill.fillAmount = 0;
    }

    void Update()
    {
        _fill.fillAmount = Mathf.MoveTowards(_fill.fillAmount, _part, FILL_SPEED * Time.unscaledDeltaTime);
        if (_pulse >= PULSE_TIME) return;
        _pulse += Time.unscaledDeltaTime;
        float wave = Mathf.Sin(Mathf.Clamp01(_pulse / PULSE_TIME) * Mathf.PI);
        transform.localScale = Vector3.one * (1 + PULSE_SIZE * wave);
    }
}
