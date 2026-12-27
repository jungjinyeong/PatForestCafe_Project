using UniRx;
using UnityEngine;

// 숲길 마을(World_Village)의 루트. 낮·저녁·밤 그림을 겹쳐 시각에 맞게 바꾸고, 먼 숲을 천천히 밀어 깊이를 준다.
// 마을을 보고 있을 때만 켜진다. 프리팹은 Tools/Lobby/마을 만들기가 만든다.
public class VillagePlaceView : MonoBehaviour
{
    // 저녁빛이 들기 시작해서 다 드는 시각. 밤은 DayNightManager.NightAlpha를 그대로 따른다.
    private const float DUSK_START_HOUR = 16f;
    private const float DUSK_FULL_HOUR = 17.5f;
    private const float NOON_HOUR = 12f;
    private static readonly Color DUSK_TINT = new Color(0.98f, 0.89f, 0.74f);
    private static readonly Color NIGHT_TINT = new Color(0.58f, 0.63f, 0.74f);

    [SerializeField] private GameObject mContent;
    [Tooltip("낮 그림 위에 겹치는 저녁 그림들.")]
    [SerializeField] private SpriteRenderer[] mDuskLayers;
    [Tooltip("저녁 그림 위에 겹치는 밤 그림들.")]
    [SerializeField] private SpriteRenderer[] mNightLayers;
    [SerializeField] private Transform mForest;
    [Tooltip("먼 숲 그림의 가로 크기(월드 단위).")]
    [SerializeField] private float mForestWidth;
    [Tooltip("마을 그림 전체 크기(월드 단위).")]
    [SerializeField] private Vector2 mSize;
    [Tooltip("마을에 왔을 때 화면 가운데에 두는 곳(우리 카페).")]
    [SerializeField] private Transform mStartPoint;

    [SerializeField] private VillageHouseView[] mHouses;
    [SerializeField] private VillageWalker[] mWalkers;
    [SerializeField] private VillageEffects mEffects;

    public Bounds PictureBounds => new Bounds(transform.position, mSize);
    public float StartX => mStartPoint.position.x;

    // GameInstance.Init()이 끝난 뒤 로비를 여는 단계에서 부른다.
    public void Init()
    {
        foreach (var house in mHouses)
            house.Init();
        foreach (var walker in mWalkers)
            walker.Init();
        mEffects.Init();

        GameInstance.Time.CurrentHour
            .CombineLatest(GameInstance.DayNight.NightAlpha, (hour, night) => new Vector2(GetDuskAlpha(hour), Mathf.Clamp01(night)))
            .DistinctUntilChanged()
            .Subscribe(light => ApplyLight(light.x, light.y))
            .AddTo(this);

        int floor = GetComponent<WaypointGroup>().Order;
        GameInstance.Model.Floor.ViewingFloor
            .Subscribe(viewing => mContent.SetActive(viewing == floor))
            .AddTo(this);
    }

    // 보이는 구간이 마을의 왼쪽 끝이면 숲도 왼쪽 끝, 오른쪽 끝이면 숲도 오른쪽 끝이 보이게 민다. 화면이 넓어도 숲이 끊기지 않는다.
    public void ScrollForest(float visibleMinX, float visibleMaxX)
    {
        var picture = PictureBounds;
        float visible = visibleMaxX - visibleMinX;
        float range = mSize.x - visible;
        float ratio = range > 0f ? Mathf.Clamp01((visibleMinX - picture.min.x) / range) : 0.5f;
        float left = visibleMinX - (mForestWidth - visible) * ratio;

        var position = mForest.position;
        position.x = left + mForestWidth * 0.5f;
        mForest.position = position;
    }

    private void ApplyLight(float dusk, float night)
    {
        SetAlpha(mDuskLayers, dusk);
        SetAlpha(mNightLayers, night);

        var tint = Color.Lerp(Color.Lerp(Color.white, DUSK_TINT, dusk), NIGHT_TINT, night);
        foreach (var walker in mWalkers)
            walker.SetTint(tint);
        mEffects.SetLight(tint, night);
    }

    private static void SetAlpha(SpriteRenderer[] layers, float alpha)
    {
        foreach (var layer in layers)
        {
            layer.enabled = alpha > 0f;
            layer.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    // 자정이 지나면 밤 그림이 위를 덮고 있는 동안 저녁 그림을 치워, 아침에는 밤에서 바로 낮으로 바뀐다.
    private static float GetDuskAlpha(float hour)
    {
        float time = Mathf.Repeat(hour, 24f);
        return time < NOON_HOUR ? 0f : Mathf.InverseLerp(DUSK_START_HOUR, DUSK_FULL_HOUR, time);
    }
}
