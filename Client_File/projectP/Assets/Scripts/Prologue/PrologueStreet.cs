using System;
using System.Collections.Generic;
using UnityEngine;

// 프롤로그 바깥 무대: 숲속 나무에서 버스 정류장, 가게, 카페까지 가로로 이어진 거리.
// 저녁 그림 위에 밤 그림을 겹쳐 어둡게 하고, 불빛이 닿는 곳만 따뜻한 색 그림을 보여 준다(PrologueLight.shader).
// 장면이 값을 바꾸면 Tick이 그대로 그린다. 로비 월드와 겹치지 않는 먼 자리에 놓이고, 카페 안으로 들어가면 통째로 치운다.
// 자리와 크기는 도트로 적는다: 거리 그림의 왼쪽 위가 (0,0), 아래로 갈수록 y가 커진다.
public class PrologueStreet : MonoBehaviour, IProloguePlace
{
    // 카메라보다 천천히 흘러가는 먼 배경 한 겹. 같은 그림 두 장을 옆으로 이어 둔다.
    [Serializable]
    private class Backdrop
    {
        public Transform Root;
        public float Width;
        public float Top;
        [Tooltip("카메라가 움직인 거리의 몇 배로 흘러가는지.")]
        public float ScrollRate;
    }

    [Serializable]
    private class Shop
    {
        public SpriteRenderer Lit;
        public float X;
        public float Width;
    }

    public const string RESOURCE_PATH = "Prologue/PrologueStreet";
    public const float PIXEL = 1f / 32f;
    // 발이 닿는 줄.
    public const float GROUND = 290f;
    public const float TREE = 380f;
    public const float STOP = 1130f;
    public const float CAFE = 1690f;
    public const float CAFE_WINDOW = 1662f;
    public const int SHOP_COUNT = 3;

    private const float WIDTH = 2060f;
    private const float HEIGHT = 372f;
    // 화면이 길쭉하면 거리 그림 위로 하늘을 이만큼 더 보여 준다.
    private const float SKY_ABOVE = 48f;
    private const float SKY_WIDTH = 4f;
    // 화면 가운데에 두는 줄.
    private const float VIEW_Y = 213f;
    // 나고가 보는 쪽을 조금 더 보여 준다.
    private const float LOOK_AHEAD = 24f;
    private const float WALK_MIN = 40f;
    private const float WALK_MAX = CAFE + 140f;

    private const int ORDER_ACTOR = 40;
    private const int ORDER_PART = 60;
    private const float CAFE_FRAME_SECONDS = 0.12f;
    private const float CAFE_OFF_ALPHA = 0.6f;
    private const float BUS_TOP = GROUND - 98f;
    private const float TITLE_WIDTH = 214f;
    private const float TITLE_TOP_RATE = 0.15f;
    private const int FIREFLY_COUNT = 34;
    private const float WIND_LEAVES_PER_SECOND = 7f;
    private static readonly float[] LIGHT_RADIUS = { 22f, 34f, 52f, 80f, 120f };
    // 나무에 거는 등불(나무 가운데 아래에서).
    private static readonly Vector2[] TREE_LAMPS =
    {
        new Vector2(-150f, -92f), new Vector2(-112f, -84f), new Vector2(-84f, -88f), new Vector2(86f, -88f), new Vector2(118f, -84f), new Vector2(152f, -94f),
    };
    private static readonly Color ACTOR_DUSK_TINT = new Color(0.96f, 0.85f, 0.78f);
    private static readonly Color ACTOR_NIGHT_TINT = new Color(0.5f, 0.57f, 0.78f);
    private static readonly int DARK_TINT_ID = Shader.PropertyToID("_DarkTint");

