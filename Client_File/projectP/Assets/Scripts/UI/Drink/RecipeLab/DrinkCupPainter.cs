using System.Collections.Generic;
using UnityEngine;

// 음료 컵 페인터(CPU, MonoBehaviour 아님). 컵 뒤 그림과 앞 유리 사이에 내용물을 그려 한 장으로 만든다.
// - 액체: 담은 순서대로 아래부터 층을 쌓는다. 컵 안쪽 모양은 컵 뒤 그림의 불투명한 자리에서 읽는다.
// - 재료 조각은 바닥에 가라앉고, ICE는 얼음 4개가 뜬다. 생크림은 맨 위에 얹고 ICE 컵이면 뚜껑을 씌운다.
// 좌표는 y-아래 방향 버퍼로 계산하고 텍스처에 올릴 때 뒤집는다. 길이는 큰 컵 기준이고 작은 컵은 mScale(0.5)을 곱한다.
// 연구 화면(UIRecipeCupPainter), 그림일기(UIRecipeDiary), 아이콘 없는 음료 그림(DrinkPortrait)이 같이 쓴다.
public class DrinkCupPainter
{
    // 얼음 낙하: 128ms 간격, 345ms 가속 낙하 후 185ms 바운스.
    public const float ICE_INTERVAL_MS = 128f;
    public const float ICE_FALL_MS = 345f;
    public const float ICE_TOTAL_MS = 945f;
    private const float ICE_BOUNCE_MS = 185f;

    // 큰 컵 기준 캔버스. ICE 컵 그림이 (0, HEADROOM)에 놓이고, 머그컵은 바닥을 맞춰 오른쪽으로 조금 옮긴다.
    private const int CANVAS_WIDTH = 224;
    private const int CANVAS_HEIGHT = 327;
    private const int MUG_OFFSET_X = 4;

    private const float PIECE_ALPHA = 0.88f;
    private static readonly int[] CUBE_X = { -27, 27, -31, 29 };

    private class Art
    {
        public Color32[] Pixels;
        public int Width;
        public int Height;
    }

    private class Cup
    {
        public Art Back;
        public Art Front;
        public int X;
        public int Y;
        // 캔버스 좌표. 입구 타원의 가운데와 반지름, 안쪽 바닥.
        public int CenterX;
        public int RimY;
        public int RimHeight;
        public int Bottom;
        // 캔버스 행마다 안쪽 왼쪽·오른쪽 끝. 컵 밖이면 Left > Right.
        public int[] Left;
        public int[] Right;
    }

    private struct PlacedPiece
    {
        public Art Art;
        public int X;
        public int Y;
        public bool IsLast;
        public int Order;
    }

    private readonly float mScale;
    private readonly Cup mHot;
    private readonly Cup mIce;
    private readonly Art mCream;
    private readonly Art mDome;
    private readonly List<Art> mCubes = new();
    private readonly Dictionary<int, List<Art>> mPieces = new();

    private readonly Color32[] mBuffer;
    private readonly Color32[] mUpload;
    private readonly List<int> mLayers = new();
    private readonly List<PlacedPiece> mPlaced = new();
    private readonly Dictionary<long, Color32> mShadeCache = new();

    public int Width { get; }
    public int Height { get; }

    public DrinkCupPainter(DrinkCupArt.CupSet set, float scale)
    {
        mScale = scale;
        Width = Mathf.CeilToInt(CANVAS_WIDTH * scale) + (scale < 1f ? 1 : 0);
        Height = Mathf.CeilToInt(CANVAS_HEIGHT * scale);
        mBuffer = new Color32[Width * Height];
        mUpload = new Color32[Width * Height];

        mHot = BuildCup(set.HotBack, set.HotFront, S(MUG_OFFSET_X));
        mIce = BuildCup(set.IceBack, set.IceFront, 0);
        mCream = Read(set.Cream);
        mDome = Read(set.Dome);
        foreach (var cube in set.Cubes)
            mCubes.Add(Read(cube));
        foreach (var piece in set.Pieces)
        {
            var arts = new List<Art>();
            foreach (var texture in piece.Textures)
                arts.Add(Read(texture));
            mPieces[piece.IngredientTid] = arts;
        }
    }

