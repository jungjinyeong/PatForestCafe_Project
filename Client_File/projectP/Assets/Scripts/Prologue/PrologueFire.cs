using UnityEngine;

// 화덕의 불. 처음에는 꺼진 그림이고, 낙엽이 들어갈수록 도트 불꽃이 커진다. 다 타오르면 원래 오븐 그림으로 돌아온다.
public class PrologueFire
{
    private const float PIXEL = 1f / 32f;
    private const int FLAME_SIZES = 3;
    private const int FLAME_FRAMES = 4;
    private const float FRAME_SECONDS = 0.12f;
    // 빛은 화덕 뒤의 바닥과 벽에만 번진다.
    private const float GLOW_ALPHA = 0.5f;
    // 오븐 그림의 아래 가운데에서 불꽃 아래 끝까지.
    private static readonly Vector3 FLAME_OFFSET = new Vector3(0f, 9f * PIXEL, 0f);

    private readonly SpriteRenderer mOven;
    private readonly Sprite mLitSprite;
    private readonly SpriteRenderer mFlame;
    private readonly SpriteRenderer mGlow;
    private readonly Sprite[] mFlameSprites;
    private float mTime;
    private float mFlare;

    // 0 = 꺼짐, 1 = 활활.
    public float Level { get; set; }

    public PrologueFire(SpriteRenderer oven, Sprite unlitSprite, Sprite[] flameSprites, Sprite glowSprite)
    {
        mOven = oven;
        mLitSprite = oven.sprite;
        mFlameSprites = flameSprites;
        mOven.sprite = unlitSprite;
        mFlame = CreateRenderer("Flame", FLAME_OFFSET, 1);
        mGlow = CreateRenderer("Glow", FLAME_OFFSET + new Vector3(0f, 8f * PIXEL, 0f), -1);
        mGlow.sprite = glowSprite;
        mGlow.transform.localScale = Vector3.one * 2f;
        Tick(0f);
    }

    // 잎이 들어간 순간 잠깐 밝아진다.
    public void Flare() => mFlare = 1f;

    public void Tick(float dt)
    {
        mTime += dt;
        mFlare = Mathf.Max(0f, mFlare - dt * 3f);
        bool isFull = Level >= 1f;
        if (isFull)
            mOven.sprite = mLitSprite;

        mFlame.enabled = Level > 0f && !isFull;
        int size = Mathf.Clamp(Mathf.FloorToInt((Level + mFlare * 0.1f) * FLAME_SIZES), 0, FLAME_SIZES - 1);
        mFlame.sprite = mFlameSprites[size * FLAME_FRAMES + (int)(mTime / FRAME_SECONDS) % FLAME_FRAMES];

        float alpha = Mathf.Clamp01(Level * 0.8f + mFlare * 0.2f) * GLOW_ALPHA * (0.92f + 0.08f * Mathf.Sin(mTime * 7f));
        mGlow.color = new Color(1f, 1f, 1f, alpha);
    }

    private SpriteRenderer CreateRenderer(string name, Vector3 offset, int orderOffset)
    {
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(mOven.transform, false);
        renderer.transform.localPosition = offset;
        renderer.sharedMaterial = mOven.sharedMaterial;
        renderer.sortingOrder = mOven.sortingOrder + orderOffset;
        return renderer;
    }
}
