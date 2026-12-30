using System;
using UnityEngine;

// Картка з вибором мови: у налаштуваннях і на початку гри
public static class LanguageUI
{
    public static RectTransform Create(Transform list, Action onChanged)
    {
        var card = UIFactory.Card(list);
        UIFactory.Title(card, 41).text = Loc.T("language_title");

        var line = UIFactory.Line(card);
        foreach (var (code, name) in Language.All)
        {
            bool current = code == Language.Current;
            var button = UIFactory.Button(line, () =>
            {
                if (current) return;
                Language.Choose(code);
                onChanged();
            });
            UIFactory.SetLabel(button, name);
            button.SetStyle(current ? Theme.Spend : Theme.Quiet);
        }
        return card;
    }
}
