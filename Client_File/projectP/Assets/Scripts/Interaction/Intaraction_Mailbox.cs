using UniRx;
using UnityEngine;

// 우편함 — 1F에만 기본으로 놓이는 철거·판매 불가 시설(Furniture.csv 30067, eFurnitureType.Mailbox).
// 배달 주문(DeliveryModel.Orders)이 하나라도 있으면 머리 위 알림(mAlert)을 켠다.
// 로비에서 누르면(배치 모드가 아닐 때) 배달 화면(UIPopupDelivery)을 연다. 클릭 판정은 InputManager가 한다.
// GameInstance가 준비된 뒤 가구 생성 경로(PlacementModel / 가구 테스트 모드)에서 Init()을 부른다.
public class Intaraction_Mailbox : MonoBehaviour
{
    [SerializeField] private GameObject mAlert;

    private bool mIsInitialized;

    public void Init()
    {
        if (mIsInitialized)
            return;

        mIsInitialized = true;
        var orders = GameInstance.Model.Delivery.Orders;
        orders.ObserveCountChanged(true)
            .Subscribe(count => SetAlert(count > 0))
            .AddTo(this);
    }

    public void OpenDelivery()
    {
        if (GameInstance.UI == null)
            return;

        GameInstance.UI.Open<UIPopupDelivery, UIPopupDelivery.Param>(eUIType.PopupDelivery, new UIPopupDelivery.Param());
    }

    private void SetAlert(bool isOn)
    {
        if (mAlert != null)
            mAlert.SetActive(isOn);
    }
}
