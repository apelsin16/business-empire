using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Інфляція та ставка за кварталами на одній шкалі відсотків: суцільна лінія минула, пунктир прогноз
public class BankChart : MaskableGraphic
{
    public static readonly Color Prices = Theme.Alert;
    public static readonly Color Rate   = Theme.Accent;

    private const float LEFT = 62f, RIGHT = 14f, TOP = 14f, BOTTOM = 44f; // місце для підписів
    private const float LINE = 5f, DASH = 14f, GAP = 10f, DOT = 11f;
    private const int   GRID = 10; // лінія сітки кожні 10%

    private static readonly Color Goal = Theme.Hex("#CFEBD9");
    private static readonly Color Fan  = new Color(0.79f, 0.13f, 0.18f, 0.14f);
    private static readonly float[] Spread = { 0, 0.6f, 1.1f, 1.6f, 2 }; // що далі, то менш певний прогноз

    private readonly List<Economy> _history  = new List<Economy>();
    private readonly List<Economy> _forecast = new List<Economy>();
    private readonly List<TMP_Text> _labels  = new List<TMP_Text>();
    private int _turns;
    private float _top, _bottom;
    private Rect _plot;

    public static BankChart Create(Transform parent, float height)
    {
        var rect  = UIFactory.Create("Chart", parent, typeof(BankChart), typeof(LayoutElement));
        rect.GetComponent<LayoutElement>().minHeight = height;
        var chart = rect.GetComponent<BankChart>();
        chart.raycastTarget = false;
        return chart;
    }

    public void Show(List<Economy> history, List<Economy> forecast, int turns)
    {
        _turns = turns;
        _history.Clear();
        _history.AddRange(history);
        _forecast.Clear();
        _forecast.AddRange(forecast);
        Layout();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        if (_turns > 0) Layout();
    }

    void Layout()
    {
        var area = rectTransform.rect;
        _plot = new Rect(area.xMin + LEFT, area.yMin + BOTTOM, area.width - LEFT - RIGHT, area.height - TOP - BOTTOM);
        _top    = 20;
        _bottom = 0;
        foreach (var list in new[] { _history, _forecast })
            foreach (var economy in list)
            {
                _top    = Mathf.Max(_top, (float)Math.Max(economy.prices, economy.rate) + 2);
                _bottom = Mathf.Min(_bottom, (float)economy.prices - 1);
            }

        int used = 0;
        for (int percent = 0; percent <= _top; percent += GRID)
            Label(used++, percent.ToString(), new Vector2(_plot.xMin - 12, Y(percent)), 1);
        for (int turn = 0; turn <= _turns; turn += 4)
            Label(used++, turn == 0 ? BankTexts.T("start") : BankTexts.T("year", turn / 4),
                new Vector2(X(turn), _plot.yMin - 22), turn == 0 ? 0 : turn == _turns ? 1 : 0.5f);
        Label(used++, BankTexts.T("goal"), new Vector2(_plot.xMin + 10, Y(NationalBank.TARGET)), 0);
        for (int i = used; i < _labels.Count; i++) _labels[i].gameObject.SetActive(false);
        SetVerticesDirty();
    }

    void Label(int index, string text, Vector2 place, float pivot)
    {
        if (index == _labels.Count)
        {
            var created = UIFactory.Text(transform, 24);
            created.color = Theme.Muted;
            created.textWrappingMode = TextWrappingModes.NoWrap;
            _labels.Add(created);
        }
        var label = _labels[index];
        label.gameObject.SetActive(true);
        label.text = text;
        label.alignment = pivot == 0 ? TextAlignmentOptions.MidlineLeft
            : pivot == 1 ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Midline;
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rectTransform.pivot; // place відлічують від точки опори графіка
        rect.pivot     = new Vector2(pivot, 0.5f);
        rect.sizeDelta = new Vector2(170, 32);
        rect.anchoredPosition = place;
    }

