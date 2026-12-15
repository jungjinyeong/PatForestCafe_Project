using UnityEngine;
using UniRx;

// 가공섬 계절 프리팹의 플립북 효과 1개(소·풍차·폭포·연기·벌·구름·반짝임).
// R&D CloverFlipbook{계절} 4종을 하나로 합친 것. 프레임 스프라이트와 프레임별 위치는
// IslandSeasonPrefabBuilder(Tools/IngredientIsland/계절 섬 프리팹 생성)가 10×10 시트·Tracks.json에서 미리 채운다.
[RequireComponent(typeof(SpriteRenderer))]
public class IslandFlipbook : MonoBehaviour
{
    public const int FRAME_COUNT = 100;
    private const float FPS = 12.5f;

    [Tooltip("0 = 일시 정지, 1 = 기본, 2 = 두 배속")]
    [SerializeField, Range(0f, 3f)] private float mSpeed = 1f;
    [SerializeField] private Sprite[] mFrames;
    [SerializeField, HideInInspector] private Vector2[] mOffsets;

    private SpriteRenderer mRenderer;
    private readonly SerialDisposable mTick = new SerialDisposable();
    private float mClock;
    private int mLastIndex = -1;

    private void Awake()
    {
        mRenderer = GetComponent<SpriteRenderer>();
        mTick.AddTo(this);
    }

    private void OnEnable()
    {
        if (mFrames == null || mFrames.Length != FRAME_COUNT || mOffsets == null || mOffsets.Length != FRAME_COUNT)
        {
            Logger.Warning($"[IslandFlipbook] {name}: 프레임/좌표가 {FRAME_COUNT}개가 아닙니다. 빌더로 프리팹을 다시 만드세요.");
            return;
        }

        mLastIndex = -1;
        Show(Mathf.FloorToInt(mClock));
        mTick.Disposable = Observable.EveryUpdate().Subscribe(_ => Tick());
    }

    private void OnDisable()
    {
        mTick.Disposable = null;
    }

#if UNITY_EDITOR
    // 빌더 전용: 프레임과 좌표를 채운다.
    public void EditorSetup(Sprite[] frames, Vector2[] offsets)
    {
        mFrames = frames;
        mOffsets = offsets;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && frames != null && frames.Length > 0)
            sr.sprite = frames[0];
        if (offsets != null && offsets.Length > 0)
            transform.localPosition = offsets[0];
    }
#endif

    private void Tick()
    {
        mClock = Mathf.Repeat(mClock + Time.deltaTime * FPS * mSpeed, FRAME_COUNT);
        Show(Mathf.FloorToInt(mClock));
    }

    private void Show(int index)
    {
        index = Mathf.Clamp(index, 0, FRAME_COUNT - 1);
        if (index == mLastIndex)
            return;

        mRenderer.sprite = mFrames[index];
        transform.localPosition = mOffsets[index];
        mLastIndex = index;
    }
}
