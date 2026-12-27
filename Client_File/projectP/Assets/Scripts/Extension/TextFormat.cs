using System.Collections.Generic;
using UnityEngine;

// 화면에 보이는 숫자 모양을 한곳에서 맞춘다.
public static class TextFormat
{
    private static readonly Dictionary<int, string> sGains = new Dictionary<int, string>();

    // "12,500 G"
    public static string Gold(long gold) => $"{gold:N0} G";

    // "+2". 말풍선이 매 프레임 부르므로 만든 글자를 다시 쓴다.
    public static string Gain(int count)
    {
        if (!sGains.TryGetValue(count, out string text))
            sGains[count] = text = "+" + count;
        return text;
    }

    // "1:05" (분:초, 올림)
    public static string Seconds(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{total / 60}:{total % 60:00}";
    }

    // 게임 시각 "09:30". 10분 단위로 내림해 숫자가 정신없이 바뀌지 않게 한다.
    public static string Clock(float hour)
    {
        int minutes = Mathf.FloorToInt(hour * 60f + 0.01f) / 10 * 10;
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }
}
