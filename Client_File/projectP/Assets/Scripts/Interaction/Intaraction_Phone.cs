using UniRx;
using UnityEngine;

// 전화기 — 새 배달 요청이 오면 벨이 울리고, 수락하지 않은 요청이 남아 있는 동안 들썩인다. 누르면 의뢰 메뉴가 열린다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Phone : MonoBehaviour, IPlacedBehaviour, IFurnitureTap
{
    // 한 번 울릴 때 들썩이는 횟수와 빠르기, 다음에 울릴 때까지의 시간(초).
    private const int SHAKE_COUNT = 4;
    private const float SHAKE_SECONDS = 0.08f;
    private const float RING_INTERVAL = 2.4f;

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 0.7f, 0f);

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private PlaceableObject mPlaceable;
    private WorldBadge mBadge;
    private int mPlacementId = -1;
    private bool mIsRinging;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void OnDestroy() => mSubscription.Dispose();

    private void Update()
    {
        if (!mIsRinging)
            return;
        int step = (int)(Mathf.Repeat(Time.unscaledTime, RING_INTERVAL) / SHAKE_SECONDS);
        mPlaceable.SetHopHeight(step < SHAKE_COUNT * 2 && step % 2 == 0 ? WorldMotion.DOT : 0f);
    }

    public void OnPlaced(int placementId)
    {
        mPlacementId = placementId;
        var delivery = GameInstance.Model.Delivery;
        mSubscription.Disposable = new CompositeDisposable(
            delivery.Changed.StartWith(Unit.Default).Subscribe(_ => SetRinging(delivery.NewOrderCount > 0)),
            delivery.OrderArrived.Subscribe(_ => Ring()));
    }

    public void OnRemoved(int placementId)
    {
        mPlacementId = -1;
        mSubscription.Disposable = null;
        SetRinging(false);
    }

    public bool HandleTap()
    {
        LobbyNavigator.OpenPanel(eSideMenu.Quest);
        return true;
    }

    // 벨 소리는 이 층을 보고 있을 때만 난다.
    private void Ring()
    {
        if (GameInstance.Model.Placement.GetFloorOf(mPlacementId) == GameInstance.Model.Floor.ViewingFloor.Value)
            GameInstance.Sound.PlayUI(eUISound.Ring);
    }

    private void SetRinging(bool isRinging)
    {
        mIsRinging = isRinging;
        if (isRinging)
        {
            mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
            mBadge?.Show(GameIcons.Get("world_letter"));
            return;
        }
        mBadge?.Hide();
        mPlaceable.SetHopHeight(0f);
    }
}