    [Header("Background")]
    [Tooltip("화면에 붙어 있는 하늘. 가로로 늘려 화면을 채운다.")]
    [SerializeField] private Transform mSky;
    [SerializeField] private Backdrop[] mBackdrops;
    [Tooltip("다 어두워지면 끄는 저녁 그림들.")]
    [SerializeField] private SpriteRenderer[] mDuskLayers;
    [Tooltip("저녁 그림 위에 겹치는 밤 그림들.")]
    [SerializeField] private SpriteRenderer[] mNightLayers;
    [SerializeField] private Shop[] mShops;
    [SerializeField] private SpriteRenderer mCafeOn;
    [SerializeField] private Sprite[] mCafeFrames;
    [SerializeField] private SpriteRenderer mCafeOff;
    [SerializeField] private Transform mBus;

    [Header("Tree")]
    [SerializeField] private SpriteRenderer mTreeNight;
    [SerializeField] private SpriteRenderer mTreeWarm;
    [Tooltip("작은 나무에서 큰 나무까지.")]
    [SerializeField] private Sprite[] mTreeNightFrames;
    [SerializeField] private Sprite[] mTreeWarmFrames;
    [Tooltip("구멍이 닫힌 큰 나무.")]
    [SerializeField] private Sprite mTreeNightFull;
    [SerializeField] private Sprite mTreeWarmFull;
    [SerializeField] private SpriteRenderer mTreeWindow;
    [SerializeField] private SpriteRenderer mTreeDoor;
    [SerializeField] private SpriteRenderer[] mTreeLamps;
    [SerializeField] private SpriteRenderer mBark;
    [Tooltip("쥐가 두고 간 등불.")]
    [SerializeField] private SpriteRenderer mLeftLamp;

    [Header("Overlay")]
    [SerializeField] private SpriteRenderer mThinkBubble;
    [SerializeField] private SpriteRenderer mThinkWindow;
    [SerializeField] private Sprite[] mThinkFrames;
    [SerializeField] private SpriteRenderer mTitle;
    [Tooltip("화면 전체에 빛 웅덩이를 더하는 판.")]
    [SerializeField] private SpriteRenderer mGlow;
    [SerializeField] private Material mActorMaterial;

    [Header("Parts")]
    [SerializeField] private Sprite mLampSprite;
    [SerializeField] private Sprite mLintSprite;
    [SerializeField] private Sprite mFireflySprite;
    [SerializeField] private Sprite[] mLeafSprites;
    [SerializeField] private PrologueWindow mWindow;

    private readonly PrologueLights mLights = new PrologueLights();
    private readonly SpriteRenderer[] mFireflies = new SpriteRenderer[FIREFLY_COUNT];
    private PrologueBarkGlow mBarkGlow;
    private PrologueSparks mSparks;
    private Material mTintedMaterial;
    private float mTime;
    private float mWindLeft;

    // 0 = 저녁, 1 = 밤.
    public float Dark { get; set; }
    public bool IsCafeLit { get; set; } = true;
    public float? BusX { get; set; }
    public bool IsBusRunning { get; set; }
    public float Title { get; set; }
    public float Think { get; set; }
    // 바람에 날리는 잎의 양.
    public float Wind { get; set; }
    public bool HasLeftLamp { get; set; }
    // 등불을 든 캐릭터.
    public PrologueActor LampHolder { get; set; }
    // 나무: 자란 정도, 금빛 줄기, 가지의 등불, 창과 문, 문에서 새는 빛.
    public float Grow { get; set; }
    public float Glow { get; set; }
    public float Lamps { get; set; }
    public float Open { get; set; }
    public float Warm { get; set; }

    // 플레이어가 나고를 데려갈 수 있는 범위.
    public float WalkMin { get; set; } = WALK_MIN;
    public float WalkMax { get; set; } = WALK_MAX;

    public PrologueWindow Window => mWindow;
    public Sprite LampSprite => mLampSprite;
    public Sprite LintSprite => mLintSprite;
    public Material ActorMaterial => mTintedMaterial;

    public Bounds Bounds
    {
        get
        {
            var bounds = new Bounds();
            bounds.SetMinMax(ToWorld(0f, HEIGHT), ToWorld(WIDTH, -SKY_ABOVE));
            return bounds;
        }
    }

    private void OnDestroy()
    {
        mBarkGlow?.Dispose();
        Destroy(mTintedMaterial);
    }

