using UnityEngine;
using UnityEngine.UI;

// 화면을 덮은 검은 막에 둥근 구멍을 낸다. 구멍 가장자리는 도트 계단으로 그린다.
[RequireComponent(typeof(CanvasRenderer))]
public class PrologueIris : MaskableGraphic
{
    // 계단 한 칸의 크기(캔버스 단위). 프롤로그 화면의 도트 하나다.
    private const float STEP = 2f;

    private Vector2 mCenter;
    private float mRadius;

    // center는 이 막의 로컬 좌표.
    public void SetHole(Vector2 center, float radius)
    {
        mCenter = center;
        mRadius = radius;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect = rectTransform.rect;
        float bottom = Mathf.Clamp(Mathf.Floor((mCenter.y - mRadius) / STEP) * STEP, rect.yMin, rect.yMax);
        float top = Mathf.Clamp(Mathf.Ceil((mCenter.y + mRadius) / STEP) * STEP, rect.yMin, rect.yMax);
        AddQuad(vh, rect.xMin, rect.yMin, rect.xMax, bottom);
        AddQuad(vh, rect.xMin, top, rect.xMax, rect.yMax);
        for (float y = bottom; y < top; y += STEP)
        {
            float dy = y + STEP * 0.5f - mCenter.y;
            float half = Mathf.Floor(Mathf.Sqrt(Mathf.Max(0f, mRadius * mRadius - dy * dy)) / STEP) * STEP;
            float yMax = Mathf.Min(y + STEP, top);
            AddQuad(vh, rect.xMin, y, Mathf.Clamp(mCenter.x - half, rect.xMin, rect.xMax), yMax);
            AddQuad(vh, Mathf.Clamp(mCenter.x + half, rect.xMin, rect.xMax), y, rect.xMax, yMax);
        }
    }

    private void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax)
    {
        if (xMax <= xMin || yMax <= yMin)
            return;
        int start = vh.currentVertCount;
        vh.AddVert(new Vector3(xMin, yMin), color, Vector2.zero);
        vh.AddVert(new Vector3(xMin, yMax), color, Vector2.zero);
        vh.AddVert(new Vector3(xMax, yMax), color, Vector2.zero);
        vh.AddVert(new Vector3(xMax, yMin), color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
