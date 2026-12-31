using System;
using System.Collections.Generic;
using UnityEngine;

// Тексти сесії ради: проєкти, події, факти з законів і написи екрана, по файлу на мову
[Serializable]
public class CouncilTexts
{
    [Serializable] public class Result    { public string title; public string text; }
    [Serializable] public class Project   { public string name; public string text; public Result[] results; } // results: по одному на частку з Council.Shares
    [Serializable] public class Happening { public string forecast; public string title; public string text; public string missTitle; public string missText; }
    [Serializable] public class Fact      { public string key; public string text; public string source; }
    [Serializable] public class Line      { public string key; public string text; }

    public List<Project> projects;
    public List<Happening> events;
    public List<Fact> facts;
    public List<Line> lines;

    private static CouncilTexts _loaded;
    private static string _language;
    private Dictionary<string, string> _byKey;

    public static CouncilTexts Current
    {
        get
        {
            if (_loaded != null && _language == Language.Current) return _loaded;
            _language = Language.Current;
            _loaded = JsonUtility.FromJson<CouncilTexts>(Resources.Load<TextAsset>("Council/" + _language).text);
            _loaded._byKey = new Dictionary<string, string>();
            foreach (var line in _loaded.lines) _loaded._byKey[line.key] = line.text;
            return _loaded;
        }
    }

    public static string T(string key) => Current._byKey.TryGetValue(key, out var text) ? text : key;

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static Sprite Picture(string name) => Resources.Load<Sprite>("Council/" + name);
}
