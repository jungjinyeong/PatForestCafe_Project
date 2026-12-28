using System;
using System.Collections.Generic;
using UnityEngine;

// 불 켜진 카페 창가를 가까이서 본 모습(도트가 두 배). 손으로 김을 닦으면 안의 손님들이 보인다.
// 자리는 창 안쪽 그림(420×180)의 도트로 적는다: 왼쪽 위가 (0,0).
public class PrologueWindow : MonoBehaviour
{
    private enum eLook
    {
        // 아직 나고를 보지 못했다.
        None,
        // 토끼가 돌아봤다.
        Rabbit,
        // 모두 웃는다.
        Everyone,
    }

    [Serializable]
    private class Guest
    {
        public SpriteRenderer Renderer;
        public Sprite[] Idle;
        public Sprite[] Joy;
        [Tooltip("나고를 알아보고 돌아본 모습. 토끼만 넣는다.")]
        public Sprite[] Look;
        // 발이 닿는 자리.
        public Vector2 Foot;
    }

    private class Drip
    {
        public int X;
        public int Y;
        public float Length;
        public float Fallen;
    }

    private const int WIDTH = 420;
    private const int HEIGHT = 180;
    // 창 안쪽 그림의 한 도트가 월드에서 차지하는 크기.
    private const float DOT = 2f / 32f;
    // 창틀 그림(480×270)에서 창 안쪽 그림의 왼쪽 위.
    private static readonly Vector2 INSIDE = new Vector2(30f, 65f);
    private static readonly Vector2 FRAME_SIZE = new Vector2(480f, 270f);
    // 김을 닦는 유리(창틀 안쪽).
    private static readonly RectInt PANE = new RectInt(109, 21, 203, 91);
    private const float PANE_ROUND = 12f;
    private const float PANE_EDGE = 5f;
    private static readonly RectInt HAND_AREA = new RectInt(90, 14, 240, 112);
    private static readonly Vector2 HAND_START = new Vector2(210f, 96f);
    private static readonly Vector2 HAND_SPEED = new Vector2(150f, 120f);
    private const int WIPE_RADIUS = 13;
    // 이만큼 닦으면 안이 다 보인다.
    private const float CLEAR_RATE = 0.62f;
    private const byte FOG_FULL = 255;
    private const byte FOG_EDGE = 70;
    // 이보다 옅으면 닦인 것으로 본다.
    private const byte FOG_CLEARED = 100;
    private const byte FOG_EDGE_ALPHA = 92;
    private const float FRAME_SECONDS = 0.09f;
    private const float IDLE_FRAME_SECONDS = 0.13f;
    // 나고의 발은 화면 아래 끝보다 이만큼 아래라 뒤통수만 보인다.
    private const float NAGO_BELOW_VIEW = 24f;
    private const float DRIP_CHANCE = 0.05f;
    private const float DRIP_SPEED = 7f;
    private const int STEAMS_PER_CUP = 5;
    private const int ORDER_STEAM = 122;
    private static readonly Color32 DRIP_LINE = new Color32(244, 242, 220, 153);
    private static readonly Color32 DRIP_DROP = new Color32(255, 255, 240, 255);

    [SerializeField] private Guest[] mGuests;
    [SerializeField] private Transform[] mCups;
    [SerializeField] private Sprite mSteamSprite;
    [SerializeField] private SpriteRenderer mFogRenderer;
    [Tooltip("김의 색과 진하기. 읽을 수 있는 텍스처여야 한다.")]
    [SerializeField] private Texture2D mFogArt;
    [SerializeField] private Transform mHand;
    [Tooltip("나고의 뒷모습. 창에서 새는 빛을 받은 그림을 위에 겹친다.")]
    [SerializeField] private SpriteRenderer mNagoDark;
    [SerializeField] private SpriteRenderer mNagoLit;
    [SerializeField] private Sprite[] mNagoFrames;

    private readonly byte[] mFog = new byte[WIDTH * HEIGHT];
    private byte[] mFogBefore;
    private readonly Color32[] mPixels = new Color32[WIDTH * HEIGHT];
    private Color32[] mFogColors;
    private readonly List<Drip> mDrips = new List<Drip>();
    private readonly List<SpriteRenderer> mSteams = new List<SpriteRenderer>();
    private Texture2D mFogTexture;
    private Sprite mFogSprite;
    private Vector2 mHandPosition;
    private Vector2? mPointer;
    private float mClear;
    private eLook mLook;
    private float mTime;

    public Vector2 Center => ToWorld(FRAME_SIZE * 0.5f - INSIDE);
    // 창틀 그림이 덮는 범위. 카메라가 이 밖으로 나가지 않게 한다.
    public Bounds Bounds => new Bounds(Center, FRAME_SIZE * DOT);

    private void OnDestroy()
    {
        Destroy(mFogSprite);
        Destroy(mFogTexture);
    }

