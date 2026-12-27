using UnityEngine;

// 코드에서 상태에 따라 바꾸는 글자색. 프리팹에서 고정된 색은 프리팹에 둔다.
public static class UIColors
{
    public static readonly Color TEXT = new Color32(0x3B, 0x24, 0x18, 0xFF);
    public static readonly Color MUTED = new Color32(0x9A, 0x73, 0x50, 0xFF);
    // 멈춤·부족처럼 해결할 일.
    public static readonly Color WARN = new Color32(0xB4, 0x37, 0x2A, 0xFF);
    public static readonly Color GOOD = new Color32(0x4C, 0x7A, 0x2E, 0xFF);
    // 가득 참·골드 부족처럼 눈여겨볼 숫자.
    public static readonly Color ORANGE = new Color32(0xD0, 0x6A, 0x1E, 0xFF);
    // 어두운 바탕(상단 바, 칸 구석의 수) 위의 주황.
    public static readonly Color ORANGE_LIGHT = new Color32(0xFF, 0xA8, 0x4A, 0xFF);
    public static readonly Color WHITE = new Color32(0xFF, 0xF8, 0xE8, 0xFF);
}
