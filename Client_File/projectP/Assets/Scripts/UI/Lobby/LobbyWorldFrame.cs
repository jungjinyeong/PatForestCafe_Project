using System.Collections.Generic;
using UnityEngine;

// 층(World_*)마다 붙는 월드 공간 액자. 예전 화면 고정 액자(UI_Root_Lobby/ViewFrame/Frame)를 대신해,
// 줌·층 이동을 해도 그 층을 따라 커지고 작아진다(멀리 보면 층마다 각자 액자가 보인다).
// 크기(mSize)는 층마다 에디터에서 직접 맞춘다(= 액자 안쪽 열린 부분, 월드 단위). 처음 만들기는 Tools/Lobby/층 액자 만들기.
// 액자 그림(9-slice 스프라이트)은 가운데가 불투명이라 SpriteRenderer Sliced로는 월드를 덮으므로, 가운데를 뺀 테두리 8칸 메시를 직접 만든다.
// 테두리 바깥에는 어두운 띠(matte)를 둘러 층 그림이 액자 밖으로 삐져나온 부분을 가린다(카메라 배경색과 같은 색).
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LobbyWorldFrame : MonoBehaviour
{
    private const string MAIN_TEX = "_MainTex";

    [Tooltip("액자 테두리 9-slice 스프라이트(스프라이트 Border 값으로 테두리 두께를 정한다). 기본값 = UICommon ALL_UI_Sheet_12.")]
    [SerializeField] private Sprite mFrameSprite;
    [Tooltip("조명 영향을 받지 않는 스프라이트 머티리얼. 기본값 = URP Sprite-Unlit-Default.")]
    [SerializeField] private Material mMaterial;
    [SerializeField] private Color mColor = new Color(0.62f, 0.42f, 0.27f, 1f);

    [Tooltip("액자 안쪽(월드가 보이는 부분) 크기, 월드 단위. 테두리는 이 바깥으로 붙는다.")]
    [SerializeField] private Vector2 mSize = new Vector2(20f, 14f);
    [Tooltip("액자 스프라이트 1픽셀 = 1/이 값 월드 단위. 월드 아트(카메라 Assets PPU 32)와 같게 두면 기본 줌에서 예전 UI 액자와 같은 두께로 보인다.")]
    [SerializeField] private float mArtPixelsPerUnit = 32f;

    [Header("Matte (액자 바깥 어두운 띠)")]
    [SerializeField] private Color mMatteColor = new Color(0.24f, 0.15f, 0.09f, 1f);
    [Tooltip("테두리 바깥 띠 두께(월드 단위). 0이면 그리지 않는다. 위·아래층과 겹치지 않을 만큼만 준다.")]
    [SerializeField] private float mMatteWidth = 2f;

    [Tooltip("가구·캐릭터보다 위에 그려지도록 큰 값.")]
    [SerializeField] private int mSortingOrder = 1000;

    private Mesh mMesh;
    // 공유 머티리얼(mMaterial)을 건드리지 않도록 런타임 복사본을 쓴다(0 = 액자 스프라이트 텍스처, 1 = 흰 텍스처 단색 띠).
    // MaterialPropertyBlock을 서브메시별로 주는 방식은 띠에 흰 텍스처가 들어가지 않아(아틀라스 색이 찍힘) 쓰지 않는다.
    private Material mFrameMaterial;
    private Material mMatteMaterial;

    public Vector2 Size => mSize;

    private void OnEnable()
    {
        Rebuild();
    }

    private void OnValidate()
    {
        mSize = Vector2.Max(mSize, Vector2.zero);
        mMatteWidth = Mathf.Max(0f, mMatteWidth);
        mArtPixelsPerUnit = Mathf.Max(1f, mArtPixelsPerUnit);
#if UNITY_EDITOR
        // OnValidate 안에서 메시/머티리얼을 바꾸면 SendMessage 경고가 나므로 한 박자 늦춘다.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled)
                Rebuild();
        };
#endif
    }

    private void OnDestroy()
    {
        DestroyOwned(mMesh);
        DestroyOwned(mFrameMaterial);
        DestroyOwned(mMatteMaterial);
    }

    private static void DestroyOwned(Object obj)
    {
        if (obj == null)
            return;
        if (Application.isPlaying)
            Destroy(obj);
        else
            DestroyImmediate(obj);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(mSize.x, mSize.y, 0f));
    }

    // 에디터 도구가 처음 만들 때 크기를 정한다.
    public void SetSize(Vector2 size)
    {
        mSize = Vector2.Max(size, Vector2.zero);
        Rebuild();
    }

    private void Rebuild()
    {
        var meshFilter = GetComponent<MeshFilter>();
        var meshRenderer = GetComponent<MeshRenderer>();

        if (mMesh == null)
        {
            mMesh = new Mesh { name = "LobbyWorldFrame", hideFlags = HideFlags.DontSave };
            mMesh.MarkDynamic();
        }
        mMesh.Clear();
        meshFilter.sharedMesh = mMesh;

        if (mFrameSprite == null)
            return;

        BuildMesh();

        if (mMaterial != null)
        {
            mFrameMaterial = EnsureMaterial(mFrameMaterial, "LobbyWorldFrame_Frame", mFrameSprite.texture);
            mMatteMaterial = EnsureMaterial(mMatteMaterial, "LobbyWorldFrame_Matte", Texture2D.whiteTexture);
            meshRenderer.sharedMaterials = new[] { mFrameMaterial, mMatteMaterial };
        }
        meshRenderer.sortingOrder = mSortingOrder;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    private Material EnsureMaterial(Material current, string name, Texture texture)
    {
        if (current == null || current.shader != mMaterial.shader)
        {
            DestroyOwned(current);
            current = new Material(mMaterial) { name = name, hideFlags = HideFlags.DontSave };
        }
        current.SetTexture(MAIN_TEX, texture);
        return current;
    }

    // 안쪽 사각형(가운데 0,0 기준) 바깥으로 테두리 8칸 + 띠 4칸.
    private void BuildMesh()
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var colors = new List<Color>();
        var frameTris = new List<int>();
        var matteTris = new List<int>();

        // 스프라이트 Border(x=왼, y=아래, z=오른, w=위, 픽셀) → 월드 두께.
        Vector4 border = mFrameSprite.border;
        float left = border.x / mArtPixelsPerUnit;
        float bottom = border.y / mArtPixelsPerUnit;
        float right = border.z / mArtPixelsPerUnit;
        float top = border.w / mArtPixelsPerUnit;

        float ix0 = -mSize.x * 0.5f, ix1 = mSize.x * 0.5f;
        float iy0 = -mSize.y * 0.5f, iy1 = mSize.y * 0.5f;
        float[] xs = { ix0 - left, ix0, ix1, ix1 + right };
        float[] ys = { iy0 - bottom, iy0, iy1, iy1 + top };

        // 아틀라스 안 스프라이트 사각형의 UV 경계(테두리 안쪽 선 포함).
        Rect tr = mFrameSprite.textureRect;
        float texW = mFrameSprite.texture.width;
        float texH = mFrameSprite.texture.height;
        float[] us = { tr.xMin / texW, (tr.xMin + border.x) / texW, (tr.xMax - border.z) / texW, tr.xMax / texW };
        float[] vs = { tr.yMin / texH, (tr.yMin + border.y) / texH, (tr.yMax - border.w) / texH, tr.yMax / texH };

        for (int cy = 0; cy < 3; cy++)
        {
            for (int cx = 0; cx < 3; cx++)
            {
                if (cx == 1 && cy == 1)
                    continue; // 가운데(월드가 보이는 곳)는 비운다.
                AddQuad(verts, uvs, colors, frameTris,
                    new Rect(xs[cx], ys[cy], xs[cx + 1] - xs[cx], ys[cy + 1] - ys[cy]),
                    Rect.MinMaxRect(us[cx], vs[cy], us[cx + 1], vs[cy + 1]), mColor);
            }
        }

        if (mMatteWidth > 0f)
        {
            float m = mMatteWidth;
            float ox0 = xs[0], ox1 = xs[3], oy0 = ys[0], oy1 = ys[3];
            var uv = new Rect(0.5f, 0.5f, 0f, 0f);
            AddQuad(verts, uvs, colors, matteTris, Rect.MinMaxRect(ox0 - m, oy1, ox1 + m, oy1 + m), uv, mMatteColor); // 위
            AddQuad(verts, uvs, colors, matteTris, Rect.MinMaxRect(ox0 - m, oy0 - m, ox1 + m, oy0), uv, mMatteColor); // 아래
            AddQuad(verts, uvs, colors, matteTris, Rect.MinMaxRect(ox0 - m, oy0, ox0, oy1), uv, mMatteColor);         // 왼
            AddQuad(verts, uvs, colors, matteTris, Rect.MinMaxRect(ox1, oy0, ox1 + m, oy1), uv, mMatteColor);         // 오른
        }

        mMesh.SetVertices(verts);
        mMesh.SetUVs(0, uvs);
        mMesh.SetColors(colors);
        mMesh.subMeshCount = 2;
        mMesh.SetTriangles(frameTris, 0);
        mMesh.SetTriangles(matteTris, 1);
        mMesh.RecalculateBounds();
    }

    private static void AddQuad(List<Vector3> verts, List<Vector2> uvs,
        List<Color> colors, List<int> tris, Rect pos, Rect uv, Color color)
    {
        int start = verts.Count;
        verts.Add(new Vector3(pos.xMin, pos.yMin, 0f));
        verts.Add(new Vector3(pos.xMin, pos.yMax, 0f));
        verts.Add(new Vector3(pos.xMax, pos.yMax, 0f));
        verts.Add(new Vector3(pos.xMax, pos.yMin, 0f));
        uvs.Add(new Vector2(uv.xMin, uv.yMin));
        uvs.Add(new Vector2(uv.xMin, uv.yMax));
        uvs.Add(new Vector2(uv.xMax, uv.yMax));
        uvs.Add(new Vector2(uv.xMax, uv.yMin));
        // 메시 정점 색은 SpriteRenderer.color와 달리 색 공간 변환을 거치지 않으므로, Linear 프로젝트에서는 직접 바꿔 준다(안 하면 밝게 뜬다).
        if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            color = color.linear;
        for (int i = 0; i < 4; i++)
            colors.Add(color);
        tris.Add(start);
        tris.Add(start + 1);
        tris.Add(start + 2);
        tris.Add(start);
        tris.Add(start + 2);
        tris.Add(start + 3);
    }
}
