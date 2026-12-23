using UniRx;
using UnityEngine;

// 우편함 — 1F 필수 시설(eFurnitureType.Mailbox). 테마별 프리팹 변형(fur_mailbox_{테마})이 그림 두 장을 들고 있다.
// 배달 주문(DeliveryModel.Orders)이 하나라도 있으면 주문 있음 그림(mOrderSprite, 소포가 쌓인 우편함), 없으면 빈 우편함 그림(mEmptySprite).
// 그림은 PlaceableObject가 칠한다(IFurnitureStateSprite) — 방향·색 변경으로 다시 칠해도 상태 그림이 유지된다.
// 로비에서 누르면(배치 모드가 아닐 때) 배달 화면(UIPopupDelivery)을 연다. 클릭 판정은 InputManager가 한다.
// GameInstance가 준비된 뒤 가구 생성 경로(PlacementModel / 가구 테스트 모드)에서 Init()을 부른다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Mailbox : MonoBehaviour, IFurnitureStateSprite
{
    [SerializeField] private Sprite mEmptySprite;
    [SerializeField] private Sprite mOrderSprite;

    private PlaceableObject mPlaceable;
    private bool mIsInitialized;
    private bool mHasOrder;

    // 아직 Init 전이면 null → PlaceableObject는 아트 설정(FurnitureVisualData) 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mIsInitialized ? (mHasOrder ? mOrderSprite : mEmptySprite) : null;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    public void Init()
    {
        if (mIsInitialized)
            return;

        mIsInitialized = true;
        var orders = GameInstance.Model.Delivery.Orders;
        orders.ObserveCountChanged(true)
            .Subscribe(count =>
            {
                mHasOrder = count > 0;
                mPlaceable?.RefreshOrientationSprite();
            })
            .AddTo(this);
    }

    public void OpenDelivery()
    {
        if (GameInstance.UI == null)
            return;

        GameInstance.UI.Open<UIPopupDelivery, UIPopupDelivery.Param>(eUIType.PopupDelivery, new UIPopupDelivery.Param());
    }
}
