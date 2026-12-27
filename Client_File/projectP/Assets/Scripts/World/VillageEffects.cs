using UnityEngine;

// 마을의 작은 움직임: 굴뚝 연기, 연못 물결, 떨어지는 나뭇잎, 낮의 나비, 밤의 반딧불.
// 처음에 만들어 둔 그림들을 시간에 따라 옮기기만 한다. 자리는 마을 그림 왼쪽 위를 (0, 0)으로 본 픽셀 좌표다.
public class VillageEffects : MonoBehaviour
{
    private const int SMOKE_PER_CHIMNEY = 4;
    private const float SMOKE_RISE = 34f;
    private const int RIPPLE_COUNT = 12;
    private const int LEAF_COUNT = 28;
    private const int BUTTERFLY_COUNT = 8;
    private const int FIREFLY_COUNT = 28;
    private const int BUTTERFLY_FRAMES = 2;
    private const int LEAF_FRAMES = 4;
    // 여럿을 고르게 흩어 놓는 각도.
    private const float GOLDEN_ANGLE = 137.5f;
    // 밤이 이만큼 오면 물결이 어두워진다.
    private const float DARK_NIGHT = 0.5f;
    private static readonly Color RIPPLE_DAY = new Color32(0xF2, 0xFA, 0xFC, 255);
    private static readonly Color RIPPLE_NIGHT = new Color32(0x9C, 0xC6, 0xD6, 255);

    [Header("Sprites")]
    [Tooltip("작은 것부터 큰 것까지 네 장.")]
    [SerializeField] private Sprite[] mSmokeSprites;
    [SerializeField] private Sprite mRippleSprite;
    [Tooltip("색마다 네 장씩.")]
    [SerializeField] private Sprite[] mLeafSprites;
    [Tooltip("색마다 두 장씩.")]
    [SerializeField] private Sprite[] mButterflySprites;
    [SerializeField] private Sprite mFireflySprite;
    [SerializeField] private Material mMaterial;

    [Header("Places (픽셀)")]
    [SerializeField] private Vector2 mPictureSize = new Vector2(1920f, 540f);
    [SerializeField] private Vector2[] mChimneys;
    [Tooltip("연못 가운데 x, y와 가로·세로 반지름.")]
    [SerializeField] private Vector4 mPond;
    [SerializeField] private int mSortingOrder;

    private SpriteRenderer[] mSmokes;
    private SpriteRenderer[] mRipples;
    private SpriteRenderer[] mLeaves;
    private SpriteRenderer[] mButterflies;
    private SpriteRenderer[] mFireflies;
    private Color mTint = Color.white;
    private float mNight;

    public void Init()
    {
        mSmokes = Create("Smoke", mChimneys.Length * SMOKE_PER_CHIMNEY, mSmokeSprites[0]);
        mRipples = Create("Ripple", RIPPLE_COUNT, mRippleSprite);
        mLeaves = Create("Leaf", LEAF_COUNT, mLeafSprites[0]);
        mButterflies = Create("Butterfly", BUTTERFLY_COUNT, mButterflySprites[0]);
        mFireflies = Create("Firefly", FIREFLY_COUNT, mFireflySprite);
    }

    // night: 0이면 낮, 1이면 밤. 나비와 나뭇잎은 밤에 사라지고 반딧불이 나온다.
    public void SetLight(Color tint, float night)
    {
        mTint = tint;
        mNight = night;
    }

    private void Update()
    {
        if (mSmokes == null)
            return;

        float time = Time.unscaledTime;
        TickSmokes(time);
        TickRipples(time);
        TickLeaves(time);
        TickButterflies(time);
        TickFireflies(time);
    }

    private void TickSmokes(float time)
    {
        for (int i = 0; i < mSmokes.Length; i++)
        {
            int order = i % SMOKE_PER_CHIMNEY;
            var chimney = mChimneys[i / SMOKE_PER_CHIMNEY];
            float life = Mathf.Repeat(time * 0.22f + (float)order / SMOKE_PER_CHIMNEY, 1f);
            mSmokes[i].sprite = mSmokeSprites[Mathf.Min(mSmokeSprites.Length - 1, (int)(life * mSmokeSprites.Length))];
            Place(mSmokes[i], chimney.x + Mathf.Sin(life * 5f + order) * 4f + life * 8f, chimney.y - life * SMOKE_RISE, mTint, (1f - life) * 0.8f);
        }
    }

