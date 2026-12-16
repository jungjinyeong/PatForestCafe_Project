using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 레시피 연구소 컵(94×94 픽셀 격자). 웹 시안 CafeG.html의 paintDrink를 그대로 옮긴 CPU 페인터.
// - 빈 잔(glass + frame) 위에 컵 내부를 열 단위로 칠한다: 투입 순서대로 아래부터 층, 수면 하이라이트, 가장자리 음영, 측면 반사광.
// - ICE는 얼음 4개(낙하 연출 포함), 휘핑크림은 선택했을 때만 크림을 얹는다. 투입 중에는 재료색 줄기와 방울, 수면 물결.
// 좌표는 웹과 같은 y-아래 방향 버퍼로 계산하고 텍스처에 올릴 때 뒤집는다.
public class UIRecipeCupPainter : MonoBehaviour
{
    private const int SIZE = 94;
    private const int CX = 46;
    private const int ICE_COUNT = 4;

    // 얼음 낙하: 128ms 간격, 345ms 가속 낙하 후 185ms 바운스. 낙하가 끝난(정지) 얼음은 t=600으로 그린다.
    public const float ICE_INTERVAL_MS = 128f;
    public const float ICE_FALL_MS = 345f;
    public const float ICE_TOTAL_MS = 945f;
    private const float ICE_BOUNCE_MS = 185f;
    private const float ICE_REST_MS = 600f;

    // 크림 그림(rlab_cup_cream)에서 맨 아래 크림 층 중심 좌표(y-아래).
    private const int CREAM_ORIGIN_X = 24;
    private const int CREAM_ORIGIN_Y = 23;

    private static readonly Vector2Int[] ICE_OFFSETS = { new(-7, 13), new(7, 10), new(-8, -1), new(6, -3) };

    [SerializeField] private RawImage mImage;
    [Header("Cup (Read/Write 텍스처)")]
    [SerializeField] private Texture2D mHotFrame;
    [SerializeField] private Texture2D mHotGlass;
    [SerializeField] private Texture2D mIceFrame;
    [SerializeField] private Texture2D mIceGlass;
    [SerializeField] private Texture2D mCream;

    private Color32[] mHotEmpty;
    private Color32[] mIceEmpty;
    private Color32[] mCreamPixels;
    private int mCreamWidth;
    private int mCreamHeight;

    private readonly Color32[] mBuffer = new Color32[SIZE * SIZE];
    private readonly Color32[] mUpload = new Color32[SIZE * SIZE];
    private readonly List<int> mLayers = new();
    private readonly Dictionary<long, Color32> mShadeCache = new();

    private Texture2D mTexture;
    private bool mIsReady;

    private void OnDestroy()
    {
        if (mTexture != null) Destroy(mTexture);
    }

    // 현재 상태를 메인 컵에 그린다. pour = 마지막 재료 투입 진행률(0→1), iceMs = 얼음 낙하 경과(ms, 음수 = 정지 상태).
    public void Draw(bool hot, IReadOnlyList<int> selected, float pour = 1f, float iceMs = -1f)
    {
        EnsureReady();
        if (mTexture == null)
        {
            mTexture = CreateTexture("RecipeLabCup");
            mImage.texture = mTexture;
        }

        Paint(hot, selected, false, pour, iceMs);
        Upload(mTexture);
    }

    // 완성 음료(수위 가득) 그림을 target에 그린다. 결과 화면·노트에서 튀어나오는 음료에 쓴다.
    public Texture2D RenderFinal(bool hot, IReadOnlyList<int> selected, Texture2D target)
    {
        EnsureReady();
        if (target == null)
            target = CreateTexture("RecipeLabFinalDrink");

        Paint(hot, selected, true, 1f, -1f);
        Upload(target);
        return target;
    }

    private void EnsureReady()
    {
        if (mIsReady) return;
        mIsReady = true;

        mHotEmpty = BuildEmptyCup(mHotGlass, mHotFrame);
        mIceEmpty = BuildEmptyCup(mIceGlass, mIceFrame);

        if (mCream != null)
        {
            mCreamWidth = mCream.width;
            mCreamHeight = mCream.height;
            mCreamPixels = FlipToTopDown(mCream.GetPixels32(), mCreamWidth, mCreamHeight);
        }
    }

