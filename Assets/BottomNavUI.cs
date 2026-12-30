using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Нижнє меню: перемикає екрани
public class BottomNavUI : MonoBehaviour
{
    public const float HEIGHT = 124f;

    private const string FINDS = "nav_finds";
    private const float  BADGE = 38f;

    // Порядок екранів у MainUI. Іконка: Resources/UI/nav_*, напис: ключ nav_* у GameStrings
    private static readonly string[] Items =
        { "nav_business", "nav_managers", "nav_finances", FINDS, "nav_forbes" };

    private GameObject[] _screens;
    private Image[] _icons;
    private TMP_Text[] _labels;
    private TMP_Text _newFinds;

    public int Current { get; private set; }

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

        GameManager.Instance.OnFindsChanged += RefreshNewFinds;
        RefreshNewFinds();
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnFindsChanged -= RefreshNewFinds;
    }

    // Червоний кружок: скільки знахідок гравець ще не бачив у колекції
    void BuildBadge(Transform item)
    {
        var badge = UIFactory.Create("New", item, typeof(Image));
        badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1);
        badge.sizeDelta        = new Vector2(BADGE, BADGE);
        badge.anchoredPosition = new Vector2(36, -24);
        UIFactory.Round(badge.GetComponent<Image>(), Theme.Alert, BADGE / 2);
        badge.GetComponent<Image>().raycastTarget = false;

        _newFinds = UIFactory.Title(badge, 25);
        UIFactory.Stretch(_newFinds.rectTransform);
        _newFinds.alignment = TextAlignmentOptions.Center;
        _newFinds.color     = Color.white;
    }

    void RefreshNewFinds()
    {
        int unseen = GameManager.Instance.Finds.State.unseen;
        _newFinds.transform.parent.gameObject.SetActive(unseen > 0);
        _newFinds.text = unseen.ToString();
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

        if (Items[index] == FINDS) BuildBadge(item);
    }

    public GameObject ShowScreen(int index)
    {
        Current = index;
        for (int i = 0; i < Items.Length; i++)
        {
            bool active = i == index;
            _screens[i].SetActive(active);
            _icons[i].color  = active ? Theme.Accent : Theme.Muted;
            _labels[i].color = active ? Theme.Accent : Theme.Muted;
            _labels[i].font  = active ? Theme.Bold : Theme.Regular;
        }
        if (Items[index] == FINDS) GameManager.Instance.SeeFinds();
        return _screens[index];
    }
}