    public Texture2D CreateTexture(string name)
    {
        return new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
    }

    // 현재 상태를 target에 그린다. pour = 마지막 재료 투입 진행률(0→1), iceMs = 얼음 낙하 경과(ms, 음수 = 정지 상태).
    // isFinal이면 담은 수와 상관없이 가득 채운다.
    public void Draw(Texture2D target, bool isHot, IReadOnlyList<int> selected, float pour = 1f, float iceMs = -1f, bool isFinal = false)
    {
        Paint(isHot, selected, isFinal, pour, iceMs);

        for (int y = 0; y < Height; y++)
            System.Array.Copy(mBuffer, y * Width, mUpload, (Height - 1 - y) * Width, Width);
        target.SetPixels32(mUpload);
        target.Apply(false);
    }

    // 테이블에 등록된 음료 그림: Drink.csv의 온도 + 재료(얼음 제외) 순서로 완성 음료를 그린다. 없는 Tid면 null.
    public Texture2D RenderDrink(int drinkTid)
    {
        var row = GameInstance.Table.Get<CTable.DrinkRow>(drinkTid);
        if (row == null)
            return null;

        var texture = CreateTexture($"DrinkPortrait_{drinkTid}");
        Draw(texture, row.DrinkTempType == CTable.eDrinkTempType.Hot, GameInstance.Model.Drink.GetBaseIngredientTids(drinkTid), isFinal: true);
        return texture;
    }

    #region 컵 읽기

    private Cup BuildCup(Texture2D back, Texture2D front, int x)
    {
        var cup = new Cup { Back = Read(back), Front = Read(front), X = x, Left = new int[Height], Right = new int[Height] };
        cup.Y = Height - cup.Back.Height;
        int wall = Mathf.Max(2, S(3));

        int top = -1, last = 0, maxWidth = 0;
        for (int y = 0; y < Height; y++)
        {
            cup.Left[y] = int.MaxValue;
            cup.Right[y] = int.MinValue;
            for (int px = 0; y >= cup.Y && px < cup.Back.Width; px++)
            {
                if (cup.Back.Pixels[(y - cup.Y) * cup.Back.Width + px].a == 0)
                    continue;
                cup.Left[y] = Mathf.Min(cup.Left[y], x + px);
                cup.Right[y] = x + px;
            }
            if (cup.Left[y] > cup.Right[y])
                continue;
            if (top < 0) top = y;
            last = y;
            int width = cup.Right[y] - cup.Left[y] + 1;
            if (width <= maxWidth)
                continue;
            maxWidth = width;
            cup.RimY = y;
            cup.CenterX = (cup.Left[y] + cup.Right[y]) / 2;
        }
        cup.RimHeight = cup.RimY - top;
        cup.Bottom = last - wall;

        // 유리 두께만큼 안쪽으로. 바닥의 둥근 모서리도 같은 두께가 되도록 아래쪽 행과 겹치는 곳만 남긴다.
        for (int y = 0; y < Height; y++)
        {
            bool isInside = y <= cup.Bottom && cup.Left[y] <= cup.Right[y];
            cup.Left[y] = isInside ? Mathf.Max(cup.Left[y] + wall, cup.Left[y + wall]) : 1;
            cup.Right[y] = isInside ? Mathf.Min(cup.Right[y] - wall, cup.Right[y + wall]) : 0;
        }
        return cup;
    }

    // 텍스처를 y-아래 방향 픽셀로 읽는다.
    private static Art Read(Texture2D texture)
    {
        var source = texture.GetPixels32();
        var art = new Art { Pixels = new Color32[source.Length], Width = texture.width, Height = texture.height };
        for (int y = 0; y < art.Height; y++)
            System.Array.Copy(source, (art.Height - 1 - y) * art.Width, art.Pixels, y * art.Width, art.Width);
        return art;
    }

    #endregion

    #region 그리기

