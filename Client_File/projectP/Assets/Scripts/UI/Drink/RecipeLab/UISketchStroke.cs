using UnityEngine;
using UnityEngine.UI;

// 노트 스케치 한 획(SvgPathPolyline)을 진행률만큼 그리는 UI 그래픽.
// RectTransform은 노트 페이지(400×460, 좌상단 기준)와 같은 크기·피벗이어야 원본 좌표가 맞는다.
[RequireComponent(typeof(CanvasRenderer))]
public class UISketchStroke : MaskableGraphic
{
    [SerializeField] private float mThickness = 3f;

    private SvgPathPolyline mPath;
    private float mProgress;

    public void Set(SvgPathPolyline path, Color strokeColor, float progress)
    {
        mPath = path;
        color = strokeColor;
        mProgress = Mathf.Clamp01(progress);
        SetVerticesDirty();
    }

    public void SetProgress(float progress)
    {
        mProgress = Mathf.Clamp01(progress);
        SetVerticesDirty();
    }

    public void Clear()
    {
        mPath = null;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (mPath == null || mProgress <= 0f || mPath.TotalLength <= 0f)
            return;

        var rect = rectTransform.rect;
        float remain = mPath.TotalLength * mProgress;
        float half = mThickness * 0.5f;

        for (int s = 0; s < mPath.Subpaths.Count && remain > 0f; s++)
        {
            var points = mPath.Subpaths[s];
            for (int i = 1; i < points.Count && remain > 0f; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                float seg = Vector2.Distance(a, b);
                if (seg <= 0f) continue;

                if (seg > remain)
                    b = Vector2.Lerp(a, b, remain / seg);
                remain -= seg;

                var pa = ToLocal(rect, a);
                var pb = ToLocal(rect, b);
                var dir = (pb - pa).normalized;
                var normal = new Vector2(-dir.y, dir.x) * half;
                // 관절 틈이 보이지 않게 양 끝을 반 두께만큼 늘린다.
                var ext = dir * half;
                AddQuad(vh, pa - ext + normal, pa - ext - normal, pb + ext - normal, pb + ext + normal);
            }
        }
    }

    // 원본 좌표(좌상단 원점, y-아래) → 이 RectTransform 로컬 좌표.
    private static Vector2 ToLocal(Rect rect, Vector2 p)
    {
        return new Vector2(rect.xMin + p.x, rect.yMax - p.y);
    }

    private void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int start = vh.currentVertCount;
        var vert = UIVertex.simpleVert;
        vert.color = color;

        vert.position = a; vh.AddVert(vert);
        vert.position = b; vh.AddVert(vert);
        vert.position = c; vh.AddVert(vert);
        vert.position = d; vh.AddVert(vert);

        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
