using UnityEngine;

// Тримає вміст у межах безпечної зони екрана: без вирізу камери й заокруглених кутів
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform _rect;
    private Rect _applied;

    void Awake()
    {
        _rect = (RectTransform)transform;
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != _applied) Apply(); // поворот або зміна розміру вікна
    }

    void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        _applied = Screen.safeArea;
        var size = new Vector2(Screen.width, Screen.height);
        _rect.anchorMin = _applied.min / size;
        _rect.anchorMax = _applied.max / size;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