    private static Texture2D CreateTexture(string name)
    {
        return new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
    }

    // glass(빈 잔 내부) 위에 frame(손잡이·받침·외곽)을 합쳐 빈 잔을 만든다.
    private static Color32[] BuildEmptyCup(Texture2D glass, Texture2D frame)
    {
        var result = new Color32[SIZE * SIZE];
        if (glass != null) Composite(result, FlipToTopDown(glass.GetPixels32(), glass.width, glass.height), glass.width, glass.height);
        if (frame != null) Composite(result, FlipToTopDown(frame.GetPixels32(), frame.width, frame.height), frame.width, frame.height);
        return result;
    }

    private static void Composite(Color32[] dst, Color32[] src, int width, int height)
    {
        for (int y = 0; y < Mathf.Min(height, SIZE); y++)
        for (int x = 0; x < Mathf.Min(width, SIZE); x++)
            dst[y * SIZE + x] = Blend(dst[y * SIZE + x], src[y * width + x]);
    }

    private static Color32[] FlipToTopDown(Color32[] bottomUp, int width, int height)
    {
        var result = new Color32[bottomUp.Length];
        for (int y = 0; y < height; y++)
            System.Array.Copy(bottomUp, (height - 1 - y) * width, result, y * width, width);
        return result;
    }

    private void Upload(Texture2D target)
    {
        for (int y = 0; y < SIZE; y++)
            System.Array.Copy(mBuffer, y * SIZE, mUpload, (SIZE - 1 - y) * SIZE, SIZE);

        target.SetPixels32(mUpload);
        target.Apply(false);
    }

    #region paintDrink