    public void Init()
    {
        mFogColors = mFogArt.GetPixels32();
        mFogTexture = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        mFogSprite = Sprite.Create(mFogTexture, new Rect(0f, 0f, WIDTH, HEIGHT), new Vector2(0f, 1f), 32f, 0, SpriteMeshType.FullRect);
        mFogRenderer.sprite = mFogSprite;
        for (int i = 0; i < mCups.Length * STEAMS_PER_CUP; i++)
        {
            var steam = new GameObject("Steam").AddComponent<SpriteRenderer>();
            steam.transform.SetParent(transform, false);
            steam.sprite = mSteamSprite;
            steam.sortingOrder = ORDER_STEAM;
            mSteams.Add(steam);
        }
        gameObject.SetActive(false);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Array.Fill(mFog, FOG_FULL);
        mDrips.Clear();
        mHandPosition = HAND_START;
        mPointer = null;
        mClear = 0f;
        mLook = eLook.None;
        mHand.gameObject.SetActive(true);
    }

    public void Close() => gameObject.SetActive(false);

    // 방향키나 마우스로 김을 닦는다. 충분히 닦였으면 true.
    public bool Wipe(Vector2 direction, Vector2 pointer, float dt)
    {
        // 마우스를 움직였을 때만 손이 마우스로 간다. 방향키로 닦는 동안 멈춰 있는 마우스에 끌려가지 않는다.
        var target = ToLocal(pointer);
        if (mPointer.HasValue && (target - mPointer.Value).sqrMagnitude > 0.01f)
            MoveHand(target);
        else if (direction != Vector2.zero)
            MoveHand(mHandPosition + Vector2.Scale(new Vector2(direction.x, -direction.y), HAND_SPEED) * dt);
        mPointer = target;
        return mClear > CLEAR_RATE;
    }

