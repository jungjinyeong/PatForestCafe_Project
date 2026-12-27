using UniRx;
using UnityEngine;

// 자판기·포장마차 — 남은 재고를 막대로 보여 주고, 다 떨어지면 노란 말풍선을 띄운다. 재고를 채우면 상자가 앞에 내려온다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_TerraceShop : MonoBehaviour, IPlacedBehaviour
{
    private const float BOX_DROP_SECONDS = 0.3f;
    private const int BOX_DROP_STEPS = 6;
    private const float BOX_DROP_HEIGHT = 1.25f;
    private const float BOX_STAY_SECONDS = 0.5f;

    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(1.25f, 0.1875f);

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 2.1f, 0f);

    [Header("Refill")]
    [Tooltip("재고를 채울 때 위에서 내려오는 상자. 프리팹의 자리가 내려놓는 자리다. 평소에는 꺼 둔다.")]
    [SerializeField] private SpriteRenderer mRefillBox;

    private readonly SerialDisposable mRefillSubscription = new SerialDisposable();
    private readonly SerialDisposable mDropping = new SerialDisposable();
    private Vector3 mBoxPosition;
    private WorldGaugeBar mGauge;
    private WorldBadge mBadge;

    public TerraceShopData Data { get; private set; }

    private void Awake()
    {
        mBoxPosition = mRefillBox.transform.localPosition;
        mRefillBox.gameObject.SetActive(false);
        mRefillSubscription.AddTo(this);
        mDropping.AddTo(this);
    }

    private void Update()
    {
        if (Data == null)
            return;

        int stock = Data.Stock.Value;
        mGauge ??= new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.GREEN);
        mGauge.SetVisible(true);
        mGauge.SetRatio(stock / (float)Mathf.Max(1, Balance.VendingStock));

        if (stock > 0)
        {
            mBadge?.Hide();
            return;
        }
        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        mBadge?.Show(GameIcons.Get("world_box"), true, eBadgeMark.Bang);
    }

    public void OnPlaced(int placementId)
    {
        Data = GameInstance.Model.Terrace.Attach(placementId);
        mRefillSubscription.Disposable = GameInstance.Model.Terrace.Refilled.Where(id => id == placementId).Subscribe(_ => DropBox());
    }

    public void OnRemoved(int placementId)
    {
        Data = null;
        mRefillSubscription.Disposable = null;
        GameInstance.Model.Terrace.Detach(placementId);
    }

    private void DropBox()
    {
        mRefillBox.gameObject.SetActive(true);
        mDropping.Disposable = RxTween.RunSteps(BOX_DROP_SECONDS, BOX_DROP_STEPS, step => mRefillBox.transform.localPosition = mBoxPosition + new Vector3(0f, BOX_DROP_HEIGHT * (1f - step), 0f))
            .Concat(RxTween.Wait(BOX_STAY_SECONDS), RxTween.Do(() => mRefillBox.gameObject.SetActive(false)))
            .Subscribe();
    }
}