    private void Paint(bool hot, IReadOnlyList<int> selected, bool final, float p, float iceMs)
    {
        int baseY = hot ? 60 : 76;
        int rim = hot ? 31 : 21;

        var empty = hot ? mHotEmpty : mIceEmpty;
        if (empty != null) System.Array.Copy(empty, mBuffer, mBuffer.Length);
        else System.Array.Clear(mBuffer, 0, mBuffer.Length);

        int count = selected?.Count ?? 0;
        int last = count > 0 ? selected[count - 1] : 0;
        bool lastIsCream = last == RecipeLabModel.WHIPPED_CREAM_TID;

        mLayers.Clear();
        bool hasCream = false;
        for (int i = 0; i < count; i++)
        {
            if (selected[i] == RecipeLabModel.WHIPPED_CREAM_TID) hasCream = true;
            else mLayers.Add(selected[i]);
        }

        int n = mLayers.Count;
        float qty = n - (n > 0 && !lastIsCream ? 1f - p : 0f);
        float fill = final && n > 0 ? 1f : Mathf.Min(1f, qty * 0.4f - Mathf.Max(0f, qty - 2f) * 0.37f);
        int level = baseY - R((baseY - rim) * fill);

        int rimWidth = Width(hot, rim);
        for (int x = -25; x <= 25; x++)
        {
            if (Mathf.Abs(x) > rimWidth) continue;

            int back = rim - Edge(x, rimWidth, hot ? 11 : 10);
            int front = rim + Edge(x, rimWidth, hot ? 12 : 9);
            int bottom = baseY + Edge(x, Width(hot, baseY), hot ? 9 : 7);
            int levelWidth = Width(hot, level);
            int levelEdge = Edge(x, levelWidth, hot ? 10 : 7);
            int sway = R((1f - p) * 2f * Mathf.Sin(x * 0.24f + p * 10f));
            int surface = level + levelEdge + sway;

            for (int y = back; y <= bottom; y++)
            {
                int w = Width(hot, y);
                if (Mathf.Abs(x) > w) continue;

                float u = (float)x / w;
                bool side = y > front;
                bool filled = qty > 0f && y >= level - levelEdge + sway && Mathf.Abs(x) <= levelWidth;

                if (!filled)
                {
                    if (side) Set(CX + x, y, default);
                    Plot(CX + x, y, side ? (hot ? Hex(0xffe7bd72) : Hex(0xd7f6fe52)) : (hot ? Hex(0xbc9574ff) : Hex(0xa5bcc1ff)));
                    if (!side) Plot(CX + x, y, y < back + 3 ? Hex(0x5b332751) : Hex(0xfff1c75a));
                }
                else
                {
                    float depth = Mathf.Max(0f, (float)(y - surface) / Mathf.Max(1, bottom - surface + 1));
                    int index = Mathf.Min(n - 1, Mathf.FloorToInt((1f - depth) * qty + 0.052f * Mathf.Sin(x * 0.34f + y * 0.27f)));
                    int id = mLayers[Mathf.Max(0, index)];

                    int tone = y <= surface ? -17 : R(-23f * u + 6f * Mathf.Sin(y * 0.38f + x * 0.15f) - depth * 11f);
                    if (y == surface) tone = 27;
                    if (Mathf.Abs(u) > 0.89f) tone -= 20;

                    Plot(CX + x, y, Shade(id, tone));
                    if (side) Plot(CX + x, y, hot ? Hex(0xffeddb2b) : Hex(0xfffbe70f));
                }

                if (y == front || y == back) Plot(CX + x, y, Hex(0xfff8dccc));
                if (side && (x == -w + 3 || x == -w + 4 || x == w - 2 || (x == 6 && y < front + 8))) Plot(CX + x, y, Hex(0xfffdf59c));
                if (y == bottom) Plot(CX + x, y, Hex(0x622f246e));
            }
        }

        if (!hot) PaintIce(level, iceMs);
        if (hasCream) PaintCream(Mathf.Max(23, level), lastIsCream ? p : 1f);

        if (p < 1f && last != 0 && !lastIsCream)
        {
            var color = RecipeLabPalette.Get(last);
            FillRect(CX - 3, 0, 6, level, color);
            FillRect(CX - 2, 0, 1, level, Hex(0xffffff88));
            for (int j = 0; j < 6; j++)
                FillRect(CX + (j % 2 == 1 ? 1 : -1) * (4 + j * 2), R(level - Mod(p * 19f + j * 5f, 9f)), 2, 2, color);
        }

        if (hot && n > 0 && p >= 1f)
        {
            for (int j = 0; j < 3; j++)
            for (int y = 0; y < 13; y++)
                FillRect(R(34 + 12 * j + 2f * Mathf.Sin(y * 0.47f + j)), 16 - y, 2, 1, Hex(0xfffbe4b3));
        }
    }

    private void PaintIce(int level, float iceMs)
    {
        for (int i = 0; i < ICE_COUNT; i++)
        {
            float t = iceMs < 0f ? ICE_REST_MS : iceMs - i * ICE_INTERVAL_MS;
            if (t < 0f) continue;

            var offset = ICE_OFFSETS[i];
            float end = Mathf.Min(60, level + 3) + offset.y;
            float cy = t < ICE_FALL_MS
                ? -8f + (end + 8f) * Mathf.Pow(t / ICE_FALL_MS, 2f)
                : end - 3f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, (t - ICE_FALL_MS) / ICE_BOUNCE_MS));

