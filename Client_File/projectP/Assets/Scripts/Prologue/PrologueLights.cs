using UnityEngine;

// 밤거리의 빛 웅덩이 목록. 매 프레임 비우고 다시 채워 PrologueLight.shader에 넘긴다.
public class PrologueLights
{
    // PrologueLight.shader의 MAX_LIGHTS와 같다.
    private const int MAX_COUNT = 32;
    private static readonly int LIGHTS_ID = Shader.PropertyToID("_PrologueLights");
    private static readonly int COUNT_ID = Shader.PropertyToID("_PrologueLightCount");

    private readonly Vector4[] mLights = new Vector4[MAX_COUNT];
    private int mCount;

    public void Clear() => mCount = 0;

    // 반지름은 칸, 세기는 0~1.
    public void Add(Vector2 center, float radius, float strength)
    {
        if (strength <= 0f || mCount >= MAX_COUNT)
            return;
        mLights[mCount++] = new Vector4(center.x, center.y, radius, Mathf.Clamp01(strength));
    }

    public void Apply()
    {
        Shader.SetGlobalVectorArray(LIGHTS_ID, mLights);
        Shader.SetGlobalInt(COUNT_ID, mCount);
    }
}