    private void Paint(bool isHot, IReadOnlyList<int> selected, bool isFinal, float p, float iceMs)
    {
        System.Array.Clear(mBuffer, 0, mBuffer.Length);
        var cup = isHot ? mHot : mIce;

        int count = selected?.Count ?? 0;
        int last = count > 0 ? selected[count - 1] : 0;
        bool isLastCream = last == RecipeLabModel.WHIPPED_CREAM_TID;
        bool hasCream = false;
        mLayers.Clear();
        for (int i = 0; i < count; i++)
        {
            if (selected[i] == RecipeLabModel.WHIPPED_CREAM_TID) hasCream = true;
            else mLayers.Add(selected[i]);
        }

        bool isPouring = p < 1f && last != 0 && !isLastCream;
        float quantity = mLayers.Count - (isPouring ? 1f - p : 0f);
        int level = GetLevel(cup, isFinal && mLayers.Count > 0 ? 1f : GetFill(quantity));

        DrawArt(cup.Back, cup.X, cup.Y);
        if (quantity > 0f)
            PaintLiquid(cup, level, quantity, p);
        PaintPieces(cup, isFinal ? level : GetLevel(cup, GetFill(mLayers.Count)), last, isPouring ? p : 1f);
        if (!isHot)
            PaintIce(cup, quantity > 0f ? level : cup.Bottom, iceMs);
        if (isPouring && !mPieces.ContainsKey(last))
            PaintStream(cup, level, last, p);
        if (hasCream)
            PaintCream(cup, level, isLastCream ? p : 1f);
        DrawArt(cup.Front, cup.X, cup.Y);
        if (hasCream && !isHot && p >= 1f && iceMs < 0f)
            DrawArt(mDome, cup.X, cup.Y - S(6));
        if (isHot && !hasCream && mLayers.Count > 0 && p >= 1f)
            PaintSteam(cup);
    }

    // 담은 수 → 차오른 정도. 처음에 많이, 뒤로 갈수록 조금씩 찬다.
    private static float GetFill(float quantity) => 1f - Mathf.Pow(0.6f, quantity);

    private int GetLevel(Cup cup, float fill)
    {
        int low = cup.Bottom - cup.RimHeight;
        int full = cup.RimY + cup.RimHeight + S(8);
        return R(Mathf.Lerp(low, full, fill));
    }

    private void PaintLiquid(Cup cup, int level, float quantity, float p)
    {
        int count = mLayers.Count;
        float levelHalf = Mathf.Max(1f, (cup.Right[level] - cup.Left[level]) / 2f);
        float levelHeight = cup.RimHeight * levelHalf / ((cup.Right[cup.RimY] - cup.Left[cup.RimY]) / 2f);
        int highlight = Mathf.Max(1, S(2));

        for (int y = Mathf.Max(0, level - cup.RimHeight - S(4)); y <= cup.Bottom; y++)
        {
            float half = Mathf.Max(1f, (cup.Right[y] - cup.Left[y]) / 2f);
            for (int x = cup.Left[y]; x <= cup.Right[y]; x++)
            {
                float across = (x - cup.CenterX) / levelHalf;
                if (Mathf.Abs(across) > 1.02f)
                    continue;

                float edge = levelHeight * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
                float sway = p < 1f ? (1f - p) * 3f * mScale * Mathf.Sin(x * 0.12f / mScale + p * 10f) : 0f;
                int back = R(level - edge + sway);
                int front = R(level + edge + sway);
                if (y < back)
                    continue;

                if (y <= front)
                {
                    int surfaceTone = y >= front - highlight + 1 ? 34 : y < back + highlight ? -10 : 12;
                    Set(x, y, Shade(mLayers[Mathf.Min(count - 1, Mathf.CeilToInt(quantity) - 1)], surfaceTone));
                    continue;
                }

                // 층 경계는 점을 섞어 부드럽게 넘긴다.
                float height = 1f - (float)(y - front) / Mathf.Max(1, cup.Bottom - front + 1);
                float dither = ((x + y) & 1) == 0 ? 0.045f : -0.045f;
                int index = Mathf.FloorToInt(height * quantity + 0.05f * Mathf.Sin(x * 0.13f / mScale) + dither);
                float u = (x - cup.CenterX) / half;
                int tone = Mathf.Abs(u) > 0.9f ? -18 : u < -0.62f ? 7 : u > 0.6f ? -9 : 0;
                Set(x, y, Shade(mLayers[Mathf.Clamp(index, 0, count - 1)], tone - R((1f - height) * 3f) * 4));
            }
        }
    }