            float tilt = i % 2 == 1 ? 0.3f : -0.25f;
            for (int x = -8; x <= 8; x++)
            for (int y = -8; y <= 8; y++)
            {
                float u = x + y * tilt;
                float v = y - x * tilt;
                float m = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                if (m > 6f || Mathf.Abs(u) + Mathf.Abs(v) > 10f) continue;

                var color = m > 5f ? Hex(0xfffbeaeb) : (u < -3f || v < -3f) ? Hex(0xe1fbffce) : v > 3f ? Hex(0x53788c8a) : Hex(0xbbdfefa3);
                Plot(CX + offset.x + x, R(cy + y), color);
            }
        }
    }

    // 크림 그림을 (CX, y) 기준으로 scale만큼 키워 얹는다(휘핑을 마지막에 넣을 때 0→1로 부풀어 오른다).
    private void PaintCream(int y, float scale)
    {
        if (mCreamPixels == null || scale <= 0.01f) return;

        int left = Mathf.FloorToInt(-CREAM_ORIGIN_X * scale);
        int right = Mathf.CeilToInt((mCreamWidth - CREAM_ORIGIN_X) * scale);
        int top = Mathf.FloorToInt(-CREAM_ORIGIN_Y * scale);
        int bottom = Mathf.CeilToInt((mCreamHeight - CREAM_ORIGIN_Y) * scale);

        for (int dy = top; dy < bottom; dy++)
        for (int dx = left; dx < right; dx++)
        {
            int sx = CREAM_ORIGIN_X + Mathf.FloorToInt(dx / scale);
            int sy = CREAM_ORIGIN_Y + Mathf.FloorToInt(dy / scale);
            if (sx < 0 || sy < 0 || sx >= mCreamWidth || sy >= mCreamHeight) continue;

            Plot(CX + dx, y + dy, mCreamPixels[sy * mCreamWidth + sx]);
        }
    }

    private int Width(bool hot, int y)
    {
        return hot
            ? R(23f - 4f * Mathf.Max(0f, (y - 31) / 29f))
            : R(25f - 10f * Mathf.Pow(Mathf.Max(0f, (y - 21) / 55f), 0.7f));
    }

    private static int Edge(int x, int w, int h)
    {
        return w <= 0 ? 0 : R(h * Mathf.Sqrt(Mathf.Max(0f, 1f - (float)(x * x) / (w * w))));
    }

    // 재료색을 k(%)만큼 어둡게(음수) / 밝게(양수).
    private Color32 Shade(int ingredientTid, int k)
    {
        long key = ((long)ingredientTid << 16) ^ (k & 0xFFFF);
        if (mShadeCache.TryGetValue(key, out var cached))
            return cached;

        var c = RecipeLabPalette.Get(ingredientTid);
        byte F(byte a) => (byte)Mathf.Clamp(R(k < 0 ? a * (1f + k / 100f) : a + (255 - a) * k / 100f), 0, 255);
        var result = new Color32(F(c.r), F(c.g), F(c.b), 255);
        mShadeCache[key] = result;
        return result;
    }

    #endregion

    #region Pixel

    // JS Math.round와 같은 반올림(.5는 위로).
    private static int R(float v) => Mathf.FloorToInt(v + 0.5f);

    private static float Mod(float a, float b) => a - b * Mathf.Floor(a / b);

    private static Color32 Hex(uint rgba) => new((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

    private void FillRect(int x, int y, int w, int h, Color32 color)
    {
        for (int yy = y; yy < y + h; yy++)
        for (int xx = x; xx < x + w; xx++)
            Plot(xx, yy, color);
    }

    private void Set(int x, int y, Color32 color)
    {
        if (x < 0 || y < 0 || x >= SIZE || y >= SIZE) return;
        mBuffer[y * SIZE + x] = color;
    }

    private void Plot(int x, int y, Color32 color)
    {
        if (x < 0 || y < 0 || x >= SIZE || y >= SIZE) return;
        mBuffer[y * SIZE + x] = Blend(mBuffer[y * SIZE + x], color);
    }

    // 캔버스 source-over 합성(비-프리멀티플라이드).
    private static Color32 Blend(Color32 dst, Color32 src)
    {
        if (src.a == 255) return src;
        if (src.a == 0) return dst;

        float sa = src.a / 255f;
        float da = dst.a / 255f;
        float outA = sa + da * (1f - sa);
        if (outA <= 0f) return default;

        byte Ch(byte s, byte d) => (byte)Mathf.Clamp(R((s * sa + d * da * (1f - sa)) / outA), 0, 255);
        return new Color32(Ch(src.r, dst.r), Ch(src.g, dst.g), Ch(src.b, dst.b), (byte)R(outA * 255f));
    }

    #endregion
}
