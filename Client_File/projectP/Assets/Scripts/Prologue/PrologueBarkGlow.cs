using System;
using UnityEngine;

// 꿈을 꾸는 동안 나무껍질을 타고 오르는 금빛 줄기 아홉 가닥. 도트를 텍스처에 직접 찍는다.
public class PrologueBarkGlow : IDisposable
{
    private const int WIDTH = 160;
    private const int HEIGHT = 96;
    private const int VEIN_COUNT = 9;
    // 줄기는 나뭇잎 아래(도트)까지만 오른다.
    private const int MAX_CLIMB = 86;
    // 나무 구멍이 닫히기 전에는 구멍 안을 지나지 않는다.
    private const float HOLLOW_HALF_WIDTH = 28f;
    private const float HOLLOW_HEIGHT = 62f;
    private const float PIXEL = 1f / 32f;
    private static readonly Color32 CLEAR = new Color32(0, 0, 0, 0);
    private static readonly Color32 SPARK = new Color32(255, 255, 255, 255);
    private static readonly Color32 BRIGHT = new Color32(251, 213, 107, 255);
    private static readonly Color32 DEEP = new Color32(238, 176, 78, 255);

    private readonly SpriteRenderer mRenderer;
    private readonly Texture2D mTexture;
    private readonly Sprite mSprite;
    private readonly Color32[] mPixels = new Color32[WIDTH * HEIGHT];

    // renderer의 자리가 나무 밑동의 아래 가운데다.
    public PrologueBarkGlow(SpriteRenderer renderer)
    {
        mRenderer = renderer;
        mTexture = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        mSprite = Sprite.Create(mTexture, new Rect(0f, 0f, WIDTH, HEIGHT), new Vector2(0.5f, 0f), 1f / PIXEL, 0, SpriteMeshType.FullRect);
        mRenderer.sprite = mSprite;
        Show(0f, 0f);
    }

    // glow 0~1 = 줄기가 자란 정도.
    public void Show(float glow, float time)
    {
        mRenderer.enabled = glow > 0f;
        if (glow <= 0f)
            return;

        Array.Fill(mPixels, CLEAR);
        for (int i = 0; i < VEIN_COUNT; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float spread = i / 2 * 13f + 6f + (side > 0 ? 4f : 0f);
            float length = Mathf.Min(glow * 150f - i * 7f, MAX_CLIMB);
            for (int y = 0; y < length; y += 2)
            {
                // 뿌리에서는 옆으로 벌어지고 위로 갈수록 곧게 선다.
                float x = side * (spread + Mathf.Lerp(30f, 0f, y / 34f) * (spread / 60f) + Mathf.Sin(y / 13f + i) * 2f);
                if (y < HOLLOW_HEIGHT * Mathf.Clamp01(1.4f - glow) && Mathf.Abs(x) < HOLLOW_HALF_WIDTH)
                    continue;
                bool isSpark = Mathf.FloorToInt(Mathf.Repeat(y / 2 - time * 16f, 13f)) == 0;
                Plot(Mathf.RoundToInt(x), y, isSpark ? SPARK : y % 14 < 9 ? BRIGHT : DEEP, isSpark ? 2 : 1);
            }
        }
        mTexture.SetPixels32(mPixels);
        mTexture.Apply(false);
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(mSprite);
        UnityEngine.Object.Destroy(mTexture);
    }

    // 세로 두 도트.
    private void Plot(int x, int y, Color32 color, int width)
    {
        for (int i = 0; i < width; i++)
        {
            int column = x + WIDTH / 2 + i;
            if (column < 0 || column >= WIDTH)
                continue;
            for (int row = y; row < Mathf.Min(y + 2, HEIGHT); row++)
                mPixels[row * WIDTH + column] = color;
        }
    }
}
