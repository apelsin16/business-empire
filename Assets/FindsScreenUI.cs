using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран колекції: спільний множник і чотири набори знахідок
public class FindsScreenUI : MonoBehaviour
{
    private const float TILE_HEIGHT = 200f;

    private static readonly Color Unknown = new Color(0.08f, 0.16f, 0.29f, 0.22f); // лише обриси

    private RectTransform _list;
    private bool _ready;

    private static Finds Finds => GameManager.Instance.Finds;

    void Awake() => _list = UIFactory.ScrollList(transform);

    // Знахідки з'являються лише на екрані бізнесів, тож досить будувати при відкритті
    void OnEnable()
    {
        if (_ready) Build(); // OnEnable спрацьовує ще до Start, коли екран лише створюють
    }

    void Start()
    {
        _ready = true;
        Build();
    }

    void Build()
    {
        UIFactory.Clear(_list);
        var card = UIFactory.Card(_list);
        UIFactory.Title(card, 41).text = Loc.T("finds_title");
        var factor = UIFactory.Title(card, 77);
        factor.color = Theme.Positive;
        factor.text  = FindPopup.Factor(Finds.Multiplier);
        var hint = UIFactory.Text(card, 30);
        hint.color = Theme.Muted;
        hint.text  = Loc.T("finds_hint", Finds.BONUS * 100, Finds.MAX_COPIES, Finds.SET_FACTOR);

        foreach (var set in Finds.Sets) BuildSet(set);
    }

    void BuildSet(FindSet set)
    {
        var card = UIFactory.Card(_list);
        bool complete = Finds.IsComplete(set);
        var status = UIFactory.Pair(card, 38, Loc.T("finds_set_" + set.id), true);
        status.text  = complete
            ? FindPopup.Factor(Finds.SET_FACTOR)
            : $"{Finds.FoundIn(set)} / {set.finds.Length}";
        status.color = complete ? Theme.Positive : Theme.Muted;

        var row = UIFactory.Create("Finds", card, typeof(HorizontalLayoutGroup));
        row.GetComponent<HorizontalLayoutGroup>().spacing = 16;
        foreach (var find in set.finds) BuildFind(row, find);
    }

    static void BuildFind(Transform row, Find find)
    {
        int copies = Finds.Copies(find);
        var cell = UIFactory.Create("Find", row, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        cell.GetComponent<LayoutElement>().preferredWidth = 0; // усі чотири однакові
        cell.GetComponent<LayoutElement>().flexibleWidth  = 1;
        var layout = cell.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 6;
        layout.childForceExpandHeight = false;

        var tile = UIFactory.Create("Tile", cell, typeof(Image), typeof(LayoutElement));
        tile.GetComponent<LayoutElement>().preferredHeight = TILE_HEIGHT;
        UIFactory.Round(tile.GetComponent<Image>(), copies > 0 ? Theme.Sky : Theme.Track, 28);
        var picture = UIFactory.Create("Picture", tile, typeof(Image)).GetComponent<Image>();
        UIFactory.Stretch(picture.rectTransform);
        picture.sprite         = FindPopup.Picture(find);
        picture.preserveAspect = true;
        picture.raycastTarget  = false;
        if (copies == 0) picture.color = Unknown;
        else tile.gameObject.AddComponent<Button>().onClick.AddListener(() => FindPopup.ShowOwned(find));

        Label(cell, copies > 0 ? Loc.T("find_" + find.id) : "?", Theme.Ink);
        Label(cell, copies > 0 ? $"+{Finds.BONUS * 100 * copies:0}%" : "", Theme.Positive).font = Theme.Bold;
    }

    static TMP_Text Label(Transform cell, string text, Color color)
    {
        var label = UIFactory.Text(cell, 28, 0, 36);
        label.alignment = TextAlignmentOptions.Center;
        label.color     = color;
        label.text      = text;
        UIFactory.ShrinkToFit(label, 17);
        return label;
    }
}