    float X(float turn) => _plot.xMin + _plot.width * turn / _turns;
    float Y(double percent) => _plot.yMin + _plot.height * ((float)percent - _bottom) / (_top - _bottom);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_turns == 0 || _history.Count == 0) return;

        Quad(mesh, new Vector2(_plot.xMin, Y(NationalBank.LOW)), new Vector2(_plot.xMin, Y(NationalBank.HIGH)),
            new Vector2(_plot.xMax, Y(NationalBank.HIGH)), new Vector2(_plot.xMax, Y(NationalBank.LOW)), Goal);
        for (int percent = 0; percent <= _top; percent += GRID)
            Segment(mesh, new Vector2(_plot.xMin, Y(percent)), new Vector2(_plot.xMax, Y(percent)), 2, Theme.Track);

        int now = _history.Count - 1;
        var ahead = new List<Economy> { _history[now] };
        ahead.AddRange(_forecast);
        for (int i = 1; i < ahead.Count; i++)
        {
            float was = Spread[i - 1], will = Spread[i];
            Quad(mesh, new Vector2(X(now + i - 1), Y(ahead[i - 1].prices - was)), new Vector2(X(now + i - 1), Y(ahead[i - 1].prices + was)),
                new Vector2(X(now + i), Y(ahead[i].prices + will)), new Vector2(X(now + i), Y(ahead[i].prices - will)), Fan);
        }

        // Ставка тримається цілий квартал, тому сходинками
        Path(mesh, Steps(_history, 0), false, Rate);
        if (ahead.Count > 1) Path(mesh, Steps(ahead, now), true, Rate);
        Path(mesh, Points(_history, 0), false, Prices);
        Path(mesh, Points(ahead, now), true, Prices);
        Dot(mesh, new Vector2(X(now), Y(_history[now].prices)), DOT + 4, Color.white);
        Dot(mesh, new Vector2(X(now), Y(_history[now].prices)), DOT, Prices);
    }

    List<Vector2> Points(List<Economy> list, int first)
    {
        var points = new List<Vector2>();
        for (int i = 0; i < list.Count; i++) points.Add(new Vector2(X(first + i), Y(list[i].prices)));
        return points;
    }

    List<Vector2> Steps(List<Economy> list, int first)
    {
        var points = new List<Vector2>();
        if (first > 0) points.Add(new Vector2(X(first), Y(list[0].rate))); // сходинка від попередньої ставки
        for (int i = 1; i < list.Count; i++)
        {
            points.Add(new Vector2(X(first + i - 1), Y(list[i].rate)));
            points.Add(new Vector2(X(first + i), Y(list[i].rate)));
        }
        return points;
    }

    static void Path(VertexHelper mesh, List<Vector2> points, bool dashed, Color color)
    {
        float walked = 0;
        for (int i = 1; i < points.Count; i++)
        {
            Vector2 from = points[i - 1], to = points[i];
            float length = Vector2.Distance(from, to);
            if (length < 0.01f) continue;
            if (!dashed)
            {
                Segment(mesh, from, to, LINE, color);
                Dot(mesh, to, LINE / 2, color); // круглий стик
                continue;
            }
            // Штрихи йдуть через злами без збою
            for (float at = 0; at < length;)
            {
                float phase = Mathf.Repeat(walked + at, DASH + GAP);
                float left  = phase < DASH ? DASH - phase : DASH + GAP - phase;
                float end   = Mathf.Min(length, at + Mathf.Max(left, 0.5f));
                if (phase < DASH)
                    Segment(mesh, Vector2.Lerp(from, to, at / length), Vector2.Lerp(from, to, end / length), LINE, color);
                at = end;
            }
            walked += length;
        }
    }

    static void Segment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
    {
        var way  = (to - from).normalized;
        var side = new Vector2(-way.y, way.x) * (width / 2);
        Quad(mesh, from - side, from + side, to + side, to - side, color);
    }

    static void Dot(VertexHelper mesh, Vector2 center, float radius, Color color)
    {
        const int SIDES = 16;
        int first = mesh.currentVertCount;
        mesh.AddVert(center, color, Vector4.zero);
        for (int i = 0; i < SIDES; i++)
        {
            float angle = Mathf.PI * 2 * i / SIDES;
            mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector4.zero);
            mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % SIDES);
        }
    }

    static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector4.zero);
        mesh.AddVert(b, color, Vector4.zero);
        mesh.AddVert(c, color, Vector4.zero);
        mesh.AddVert(d, color, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