    // 남은 김을 걷고 토끼가 이쪽을 돌아본다.
    public void ShowRabbitLook()
    {
        for (int y = 0; y < HEIGHT; y++)
        {
            for (int x = 0; x < WIDTH; x++)
            {
                // 모서리가 둥근 네모로 걷고, 가장자리에는 옅은 김을 남긴다.
                float outsideX = Mathf.Max(PANE.xMin + PANE_ROUND - x, x - (PANE.xMax - PANE_ROUND), 0f);
                float outsideY = Mathf.Max(PANE.yMin + PANE_ROUND - y, y - (PANE.yMax - PANE_ROUND), 0f);
                float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) - PANE_ROUND;
                if (distance > PANE_EDGE)
                    continue;
                int index = y * WIDTH + x;
                mFog[index] = Math.Min(mFog[index], distance <= 0f ? (byte)0 : FOG_EDGE);
            }
        }
        mClear = 1f;
        mLook = eLook.Rabbit;
        mHand.gameObject.SetActive(false);
    }

    public void ShowEveryoneSmile() => mLook = eLook.Everyone;

    // 0→1로 다시 김이 서린다.
    public void FogUp(float progress)
    {
        if (progress <= 0f || mFogBefore == null)
            mFogBefore = (byte[])mFog.Clone();
        for (int i = 0; i < mFog.Length; i++)
        {
            // 얼룩덜룩하게 서린다.
            float noise = Mathf.PerlinNoise(i % WIDTH / 20f, i / WIDTH / 14f);
            float fog = progress * 300f * (0.4f + noise) > 150f ? FOG_FULL : progress * 90f;
            mFog[i] = (byte)Mathf.Max(mFogBefore[i], fog);
        }
    }

    public void Tick(float dt, Rect view)
    {
        mTime += dt;
        ShowGuests();
        ShowSteam();
        ShowFog(dt);
        mHand.localPosition = new Vector3(Mathf.Round(mHandPosition.x), -Mathf.Round(mHandPosition.y), 0f) / 32f;

        // 뒤통수는 화면 아래 끝에 붙는다.
        var frame = mNagoFrames[(int)(mTime / IDLE_FRAME_SECONDS) % mNagoFrames.Length];
        var position = new Vector3(view.center.x, view.yMin - NAGO_BELOW_VIEW * DOT + frame.pivot.y * DOT, 0f);
        mNagoDark.sprite = mNagoLit.sprite = frame;
        mNagoDark.transform.position = mNagoLit.transform.position = position;
        mNagoLit.color = new Color(1f, 1f, 1f, 0.25f + 0.45f * mClear);
    }

    private void ShowGuests()
    {
        for (int i = 0; i < mGuests.Length; i++)
        {
            var guest = mGuests[i];
            bool isLooking = mLook == eLook.Rabbit && guest.Look.Length > 0;
            bool isJoy = mLook == eLook.Everyone || (!isLooking && Mathf.Sin(mTime * 0.8f + i * 2.2f) > 0.35f);
            var frames = isJoy ? guest.Joy : isLooking ? guest.Look : guest.Idle;
            var frame = frames[((int)(mTime / (isJoy ? FRAME_SECONDS : IDLE_FRAME_SECONDS)) + i * 2) % frames.Length];
            guest.Renderer.sprite = frame;
            // 그림 칸의 아래 끝이 발에 오게 한다.
            guest.Renderer.transform.localPosition = new Vector3(guest.Foot.x, frame.pivot.y - guest.Foot.y, 0f) / 32f;
        }
    }

    private void ShowSteam()
    {
        for (int i = 0; i < mSteams.Count; i++)
        {
            float k = Mathf.Repeat(mTime * 0.5f + i % STEAMS_PER_CUP * 0.2f, 1f);
            var cup = mCups[i / STEAMS_PER_CUP].localPosition;
            mSteams[i].transform.localPosition = cup + new Vector3(Mathf.Round(Mathf.Sin(k * 6f + i) * 2f), Mathf.Round(8f + k * 13f), 0f) / 32f;
            mSteams[i].color = new Color(1f, 1f, 0.94f, (1f - k) * 0.8f);
        }
    }

    private void MoveHand(Vector2 target)
    {
        target = new Vector2(Mathf.Clamp(target.x, HAND_AREA.xMin, HAND_AREA.xMax), Mathf.Clamp(target.y, HAND_AREA.yMin, HAND_AREA.yMax));
        // 빠르게 움직여도 지나간 자리가 이어지게 닦는다.
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(mHandPosition, target) / (WIPE_RADIUS * 0.5f)));
        for (int i = 1; i <= steps; i++)
            WipeAt(Vector2.Lerp(mHandPosition, target, (float)i / steps));
        mHandPosition = target;
        mClear = GetClearRate();
    }

    private void WipeAt(Vector2 center)
    {
        int centerX = Mathf.RoundToInt(center.x);
        int centerY = Mathf.RoundToInt(center.y);
        for (int offsetY = -WIPE_RADIUS; offsetY <= WIPE_RADIUS; offsetY++)
        {
            for (int offsetX = -WIPE_RADIUS; offsetX <= WIPE_RADIUS; offsetX++)
            {
                int distance = offsetX * offsetX + offsetY * offsetY;
                int x = centerX + offsetX;
                int y = centerY + offsetY;
                if (distance > 170 || x < 0 || y < 0 || x >= WIDTH || y >= HEIGHT)
                    continue;
                int index = y * WIDTH + x;
                mFog[index] = Math.Min(mFog[index], distance < 110 ? (byte)0 : FOG_EDGE);
            }
        }
        if (UnityEngine.Random.value < DRIP_CHANCE)
            mDrips.Add(new Drip { X = centerX + UnityEngine.Random.Range(-10, 10), Y = centerY + 12, Length = UnityEngine.Random.Range(10f, 32f) });
    }

    private float GetClearRate()
    {
        int cleared = 0;
        int count = 0;
        for (int y = PANE.yMin + 3; y < PANE.yMax - 2; y += 4)
        {
            for (int x = PANE.xMin + 3; x < PANE.xMax - 2; x += 4)
            {
                count++;
                if (mFog[y * WIDTH + x] < FOG_CLEARED)
                    cleared++;
            }
        }
        return (float)cleared / count;
    }

    private void ShowFog(float dt)
    {
        for (int y = 0; y < HEIGHT; y++)
        {
            // 텍스처는 아래 줄부터 센다.
            int row = (HEIGHT - 1 - y) * WIDTH;
            for (int x = 0; x < WIDTH; x++)
            {
                byte fog = mFog[y * WIDTH + x];
                var color = mFogColors[row + x];
                if (fog == 0)
                    color.a = 0;
                else if (fog < FOG_CLEARED)
                    color.a = ((x + y) & 1) == 0 ? (byte)0 : FOG_EDGE_ALPHA;
                mPixels[row + x] = color;
            }
        }
        foreach (var drip in mDrips)
        {
            drip.Fallen = Mathf.Min(drip.Length, drip.Fallen + DRIP_SPEED * dt);
            int fallen = (int)drip.Fallen;
            Plot(drip.X, drip.Y, 1, fallen, DRIP_LINE);
            Plot(drip.X, drip.Y + fallen, 2, 2, DRIP_DROP);
        }
        mFogTexture.SetPixels32(mPixels);
        mFogTexture.Apply(false);
    }

    private void Plot(int left, int top, int width, int height, Color32 color)
    {
        for (int y = Mathf.Max(0, top); y < Mathf.Min(HEIGHT, top + height); y++)
        {
            for (int x = Mathf.Max(0, left); x < Mathf.Min(WIDTH, left + width); x++)
                mPixels[(HEIGHT - 1 - y) * WIDTH + x] = color;
        }
    }

    // 이 오브젝트의 자리가 창 안쪽 그림의 왼쪽 위다.
    private Vector2 ToWorld(Vector2 local) => (Vector2)transform.position + new Vector2(local.x, -local.y) * DOT;

    private Vector2 ToLocal(Vector2 world)
    {
        var offset = (world - (Vector2)transform.position) / DOT;
        return new Vector2(offset.x, -offset.y);
    }
}
