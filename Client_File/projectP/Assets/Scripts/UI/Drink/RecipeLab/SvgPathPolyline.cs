using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// SVG path 문자열(M/L/H/V/Q/C/S/Z, 소문자 상대 좌표 포함)을 폴리라인으로 바꾼다. 곡선은 일정 개수로 분할.
// 레시피 연구소 노트 스케치(R&D paths.json)를 연필로 따라 그리는 데 쓴다. 좌표계는 원본 그대로(y-아래).
public class SvgPathPolyline
{
    private const int CURVE_SEGMENTS = 14;

    private readonly List<List<Vector2>> mSubpaths = new();
    private readonly List<float> mSubpathLengths = new();

    public IReadOnlyList<List<Vector2>> Subpaths => mSubpaths;
    public float TotalLength { get; private set; }

    public static SvgPathPolyline Parse(string d)
    {
        var result = new SvgPathPolyline();
        result.Build(d ?? string.Empty);
        return result;
    }

    // 전체 길이의 progress 지점(획 순서대로 이어서 잰 길이 기준).
    public Vector2 GetPoint(float progress)
    {
        float target = Mathf.Clamp01(progress) * TotalLength;
        for (int s = 0; s < mSubpaths.Count; s++)
        {
            var points = mSubpaths[s];
            if (target > mSubpathLengths[s] && s < mSubpaths.Count - 1)
            {
                target -= mSubpathLengths[s];
                continue;
            }

            for (int i = 1; i < points.Count; i++)
            {
                float seg = Vector2.Distance(points[i - 1], points[i]);
                if (target <= seg || i == points.Count - 1)
                    return Vector2.Lerp(points[i - 1], points[i], seg <= 0f ? 1f : Mathf.Clamp01(target / seg));
                target -= seg;
            }

            return points.Count > 0 ? points[points.Count - 1] : Vector2.zero;
        }

        return Vector2.zero;
    }

    public float GetSubpathLength(int index) => mSubpathLengths[index];

    private void Build(string d)
    {
        var tokens = Tokenize(d);
        int i = 0;
        char command = 'M';
        var current = Vector2.zero;
        var start = Vector2.zero;
        var lastControl = Vector2.zero;
        bool hasLastCubic = false;
        List<Vector2> path = null;

        float Next() => float.Parse(tokens[i++], CultureInfo.InvariantCulture);
        bool HasNumber() => i < tokens.Count && !IsCommand(tokens[i]);

        void BeginPath(Vector2 p)
        {
            path = new List<Vector2> { p };
            mSubpaths.Add(path);
        }

        void LineTo(Vector2 p)
        {
            if (path == null) BeginPath(current);
            path.Add(p);
        }

        while (i < tokens.Count)
        {
            if (IsCommand(tokens[i]))
                command = tokens[i++][0];
            else if (command == 'M') command = 'L';   // M 뒤의 추가 좌표는 L
            else if (command == 'm') command = 'l';

            bool rel = char.IsLower(command);
            var origin = rel ? current : Vector2.zero;

            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    current = origin + new Vector2(Next(), Next());
                    start = current;
                    BeginPath(current);
                    hasLastCubic = false;
                    break;

                case 'L':
                    current = origin + new Vector2(Next(), Next());
                    LineTo(current);
                    hasLastCubic = false;
                    break;

                case 'H':
                    current = new Vector2((rel ? current.x : 0f) + Next(), current.y);
                    LineTo(current);
                    hasLastCubic = false;
                    break;

                case 'V':
                    current = new Vector2(current.x, (rel ? current.y : 0f) + Next());
                    LineTo(current);
                    hasLastCubic = false;
                    break;

                case 'Q':
                {
                    var c = origin + new Vector2(Next(), Next());
                    var e = origin + new Vector2(Next(), Next());
                    var s = current;
                    for (int k = 1; k <= CURVE_SEGMENTS; k++)
                    {
                        float t = (float)k / CURVE_SEGMENTS;
                        LineTo((1 - t) * (1 - t) * s + 2 * (1 - t) * t * c + t * t * e);
                    }
                    current = e;
                    hasLastCubic = false;
                    break;
                }

                case 'C':
                case 'S':
                {
                    bool smooth = char.ToUpperInvariant(command) == 'S';
                    var c1 = smooth ? (hasLastCubic ? 2 * current - lastControl : current) : origin + new Vector2(Next(), Next());
                    var c2 = origin + new Vector2(Next(), Next());
                    var e = origin + new Vector2(Next(), Next());
                    var s = current;
                    for (int k = 1; k <= CURVE_SEGMENTS; k++)
                    {
                        float t = (float)k / CURVE_SEGMENTS;
                        float mt = 1 - t;
                        LineTo(mt * mt * mt * s + 3 * mt * mt * t * c1 + 3 * mt * t * t * c2 + t * t * t * e);
                    }
                    lastControl = c2;
                    hasLastCubic = true;
                    current = e;
                    break;
                }

                case 'Z':
                    LineTo(start);
                    current = start;
                    hasLastCubic = false;
                    path = null;
                    break;

                default:
                    // 지원하지 않는 명령은 남은 숫자를 건너뛴다.
                    while (HasNumber()) i++;
                    break;
            }
        }

        TotalLength = 0f;
        foreach (var points in mSubpaths)
        {
            float length = 0f;
            for (int k = 1; k < points.Count; k++) length += Vector2.Distance(points[k - 1], points[k]);
            mSubpathLengths.Add(length);
            TotalLength += length;
        }
    }

    private static bool IsCommand(string token) => token.Length == 1 && char.IsLetter(token[0]);

    private static List<string> Tokenize(string d)
    {
        var tokens = new List<string>();
        int i = 0;
        while (i < d.Length)
        {
            char c = d[i];
            if (char.IsLetter(c) && c != 'e' && c != 'E')
            {
                tokens.Add(c.ToString());
                i++;
            }
            else if (char.IsDigit(c) || c == '-' || c == '.' || c == '+')
            {
                int begin = i++;
                bool hasDot = c == '.';
                while (i < d.Length)
                {
                    char n = d[i];
                    if (char.IsDigit(n)) { i++; continue; }
                    if (n == '.' && !hasDot) { hasDot = true; i++; continue; }
                    if ((n == 'e' || n == 'E')) { i++; if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++; continue; }
                    break;
                }
                tokens.Add(d.Substring(begin, i - begin));
            }
            else
            {
                i++;
            }
        }
        return tokens;
    }
}
