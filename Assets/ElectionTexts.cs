using System;
using System.Collections.Generic;
using UnityEngine;

// Тексти виборів: питання, дебати, прохання й написи екрана.
// Їх багато, тож лежать окремо від GameStrings, по файлу на мову
[Serializable]
public class ElectionTexts
{
    [Serializable] public class Question { public string text; public string[] answers; public string why; public string source; }
    [Serializable] public class Debate   { public string text; public string[] answers; public string[] reactions; }
    [Serializable] public class Request  { public string text; public string promise; }
    [Serializable] public class Line     { public string key; public string text; }

    public List<Question> questions;
    public List<Debate> debates;
    public List<Request> requests;
    public List<string> rival;
    public List<Line> lines;

    private static ElectionTexts _loaded;
    private static string _language;
    private Dictionary<string, string> _byKey;

    public static ElectionTexts Current
    {
        get
        {
            if (_loaded != null && _language == Language.Current) return _loaded;
            _language = Language.Current;
            _loaded = JsonUtility.FromJson<ElectionTexts>(Resources.Load<TextAsset>("Elections/" + _language).text);
            _loaded._byKey = new Dictionary<string, string>();
            foreach (var line in _loaded.lines) _loaded._byKey[line.key] = line.text;
            return _loaded;
        }
    }

    public static string T(string key) => Current._byKey.TryGetValue(key, out var text) ? text : key;

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static Sprite Picture(string name) => Resources.Load<Sprite>("Elections/" + name);
}
