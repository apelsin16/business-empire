using System;
using System.Collections.Generic;
using UnityEngine;

// Тексти Нацбанку: новини з поясненнями й написи екрана, по файлу на мову
[Serializable]
public class BankTexts
{
    // who: хто приніс новину; порожньо, коли це просто оголошення
    [Serializable] public class Card { public string picture; public string who; public string title; public string text; public string fact; public string source; }
    [Serializable] public class Line { public string key; public string text; }

    public List<Card> cards;
    public List<Line> lines;

    private static BankTexts _loaded;
    private static string _language;
    private Dictionary<string, string> _byKey;

    public static BankTexts Current
    {
        get
        {
            if (_loaded != null && _language == Language.Current) return _loaded;
            _language = Language.Current;
            _loaded = JsonUtility.FromJson<BankTexts>(Resources.Load<TextAsset>("Bank/" + _language).text);
            _loaded._byKey = new Dictionary<string, string>();
            foreach (var line in _loaded.lines) _loaded._byKey[line.key] = line.text;
            return _loaded;
        }
    }

    public static string T(string key) => Current._byKey.TryGetValue(key, out var text) ? text : key;

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static Sprite Picture(string name) => Resources.Load<Sprite>("Bank/" + name);
}
