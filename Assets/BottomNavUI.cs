using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Нижнє меню: перемикає екрани
public class BottomNavUI : MonoBehaviour
{
    public const float HEIGHT = 124f;

    // Порядок екранів у MainUI. Іконка: Resources/UI/nav_*, напис: ключ nav_* у GameStrings
    private static readonly string[] Items =
        { "nav_business", "nav_managers", "nav_finances", "nav_forbes", "nav_profile" };

    private GameObject[] _screens;
    private Image[] _icons;
    private TMP_Text[] _labels;

    public void Init(GameObject[] screens, int first)
    {
        _screens = screens;
        _icons   = new Image[Items.Length];
        _labels  = new TMP_Text[Items.Length];

        var background = UIFactory.Create("Background", transform, typeof(Image));
        UIFactory.Stretch(background);
        background.offsetMin = new Vector2(-MainUI.BLEED, -MainUI.BLEED);
        background.offsetMax = new Vector2(MainUI.BLEED, 0);
        background.GetComponent<Image>().color = Theme.Card;

        for (int i = 0; i < Items.Length; i++) BuildItem(i);
        ShowScreen(first);
    }

    void BuildItem(int index)
    {
        var item = UIFactory.Create(Items[index], transform, typeof(Image), typeof(Button));
        item.anchorMin = new Vector2((float)index / Items.Length, 0);
        item.anchorMax = new Vector2((index + 1f) / Items.Length, 1);
        item.offsetMin = item.offsetMax = Vector2.zero;
        item.GetComponent<Image>().color = Color.clear; // ловить натискання
        item.GetComponent<Button>().onClick.AddListener(() => ShowScreen(index));

        _icons[index] = UIFactory.Create("Icon", item, typeof(Image)).GetComponent<Image>();
        _icons[index].sprite         = Theme.Icon(Items[index]);
        _icons[index].preserveAspect = true;
        _icons[index].raycastTarget  = false;
        UIFactory.Top(_icons[index].rectTransform, 16, 50);

        _labels[index] = UIFactory.Text(item, 27);
        _labels[index].alignment = TextAlignmentOptions.Center;
        _labels[index].text      = Loc.T(Items[index]);
        UIFactory.ShrinkToFit(_labels[index], 20);
        UIFactory.Top(_labels[index].rectTransform, 70, 38, 4, 4);
    }

    public GameObject ShowScreen(int index)
    {
        for (int i = 0; i < Items.Length; i++)
        {
            bool active = i == index;
            _screens[i].SetActive(active);
            _icons[i].color  = active ? Theme.Accent : Theme.Muted;
            _labels[i].color = active ? Theme.Accent : Theme.Muted;
            _labels[i].font  = active ? Theme.Bold : Theme.Regular;
        }
        return _screens[index];
    }
}
