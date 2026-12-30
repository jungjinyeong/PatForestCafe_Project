using System;
using System.Collections.Generic;
using UniRx;

// 둘기 딜리버리. 영업 중 게임 2시간마다 요청이 오고(새 요청 + 진행 중 최대 3건), 수락하면 커피머신에 주문서가 걸린다.
// 제한 시간·거절·벌점은 없다. 만든 음료는 픽업대(최대 3잔, 마감까지)에 두었다가 보내면 10초 뒤 리뷰가 온다.
public partial class DeliveryModel : IModelBase
{
    public const int LEVEL_COUNT = 3;
    // 원두의 세기 항목. 옛 세이브의 탬핑 값을 옮길 때 쓴다.
    private const int TAMPING_TID = 1;

    private readonly ReactiveCollection<DeliveryOrderData> mOrders = new ReactiveCollection<DeliveryOrderData>();
    private readonly ReactiveCollection<DeliveryCupData> mCups = new ReactiveCollection<DeliveryCupData>();
    private readonly List<DeliveryReviewData> mReviewQueue = new List<DeliveryReviewData>();
    private int mNextOrderNo = 1;

    public IReadOnlyReactiveCollection<DeliveryOrderData> Orders => mOrders;
    public IReadOnlyReactiveCollection<DeliveryCupData> Cups => mCups;

    // 별 하나에 스탬프 하나. 다 모으면 연구권을 받고 남은 만큼 이어서 센다.
    public IReadOnlyReactiveProperty<int> Stamps => mStamps;
    private readonly ReactiveProperty<int> mStamps = new ReactiveProperty<int>(0);

    // 새 요청이 왔을 때 / 리뷰가 도착했을 때.
    public IObservable<DeliveryOrderData> OrderArrived => mOrderArrived;
    private readonly Subject<DeliveryOrderData> mOrderArrived = new Subject<DeliveryOrderData>();
    public IObservable<DeliveryReviewData> ReviewArrived => mReviewArrived;
    private readonly Subject<DeliveryReviewData> mReviewArrived = new Subject<DeliveryReviewData>();

    // 요청을 수락했을 때 / 음료를 둘기에게 맡겼을 때(연출용).
    public IObservable<DeliveryOrderData> OrderAccepted => mOrderAccepted;
    private readonly Subject<DeliveryOrderData> mOrderAccepted = new Subject<DeliveryOrderData>();
    public IObservable<DeliveryOrderData> OrderSent => mOrderSent;
    private readonly Subject<DeliveryOrderData> mOrderSent = new Subject<DeliveryOrderData>();

    // 요청·컵이 바뀔 때(의뢰 패널·커피머신 갱신).
    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init() { }

    public void Dispose()
    {
        mOrders.Dispose();
        mCups.Dispose();
        mReviewQueue.Clear();
        mStamps.Dispose();
        mOrderArrived.Dispose();
        mReviewArrived.Dispose();
        mOrderAccepted.Dispose();
        mOrderSent.Dispose();
        mChanged.Dispose();
    }
}
