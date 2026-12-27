using UnityEngine;

// 가만히 있는 월드 그림의 작은 움직임. 도트 그림이라 한 칸(1/32)씩, 정해 둔 각도로만 끊어서 움직인다.
// 영업 시계가 멈춰도 계속 움직이도록 실제 시간을 쓴다. phase는 여럿이 똑같이 움직이지 않게 하는 시간 차이(초).
public static class WorldMotion
{
    public const float DOT = 1f / 32f;

    private const float BREATHE_SECONDS = 1.2f;
    private const float FLOAT_SECONDS = 2f;
    private const float HOP_SECONDS = 0.8f;
    private const float HOP_STEP_SECONDS = 0.06f;
    private const int HOP_DOTS = 4;
    private const float SWAY_SECONDS = 3.2f;
    private static readonly float[] SWAY_ANGLES = { -2f, 0f, 2f, 2f, 0f, -2f };

    // 동물이 숨 쉬는 높이.
    public static float Breathe(float phase) => GetRatio(BREATHE_SECONDS, phase) < 0.5f ? 0f : DOT;

    // 말풍선이 떠 있는 높이.
    public static float Float() => GetRatio(FLOAT_SECONDS, 0f) < 0.5f ? 0f : DOT;

    // 받을 것이 있을 때 4칸 뛰었다 내려오고 잠깐 쉰다.
    public static float Hop()
    {
        int step = (int)(GetRatio(HOP_SECONDS, 0f) * HOP_SECONDS / HOP_STEP_SECONDS);
        return Mathf.Max(0, HOP_DOTS - Mathf.Abs(step - HOP_DOTS)) * DOT;
    }

    // 작물이 바람에 좌우로 흔들리는 각도.
    public static float Sway(float phase) => SWAY_ANGLES[(int)(GetRatio(SWAY_SECONDS, phase) * SWAY_ANGLES.Length)];

    private static float GetRatio(float seconds, float phase) => Mathf.Repeat(Time.unscaledTime + phase, seconds) / seconds;
}
