using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ряд однакових вкладок на темному тлі: у магазині й на екрані "Менеджери"
public class TabBar
{
    public const float HEIGHT = 105f;

    private const float SIDE = 27f;
    private const float GAP  = 14f;

    private readonly Image[] _tabs;
    private readonly TMP_Text[] _labels;

    // keys: написи у GameStrings; top: відступ від верху батька
    public TabBar(Transform parent, string[] keys, float top, Action<int> onChosen)
    {
        _tabs   = new Image[keys.Length];
        _labels = new TMP_Text[keys.Length];

        var bar = UIFactory.Line(parent);
        UIFactory.Top(bar, top, HEIGHT, SIDE, SIDE);
        bar.GetComponent<HorizontalLayoutGroup>().spacing = GAP;
        for (int i = 0; i < keys.Length; i++)
        {
            int index = i;
            var tab = UIFactory.Create("Tab", bar, typeof(Image), typeof(Button), typeof(LayoutElement));
            ShopScreenUI.Share(tab);
            tab.GetComponent<Button>().onClick.AddListener(() => onChosen(index));
            _tabs[i] = tab.GetComponent<Image>();
            _labels[i] = UIFactory.Title(tab, 36);
            _labels[i].alignment = TextAlignmentOptions.Center;
            _labels[i].text      = Loc.T(keys[i]);
            UIFactory.Stretch(_labels[i].rectTransform);
            UIFactory.ShrinkToFit(_labels[i], 24);
        }
    }

    public void Select(int index)
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool active = i == index;
            UIFactory.Round(_tabs[i], active ? Theme.Sky : Theme.Tab, 36, true);
            _labels[i].color = active ? Theme.Ink : Color.white;
        }
    }
}