    // 조각을 바닥부터 줄지어 쌓는다. 액체 밖으로 나오는 것은 그리지 않는다. 방금 넣은 재료의 조각은 위에서 떨어진다.
    private void PaintPieces(Cup cup, int level, int last, float p)
    {
        mPlaced.Clear();
        int rowBottom = cup.Bottom - S(2);
        int rowHeight = 0;
        int cursor = int.MinValue;
        int seed = 0;

        for (int i = 0; i < mLayers.Count; i++)
        {
            if (!mPieces.TryGetValue(mLayers[i], out var arts))
                continue;

            int amount = arts[0].Width <= S(26) ? 5 : 3;
            for (int k = 0; k < amount; k++, seed++)
            {
                var art = arts[k % arts.Count];
                if (cursor == int.MinValue)
                    cursor = GetRowLeft(cup, rowBottom) + S(3);
                if (cursor + art.Width > GetRowRight(cup, rowBottom))
                {
                    rowBottom -= R(rowHeight * 0.85f);
                    rowHeight = 0;
                    cursor = GetRowLeft(cup, rowBottom) + S(2 + seed * 7 % 11);
                }

                int y = rowBottom - art.Height - S(seed * 5 % 7);
                if (y < level + cup.RimHeight)
                    break;
                mPlaced.Add(new PlacedPiece { Art = art, X = cursor, Y = y, IsLast = mLayers[i] == last && i == mLayers.Count - 1, Order = k });
                cursor += art.Width + S(1 + seed * 3 % 5);
                rowHeight = Mathf.Max(rowHeight, art.Height);
            }
        }

        foreach (var piece in mPlaced)
        {
            float fall = piece.IsLast ? Mathf.Clamp01(p * 1.4f - piece.Order * 0.1f) : 1f;
            if (fall > 0f)
                DrawArt(piece.Art, piece.X, R(Mathf.Lerp(-piece.Art.Height, piece.Y, fall * fall)), PIECE_ALPHA);
        }
    }

    // 조각이 벽을 뚫지 않도록 조각 키의 가운데 높이에서 잰다.
    private int GetRowLeft(Cup cup, int rowBottom) => Mathf.Max(cup.Left[rowBottom - S(8)], cup.Left[rowBottom]);
    private int GetRowRight(Cup cup, int rowBottom) => Mathf.Min(cup.Right[rowBottom - S(8)], cup.Right[rowBottom]);

    private void PaintIce(Cup cup, int level, float iceMs)
    {
        int lower = Mathf.Min(level + S(46), cup.Bottom - S(28));
        int upper = Mathf.Min(level + S(12), lower - S(38));
        for (int i = 0; i < mCubes.Count; i++)
        {
            var cube = mCubes[i];
            float end = i < 2 ? lower : upper;
            float y = end;
            if (iceMs >= 0f)
            {
                float t = iceMs - i * ICE_INTERVAL_MS;
                if (t < 0f)
                    continue;
                y = t < ICE_FALL_MS
                    ? Mathf.Lerp(-cube.Height, end, Mathf.Pow(t / ICE_FALL_MS, 2f))
                    : end - 6f * mScale * Mathf.Sin(Mathf.PI * Mathf.Min(1f, (t - ICE_FALL_MS) / ICE_BOUNCE_MS));
            }
            DrawArt(cube, cup.CenterX + S(CUBE_X[i]) - cube.Width / 2, R(y) - cube.Height / 2);
        }
    }

    // 재료색 줄기. 다 부을 때쯤 위에서부터 끊긴다.
    private void PaintStream(Cup cup, int level, int tid, float p)
    {
        int half = Mathf.Max(2, S(5));
        int top = p > 0.7f ? R((p - 0.7f) / 0.3f * level) : 0;
        for (int y = top; y < level; y++)
        for (int x = -half; x < half; x++)
            Set(cup.CenterX + x, y, Shade(tid, x < -half + 2 ? 28 : x >= half - 2 ? -14 : 0));

        for (int i = 0; i < 6; i++)
        {
            int x = cup.CenterX + (i % 2 == 0 ? -1 : 1) * S(10 + i * 4);
            int y = level - S(Mathf.Repeat(p * 40f + i * 9f, 18f));
            int size = Mathf.Max(1, S(3));
            for (int dy = 0; dy < size; dy++)
            for (int dx = 0; dx < size; dx++)
                Set(x + dx, y + dy, Shade(tid, 10));
        }
    }

