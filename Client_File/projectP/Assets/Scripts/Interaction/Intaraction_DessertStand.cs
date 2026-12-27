using Extension;
using UniRx;
using UnityEngine;

// 빵 진열대 — 칸마다 놓인 빵(StandModel)을 그대로 보여 준다. 빵은 창고에서 저절로 채워지고, 손님이 집으면 그 칸이 빈다.
public class Intaraction_DessertStand : MonoBehaviour, IPlacedBehaviour
{
    [Header("Dessert")]
    [Tooltip("빵이 놓이는 자리의 가운데.")]
    [SerializeField] private Transform mRootTransform;
    [SerializeField] private float mSpawnSpacingX = 0.6f;
    [SerializeField] private float mSpawnSpacingY = 0.4f;
    [SerializeField, Min(1)] private int mSpawnPerRow = 3;
    [Tooltip("가구 그림보다 앞에 그려지도록 더하는 정렬 순서.")]
    [SerializeField] private int mSortingOffset = 1;

    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(1.5f, 0.1875f);

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private SpriteRenderer[] mBreads;
    private WorldGaugeBar mGauge;

    public int PlacementId { get; private set; } = -1;
    public StandData Data => PlacementId >= 0 ? GameInstance.Model.Stand.Get(PlacementId) : null;

    private void OnDestroy() => mSubscription.Dispose();

    public void OnPlaced(int placementId)
    {
        PlacementId = placementId;
        var data = GameInstance.Model.Stand.Attach(placementId);
        mSubscription.Disposable = data.Version.Subscribe(_ => Refresh());
    }

    public void OnRemoved(int placementId)
    {
        mSubscription.Disposable = null;
        GameInstance.Model.Stand.Detach(placementId);
        PlacementId = -1;
    }

    private void Refresh()
    {
        var data = Data;
        if (data == null || mRootTransform == null)
            return;

        if (mBreads == null)
            BuildRenderers(data.Slots.Length);

        for (int i = 0; i < mBreads.Length; i++)
        {
            int tid = data.Slots[i];
            mBreads[i].sprite = tid != 0 ? GameInstance.Model.Storage.GetIcon(tid) : null;
        }

        mGauge.SetVisible(true);
        mGauge.SetRatio(data.Count / (float)data.Slots.Length);
    }

    private void BuildRenderers(int count)
    {
        // 진열대 그림과 같은 정렬 기준을 쓴다(뒤에 선 손님이 빵 앞에 그려지지 않게).
        var body = GetComponentInChildren<SpriteRenderer>();
        int rows = Mathf.CeilToInt(count / (float)mSpawnPerRow);
        mBreads = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Bread" + i);
            go.transform.SetParent(mRootTransform, false);
            int col = i % mSpawnPerRow, row = i / mSpawnPerRow;
            go.transform.localPosition = new Vector3((col - (mSpawnPerRow - 1) * 0.5f) * mSpawnSpacingX, ((rows - 1) * 0.5f - row) * mSpawnSpacingY, 0f);
            mBreads[i] = go.AddComponent<SpriteRenderer>();
            if (body != null)
            {
                mBreads[i].sortingLayerID = body.sortingLayerID;
                mBreads[i].sortingOrder = body.sortingOrder + mSortingOffset;
            }
        }
        mGauge = new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.GREEN);
    }
}