    private void TickRipples(float time)
    {
        bool isDark = mNight > DARK_NIGHT;
        for (int i = 0; i < mRipples.Length; i++)
        {
            float x = i * 37 % 100 / 50f - 1f;
            float y = i * 61 % 100 / 50f - 1f;
            float life = Mathf.Repeat(i * 0.29f + time * 0.22f, 1f);
            bool isInside = x * x + y * y <= 0.8f;
            Place(mRipples[i], mPond.x + x * mPond.z + life * 5f, mPond.y + y * mPond.w, isDark ? RIPPLE_NIGHT : RIPPLE_DAY,
                isInside ? Mathf.Sin(life * Mathf.PI) * (isDark ? 0.5f : 0.8f) : 0f);
        }
    }

    private void TickLeaves(float time)
    {
        for (int i = 0; i < mLeaves.Length; i++)
        {
            int color = i % 3 == 0 ? 1 : 0;
            mLeaves[i].sprite = mLeafSprites[color * LEAF_FRAMES + (int)(time * 3f + i) % LEAF_FRAMES];
            float x = i * GOLDEN_ANGLE % mPictureSize.x + Mathf.Sin(time * 0.8f + i) * 16f;
            // 다시 위에서 나타날 때 튀지 않게 떨어지기 시작할 때와 끝날 때 흐려진다.
            float fall = Mathf.Repeat(i * 91f + time * (11f + i % 5 * 3f), 500f);
            Place(mLeaves[i], x, fall, mTint, (1f - mNight) * 0.9f * Mathf.Clamp01(Mathf.Min(fall, 500f - fall) / 20f));
        }
    }

    private void TickButterflies(float time)
    {
        for (int i = 0; i < mButterflies.Length; i++)
        {
            int color = i % (mButterflySprites.Length / BUTTERFLY_FRAMES);
            mButterflies[i].sprite = mButterflySprites[color * BUTTERFLY_FRAMES + (int)(time * 9f + i) % BUTTERFLY_FRAMES];
            float x = 430f + i * 233 % 1400 + Mathf.Sin(time * 0.5f + i) * 40f;
            float y = 430f + Mathf.Sin(time * 1.3f + i * 2f) * 22f + i % 3 * 20f;
            Place(mButterflies[i], x, y, mTint, 1f - mNight);
        }
    }

    private void TickFireflies(float time)
    {
        for (int i = 0; i < mFireflies.Length; i++)
        {
            float x = i * GOLDEN_ANGLE % mPictureSize.x + Mathf.Cos(time * 0.4f + i * 1.7f) * 22f;
            float y = 300f + i * 53 % 220 + Mathf.Sin(time * 0.6f + i) * 10f;
            Place(mFireflies[i], x, y, Color.white, (Mathf.Sin(time * 1.7f + i * 2.3f) + 1f) * 0.5f * mNight);
        }
    }

    // 픽셀 좌표를 마을 가운데 기준 월드 좌표로 바꿔 놓는다. 안 보이는 것은 그리지 않는다.
    private void Place(SpriteRenderer target, float x, float y, Color color, float alpha)
    {
        target.enabled = alpha > 0.01f;
        if (!target.enabled)
            return;
        color.a = alpha;
        target.color = color;
        target.transform.localPosition = new Vector3(Mathf.Round(x - mPictureSize.x * 0.5f), Mathf.Round(mPictureSize.y * 0.5f - y), 0f) * WorldMotion.DOT;
    }

    private SpriteRenderer[] Create(string label, int count, Sprite sprite)
    {
        var renderers = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            renderers[i] = new GameObject(label + i).AddComponent<SpriteRenderer>();
            renderers[i].transform.SetParent(transform, false);
            renderers[i].sharedMaterial = mMaterial;
            renderers[i].sprite = sprite;
            renderers[i].sortingOrder = mSortingOrder;
        }
        return renderers;
    }
}
