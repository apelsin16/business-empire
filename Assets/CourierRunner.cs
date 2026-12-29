using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Гусак, що біжить малюнком бізнесу. Ловимо на дотик, а не на відпускання: він рухається
public class CourierRunner : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    private const float SECONDS = 6.5f;  // за скільки перебігає малюнок
    private const float HEIGHT  = 0.62f; // частка висоти малюнка
    private const float GROUND  = 0.07f;
    private const float STEPS   = 9f;    // швидкість підстрибування
    private const float HOP     = 0.05f; // частка зросту

    private RectTransform _rect;
    private float _from;
    private float _time;
    private Action _onCaught;

    // Від середини малюнка
    public float X => _rect.anchoredPosition.x;

    public static CourierRunner Create(RectTransform art, Action onCaught)
    {
        var rect  = UIFactory.Create("Courier", art, typeof(Image));
        var image = rect.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>("Finds/courier");

        float height = art.rect.height * HEIGHT;
        var size = image.sprite.rect.size;
        rect.sizeDelta = new Vector2(height * size.x / size.y, height);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
        rect.pivot     = new Vector2(0.5f, 0);
        image.raycastPadding = Vector4.one * -30; // пальцем легше влучити

        var runner = rect.gameObject.AddComponent<CourierRunner>();
        runner._rect     = rect;
        runner._onCaught = onCaught;
        bool toRight = UnityEngine.Random.value < 0.5f;
        runner._from = (art.rect.width + rect.sizeDelta.x) / 2 * (toRight ? -1 : 1);
        rect.localScale = new Vector3(toRight ? 1 : -1, 1, 1); // пакунок попереду
        runner.Move();
        return runner;
    }

    void Update()
    {
        _time += Time.deltaTime;
        if (_time >= SECONDS) Destroy(gameObject);
        else Move();
    }

    void Move()
    {
        float height = _rect.sizeDelta.y;
        float ground = ((RectTransform)_rect.parent).rect.height * GROUND;
        float phase  = _time * STEPS;
        _rect.anchoredPosition = new Vector2(
            Mathf.Lerp(_from, -_from, _time / SECONDS),
            ground + Mathf.Abs(Mathf.Sin(phase)) * height * HOP);
        _rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase) * 4);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_onCaught == null) return;
        var caught = _onCaught;
        _onCaught = null; // другий палець того самого гусака вже не зловить
        caught();
        Destroy(gameObject);
    }

    // Порожній навмисно: інакше той самий дотик ще й підганяв би бізнес під гусаком
    public void OnPointerClick(PointerEventData eventData) { }
}