    // 크림의 아래 끝을 수면에 붙인다. 컵 안으로 들어간 부분은 안쪽 벽에서 자른다.
    private void PaintCream(Cup cup, int level, float grow)
    {
        if (grow <= 0.02f)
            return;

        int baseY = level + cup.RimHeight / 2;
        int artBase = R(mCream.Height * 0.9f);
        for (int y = Mathf.Max(0, baseY - R(artBase * grow)); y <= baseY; y++)
        {
            int half = R(mCream.Width / 2f * grow);
            for (int dx = -half; dx <= half; dx++)
            {
                int x = cup.CenterX + dx;
                if (y >= cup.RimY && (x < cup.Left[y] || x > cup.Right[y]))
                    continue;
                int sx = mCream.Width / 2 + Mathf.FloorToInt(dx / grow);
                int sy = artBase + Mathf.FloorToInt((y - baseY) / grow);
                if (sx >= 0 && sy >= 0 && sx < mCream.Width && sy < mCream.Height)
                    Plot(x, y, mCream.Pixels[sy * mCream.Width + sx]);
            }
        }
    }

    private void PaintSteam(Cup cup)
    {
        int bottom = cup.RimY - cup.RimHeight - S(6);
        int height = S(34);
        int width = Mathf.Max(1, S(3));
        for (int i = -1; i <= 1; i++)
        for (int y = 0; y < height; y++)
        {
            byte alpha = (byte)(170 * (1f - (float)y / height));
            int x = cup.CenterX + S(i * 28) + R(4f * mScale * Mathf.Sin(y * 0.2f / mScale + i));
            for (int dx = 0; dx < width; dx++)
                Plot(x + dx, bottom - y, new Color32(0xFF, 0xFB, 0xE4, alpha));
        }
    }

    #endregion

    #region 픽셀

    // 큰 컵 기준 길이 → 지금 컵의 픽셀.
    private int S(float length) => R(length * mScale);

    private static int R(float value) => Mathf.FloorToInt(value + 0.5f);

    // 재료색을 k(%)만큼 어둡게(음수) / 밝게(양수).
    private Color32 Shade(int ingredientTid, int k)
    {
        long key = ((long)ingredientTid << 16) ^ (k & 0xFFFF);
        if (mShadeCache.TryGetValue(key, out var cached))
            return cached;

        var color = RecipeLabPalette.Get(ingredientTid);
        byte Tone(byte c) => (byte)Mathf.Clamp(R(k < 0 ? c * (1f + k / 100f) : c + (255 - c) * k / 100f), 0, 255);
        var result = new Color32(Tone(color.r), Tone(color.g), Tone(color.b), 255);
        mShadeCache[key] = result;
        return result;
    }

    private void DrawArt(Art art, int left, int top, float alpha = 1f)
    {
        for (int y = 0; y < art.Height; y++)
        for (int x = 0; x < art.Width; x++)
        {
            var color = art.Pixels[y * art.Width + x];
            if (color.a == 0)
                continue;
            if (alpha < 1f)
                color.a = (byte)(color.a * alpha);
            Plot(left + x, top + y, color);
        }
    }

    private void Set(int x, int y, Color32 color)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
            mBuffer[y * Width + x] = color;
    }

    private void Plot(int x, int y, Color32 color)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
            mBuffer[y * Width + x] = Blend(mBuffer[y * Width + x], color);
    }

    private static Color32 Blend(Color32 dst, Color32 src)
    {
        if (src.a == 255 || dst.a == 0) return src;
        if (src.a == 0) return dst;

        float sa = src.a / 255f;
        float da = dst.a / 255f;
        float outA = sa + da * (1f - sa);
        byte Mix(byte s, byte d) => (byte)Mathf.Clamp(R((s * sa + d * da * (1f - sa)) / outA), 0, 255);
        return new Color32(Mix(src.r, dst.r), Mix(src.g, dst.g), Mix(src.b, dst.b), (byte)R(outA * 255f));
    }

    #endregion
}