    public void Init()
    {
        mTintedMaterial = new Material(mActorMaterial);
        mBarkGlow = new PrologueBarkGlow(mBark);
        mSparks = new PrologueSparks(transform);
        for (int i = 0; i < FIREFLY_COUNT; i++)
        {
            mFireflies[i] = new GameObject("Firefly").AddComponent<SpriteRenderer>();
            mFireflies[i].transform.SetParent(transform, false);
            mFireflies[i].sprite = mFireflySprite;
            mFireflies[i].sortingOrder = ORDER_PART;
        }
        mWindow.Init();
    }

    public Vector2 ToWorld(float x, float y) => (Vector2)transform.position + new Vector2(x, -y) * PIXEL;

    // 발을 딛는 자리.
    public Vector2 Spot(float x) => ToWorld(x, GROUND);

    // 거리의 가로 자리(도트).
    public float GetX(Vector2 world) => (world.x - transform.position.x) / PIXEL;

    public bool CanStand(Vector2 position)
    {
        float x = GetX(position);
        return x >= WalkMin && x <= WalkMax;
    }

    public List<Vector2> FindPath(Vector2 from, Vector2 to) => new List<Vector2> { Spot(Mathf.Clamp(GetX(to), WalkMin, WalkMax)) };

    public int GetOrder(float y) => ORDER_ACTOR;

    // 화면 가운데에 둘 곳. other가 있으면 둘의 가운데를 본다.
    public Vector2 GetFocus(PrologueActor nago, PrologueActor other)
    {
        float x = other != null && other.gameObject.activeSelf
            ? (GetX(nago.Position) + GetX(other.Position)) * 0.5f
            : GetX(nago.Position) + LOOK_AHEAD * Mathf.Sign(nago.Direction.x);
        return GetFocus(x);
    }

    public Vector2 GetFocus(float x) => ToWorld(x, VIEW_Y);

    public float GetShopDoorX(int index) => mShops[index].X + mShops[index].Width * 0.45f;

    public void SetShopLit(int index, bool isLit) => mShops[index].Lit.enabled = isLit;

    // view = 지금 카메라에 보이는 범위(월드).
    public void Tick(float dt, Rect view)
    {
        mTime += dt;
        ShowBackground(view);
        ShowTree();
        ShowOverlay(view);
        ShowLights(view);
        ShowFireflies();
        BlowLeaves(dt, view);
        mSparks.Tick(dt);
        if (mWindow.gameObject.activeSelf)
            mWindow.Tick(dt, view);
    }

    // 꿈꾸는 동안 나무 둘레에서 떠오르는 금빛 도트.
    public void AddDreamSpark(Sprite sprite)
    {
        var position = ToWorld(TREE + UnityEngine.Random.Range(-140f, 140f), GROUND - UnityEngine.Random.Range(0f, 40f));
        mSparks.Add(sprite, position, Vector2.up * (UnityEngine.Random.Range(20f, 50f) * PIXEL), 0f, 2f, ORDER_PART);
    }

    // 문이 열릴 때 문에서 쏟아지는 금빛 도트.
    public void BurstDoor(Sprite sprite) => mSparks.Burst(sprite, ToWorld(TREE, GROUND - 24f), 30, 1.1f, 1f, -0.6f, 1.6f, ORDER_PART);

