using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Картка розкішної покупки: малюнок, що саме купують далі, і кнопка з ціною
public class LuxuryCard : MonoBehaviour
{
    private const string FOLDER      = "Luxury/";
    private const float  TEXT_HEIGHT = 292f; // усе під малюнком
    private const float  SIDE        = 32f;

    private LuxuryItem _item;
    private Image _picture;
    private TMP_Text _progress;
    private TMP_Text _text;
    private GameButton _buy;
    private TMP_Text _owned;

    private static Luxury Luxury => GameManager.Instance.Luxury;

    public static void Create(Transform list, LuxuryItem item)
    {
        var rect = UIFactory.Create("LuxuryCard", list, typeof(Image), typeof(LayoutElement));
        UIFactory.Round(rect.GetComponent<Image>(), Theme.Card, BusinessCard.RADIUS);
        rect.GetComponent<LayoutElement>().preferredHeight = BusinessArt.Height + TEXT_HEIGHT;

        var card = rect.gameObject.AddComponent<LuxuryCard>();
        card._item = item;
        card.Build();
        card.ShowSteps();
        card.Refresh();
    }

    void OnEnable()
    {
        GameManager.Instance.OnMoneyChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh;
    }

    void Build()
    {
        var frame = UIFactory.Create("Art", transform, typeof(Image), typeof(Mask));
        UIFactory.Top(frame, 0, BusinessArt.Height);
        UIFactory.Round(frame.GetComponent<Image>(), Color.white, BusinessCard.RADIUS, true);
        frame.GetComponent<Mask>().showMaskGraphic = false;
        var picture = UIFactory.Create("Image", frame, typeof(Image));
        UIFactory.Stretch(picture);
        _picture = picture.GetComponent<Image>();
        _picture.raycastTarget = false;

        var title = UIFactory.Title(transform, 41);
        UIFactory.Top(title.rectTransform, BusinessArt.Height + 22, 52, SIDE, _item.HasSteps ? 150 : SIDE);
        UIFactory.ShrinkToFit(title, 28);
        title.text = Loc.T("lux_" + _item.id);

        _progress = UIFactory.Text(transform, 32);
        UIFactory.Top(_progress.rectTransform, BusinessArt.Height + 22, 52, SIDE, SIDE);
        _progress.alignment = TextAlignmentOptions.MidlineRight;
        _progress.color     = Theme.Muted;

        _text = UIFactory.Text(transform, 31);
        UIFactory.Top(_text.rectTransform, BusinessArt.Height + 78, 48, SIDE, SIDE);
        UIFactory.ShrinkToFit(_text, 20);
        _text.color = Theme.Muted;

        _buy = UIFactory.Button(transform, Buy);
        UIFactory.Top((RectTransform)_buy.transform, BusinessArt.Height + 146, 114, SIDE, SIDE);
        _buy.SetFont(Theme.Bold, 38);

        _owned = UIFactory.Title(transform, 38);
        UIFactory.Top(_owned.rectTransform, BusinessArt.Height + 146, 114, SIDE, SIDE);
        _owned.alignment = TextAlignmentOptions.Center;
        _owned.color     = Theme.Positive;
        _owned.text      = Loc.T(_item.HasSteps ? "lux_complete" : "lux_owned");
    }

    void Buy()
    {
        string bought = StepName(Luxury.Steps(_item));
        if (!GameManager.Instance.BuyLuxury(_item)) return;
        ShowSteps();
        Toast.Show(Loc.T("lux_bought", bought));
    }

    // Назва наступного кроку, а коли крок один, то самої покупки
    string StepName(int step) => Loc.T(_item.HasSteps ? $"lux_{_item.id}_{step + 1}" : "lux_" + _item.id);

    // Міняється лише після покупки
    void ShowSteps()
    {
        int  steps    = Luxury.Steps(_item);
        bool complete = Luxury.IsComplete(_item);
        _picture.sprite = Resources.Load<Sprite>(FOLDER + _item.Picture(steps));
        _progress.text  = _item.HasSteps ? $"{steps} / {_item.costs.Length}" : "";
        _text.text      = _item.HasSteps && !complete
            ? Loc.T("lux_next", StepName(steps))
            : Loc.T($"lux_{_item.id}_text");
        _buy.gameObject.SetActive(!complete);
        _owned.gameObject.SetActive(complete);
        if (!complete) UIFactory.SetLabel(_buy, Loc.T("lux_buy", Loc.Dollars(Luxury.NextCost(_item))));
    }

    void Refresh()
    {
        if (_buy == null || Luxury.IsComplete(_item)) return; // OnEnable спрацьовує ще до Build
        _buy.interactable = GameManager.Instance.dollars >= Luxury.NextCost(_item);
    }
}
