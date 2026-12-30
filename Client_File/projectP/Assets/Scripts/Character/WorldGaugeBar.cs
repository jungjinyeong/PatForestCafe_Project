using UnityEngine;

// 월드 오브젝트에 붙는 진행 막대(결제·제조·굽기·재고). 테두리·바탕·채움 세 겹을 단색 스프라이트로 만든다.
public class WorldGaugeBar
{
    public static readonly Color BORDER = new Color32(0x3B, 0x24, 0x18, 0xFF);
    public static readonly Color BACK = new Color32(0x6B, 0x4A, 0x35, 0xFF);
    public static readonly Color YELLOW = new Color32(0xF4, 0xC1, 0x4B, 0xFF);
    public static readonly Color GREEN = new Color32(0x8F, 0xCE, 0x42, 0xFF);
    public static readonly Color RED = new Color32(0xE0, 0x6A, 0x4A, 0xFF);

    // 월드 아트 1픽셀(32픽셀 = 1칸).
    private const float PIXEL = 1f / 32f;
    private const int SORTING_ORDER = 30;

    private static Sprite mSolidSprite;

    private readonly GameObject mRoot;
    private readonly Transform mFillTr;
    private readonly SpriteRenderer mFillRenderer;
    private readonly Vector2 mInner;

    // size = 테두리를 포함한 크기(월드 단위). offset = 막대 가운데.
    public WorldGaugeBar(Transform parent, Vector3 offset, Vector2 size, Color fillColor)
    {
        mRoot = new GameObject("Gauge");
        mRoot.transform.SetParent(parent, false);
        mRoot.transform.localPosition = offset;
        mInner = size - Vector2.one * (PIXEL * 2f);

        CreateBox("Border", size, BORDER, 0);
        CreateBox("Back", mInner, BACK, 1);
        mFillRenderer = CreateBox("Fill", mInner, fillColor, 2);
        mFillTr = mFillRenderer.transform;

        SetRatio(0f);
        SetVisible(false);
    }

    // 왼쪽부터 픽셀 단위로 채운다.
    public void SetRatio(float ratio)
    {
        if (mFillTr == null)
            return;

        float width = Mathf.Round(mInner.x * Mathf.Clamp01(ratio) / PIXEL) * PIXEL;
        mFillTr.localScale = new Vector3(width, mInner.y, 1f);
        mFillTr.localPosition = new Vector3((width - mInner.x) * 0.5f, 0f, 0f);
    }

    public void SetColor(Color color)
    {
        if (mFillRenderer != null)
            mFillRenderer.color = color;
    }

    public void SetPosition(Vector3 localPosition)
    {
        if (mRoot != null)
            mRoot.transform.localPosition = localPosition;
    }

    public void SetVisible(bool isVisible)
    {
        if (mRoot != null && mRoot.activeSelf != isVisible)
            mRoot.SetActive(isVisible);
    }

    private SpriteRenderer CreateBox(string name, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(mRoot.transform, false);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = GetSolidSprite();
        renderer.color = color;
        renderer.sortingOrder = SORTING_ORDER + order;
        return renderer;
    }

    // 1×1 흰 그림(1칸 = 1). 크기는 localScale로 정한다.
    public static Sprite GetSolidSprite()
    {
        if (mSolidSprite != null) return mSolidSprite;

        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        mSolidSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return mSolidSprite;
    }
}