    private void ShowBackground(Rect view)
    {
        foreach (var layer in mDuskLayers)
            layer.enabled = Dark < 1f;
        foreach (var layer in mNightLayers)
        {
            layer.enabled = Dark > 0f;
            layer.color = new Color(1f, 1f, 1f, Dark);
        }
        mTintedMaterial.SetColor(DARK_TINT_ID, Color.Lerp(ACTOR_DUSK_TINT, ACTOR_NIGHT_TINT, Dark));

        mSky.position = new Vector3(view.xMin, view.yMax, 0f);
        mSky.localScale = new Vector3(view.width / (SKY_WIDTH * PIXEL), 1f, 1f);
        foreach (var backdrop in mBackdrops)
        {
            // 화면 왼쪽 끝을 기준으로 한 장 폭 안에서만 밀면, 그림이 끝나는 곳부터는 이어 둔 다음 장이 화면을 덮는다.
            float scrolled = Mathf.Repeat(Mathf.Round(GetX(view.min) * backdrop.ScrollRate), backdrop.Width) * PIXEL;
            backdrop.Root.position = Round(new Vector2(view.xMin - scrolled, ToWorld(0f, backdrop.Top).y));
        }

        mCafeOn.enabled = IsCafeLit;
        mCafeOn.sprite = GetFrame(mCafeFrames);
        mCafeOff.enabled = !IsCafeLit;
        mCafeOff.color = new Color(1f, 1f, 1f, CAFE_OFF_ALPHA);

        mBus.gameObject.SetActive(BusX.HasValue);
        if (BusX.HasValue)
            mBus.position = Round(ToWorld(BusX.Value, BUS_TOP + (IsBusRunning ? Mathf.Floor(mTime * 9f) % 2f : 0f)));
    }

    private void ShowTree()
    {
        bool isFull = Open > 0f;
        int frame = Mathf.RoundToInt(Mathf.Clamp01(Grow) * (mTreeNightFrames.Length - 1));
        mTreeNight.sprite = isFull ? mTreeNightFull : mTreeNightFrames[frame];
        mTreeWarm.sprite = isFull ? mTreeWarmFull : mTreeWarmFrames[frame];
        SetAlpha(mTreeWindow, Open * 2f);
        SetAlpha(mTreeDoor, Open * 2f - 1f);
        mBarkGlow.Show(Glow, mTime);
        for (int i = 0; i < mTreeLamps.Length; i++)
        {
            SetAlpha(mTreeLamps[i], GetTreeLamp(i));
            // 그림에서 등불의 아래 끝은 60번째 줄이고, 등불 가운데가 정한 자리에 온다.
            mTreeLamps[i].transform.position = Round(ToWorld(TREE + TREE_LAMPS[i].x - 4f, GROUND + TREE_LAMPS[i].y - 52f + Mathf.Sin(mTime * 1.3f + i) * 0.6f));
        }
        mLeftLamp.enabled = HasLeftLamp;
    }

    private void ShowOverlay(Rect view)
    {
        SetAlpha(mTitle, Title);
        mTitle.transform.position = Round(new Vector2(view.center.x - TITLE_WIDTH * 0.5f * PIXEL, view.yMax - view.height * TITLE_TOP_RATE));
        SetAlpha(mThinkBubble, Mathf.SmoothStep(0f, 1f, Think));
        SetAlpha(mThinkWindow, Mathf.SmoothStep(0f, 1f, Think));
        mThinkWindow.sprite = GetFrame(mThinkFrames);

        mGlow.transform.position = view.center;
        mGlow.transform.localScale = new Vector3(view.width / mGlow.sprite.bounds.size.x, view.height / mGlow.sprite.bounds.size.y, 1f);
    }

