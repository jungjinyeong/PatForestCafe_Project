using UniRx;
using UnityEngine;

// 우편함 — 아직 수락하지 않은 배달 요청이 있으면 편지 말풍선을 띄우고 소포가 쌓인 그림으로 바꾼다.
// 그림은 PlaceableObject가 칠한다(IFurnitureStateSprite) — 방향·색 변경으로 다시 칠해도 상태 그림이 유지된다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Mailbox : MonoBehaviour, IFurnitureStateSprite, IPlacedBehaviour
{
    [SerializeField] private Sprite mEmptySprite;
    [SerializeField] private Sprite mOrderSprite;

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 1.7f, 0f);

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private PlaceableObject mPlaceable;
    private WorldBadge mBadge;
    private bool mIsPlaced;
    private bool mHasOrder;

    // 아직 놓이지 않았으면 null → PlaceableObject는 아트 설정(FurnitureVisualData) 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mIsPlaced ? (mHasOrder ? mOrderSprite : mEmptySprite) : null;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void OnDestroy() => mSubscription.Dispose();

    public void OnPlaced(int placementId)
    {
        mIsPlaced = true;
        var delivery = GameInstance.Model.Delivery;
        mSubscription.Disposable = delivery.Changed.StartWith(Unit.Default).Subscribe(_ => Refresh(delivery.NewOrderCount > 0));
    }

    public void OnRemoved(int placementId)
    {
        mIsPlaced = false;
        mSubscription.Disposable = null;
    }

    private void Refresh(bool hasOrder)
    {
        mHasOrder = hasOrder;
        if (hasOrder)
        {
            mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
            mBadge?.Show(GameIcons.Get("world_letter"));
        }
        else
        {
            mBadge?.Hide();
        }
        mPlaceable.RefreshOrientationSprite();
    }
}