    // 웅덩이 자리와 세기는 웹 시안의 lights()를 그대로 옮긴 값이다.
    private void ShowLights(Rect view)
    {
        mLights.Clear();
        AddLight(STOP + 62f, GROUND - 86f, 3, 0.95f);
        AddLight(STOP + 62f, GROUND - 30f, 3, 0.7f);
        foreach (var shop in mShops)
        {
            if (!shop.Lit.enabled)
                continue;
            AddLight(shop.X + shop.Width * 0.3f, GROUND - 38f, 2, 0.8f);
            AddLight(shop.X + shop.Width * 0.5f, GROUND - 86f, 2, 0.6f);
        }
        if (IsCafeLit)
        {
            AddLight(CAFE_WINDOW, GROUND - 50f, 4, 0.9f);
            AddLight(CAFE_WINDOW - 36f, GROUND - 10f, 2, 0.7f);
            AddLight(CAFE_WINDOW + 36f, GROUND - 10f, 2, 0.7f);
            AddLight(CAFE + 66f, GROUND - 50f, 2, 0.9f);
            AddLight(CAFE + 92f, GROUND - 68f, 1, 0.8f);
        }
        if (BusX.HasValue)
        {
            AddLight(BusX.Value + 60f, GROUND - 70f, 2, 0.6f);
            AddLight(BusX.Value + 190f, GROUND - 30f, 2, 0.7f);
        }
        if (LampHolder != null && LampHolder.gameObject.activeSelf)
            AddLight(GetX(LampHolder.ItemPosition), GROUND - 10f, 3, 0.9f + 0.06f * Mathf.Sin(mTime * 9f));
        if (HasLeftLamp)
            AddLight(TREE + 42f, GROUND - 8f, 2, 0.85f + 0.06f * Mathf.Sin(mTime * 8f));
        for (int i = 0; i < TREE_LAMPS.Length; i++)
            AddLight(TREE + TREE_LAMPS[i].x, GROUND + TREE_LAMPS[i].y + 2f, 2, GetTreeLamp(i) * 0.85f);
        AddLight(TREE, GROUND - 20f, Glow > 0.5f ? 4 : 3, Glow * 0.8f);
        AddLight(TREE, GROUND - 120f, 4, Glow * 0.55f);
        AddLight(TREE - 49f, GROUND - 28f, 2, Open);
        AddLight(TREE + 49f, GROUND - 28f, 2, Open);
        AddLight(TREE, GROUND - 20f, 3, Open * 0.9f);
        AddLight(TREE, GROUND - 24f, 3, Warm);
        AddLight(TREE, GROUND + 4f, 4, Warm * 0.7f);
        mLights.Apply();

        // 저녁에는 불빛이 덜 보인다. 화면 밖 웅덩이는 셰이더에 넘기지 않는다.
        void AddLight(float x, float y, int size, float strength)
        {
            var center = ToWorld(x, y);
            float radius = LIGHT_RADIUS[size] * PIXEL;
            if (center.x + radius > view.xMin && center.x - radius < view.xMax)
                mLights.Add(center, radius, strength * Mathf.Lerp(0.45f, 1f, Dark));
        }
    }

    private void ShowFireflies()
    {
        for (int i = 0; i < FIREFLY_COUNT; i++)
        {
            bool isShown = Dark > 0.5f && Mathf.Sin(mTime * 1.8f + i * 3f) > 0.1f;
            mFireflies[i].enabled = isShown;
            if (!isShown)
                continue;
            // 번호마다 늘 같은 자리에 흩어 놓는다.
            float x = Mathf.Repeat(i * 0.618f, 1f) * 1100f + Mathf.Sin(mTime * 0.5f + i) * 14f;
            float y = GROUND - 20f - Mathf.Repeat(i * 0.377f, 1f) * 120f + Mathf.Cos(mTime * 0.7f + i * 2f) * 9f;
            mFireflies[i].transform.position = PrologueSparks.Snap(ToWorld(x, y), mFireflySprite);
        }
    }

    private void BlowLeaves(float dt, Rect view)
    {
        mWindLeft += Wind * WIND_LEAVES_PER_SECOND * dt;
        while (mWindLeft >= 1f)
        {
            mWindLeft -= 1f;
            var position = new Vector2(view.xMax + 4f * PIXEL, ToWorld(0f, GROUND - UnityEngine.Random.Range(0f, 90f)).y);
            var velocity = new Vector2(-90f - UnityEngine.Random.Range(0f, 60f) * Wind, -UnityEngine.Random.Range(10f, 24f)) * PIXEL;
            mSparks.Add(mLeafSprites[UnityEngine.Random.Range(0, mLeafSprites.Length)], position, velocity, 0f, 6f, ORDER_PART);
        }
    }

    private float GetTreeLamp(int index) => Mathf.Clamp01(Lamps * TREE_LAMPS.Length - index);

    private Sprite GetFrame(Sprite[] frames) => frames[(int)(mTime / CAFE_FRAME_SECONDS) % frames.Length];

    private static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        renderer.enabled = alpha > 0f;
        renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
    }

    private static Vector3 Round(Vector2 position) =>
        new Vector3(Mathf.Round(position.x / PIXEL) * PIXEL, Mathf.Round(position.y / PIXEL) * PIXEL, 0f);
}
