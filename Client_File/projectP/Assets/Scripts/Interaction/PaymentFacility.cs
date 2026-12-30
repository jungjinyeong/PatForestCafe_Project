using System;
using UnityEngine;

// 줄을 세우고 한 명씩 결제를 처리하는 시설(계산대·키오스크)의 공통 부분.
public abstract class PaymentFacility : MonoBehaviour, IPaymentFacility
{
    [Header("Line")]
    [Tooltip("시설 앞 대기 줄의 칸 간격·방향(결제 웨이포인트 기준, 정면일 때). 시설을 돌리면 같이 돈다.")]
    [SerializeField] private Vector3 mLineSlotStep = new Vector3(0f, -0.7f, 0f);

    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(1f, 0.1875f);

    private PlaceableObject mFacing;
    private WorldGaugeBar mGauge;
    private TimedServiceQueue mQueue;
    private ServiceLineSet mLines;

    // 한 명을 처리하는 시간(초).
    protected abstract float ServiceSeconds { get; }

    protected virtual void Awake()
    {
        mFacing = GetComponent<PlaceableObject>();
    }

    protected virtual void Update()
    {
        if (mQueue != null && GameInstance.Time != null)
            mQueue.Tick(GameInstance.Time.WorldDelta);
    }

    public ServiceLine GetLine(Waypoint front)
    {
        mLines ??= new ServiceLineSet(() => mFacing != null ? mFacing.RotateToFacing(mLineSlotStep) : mLineSlotStep);
        return mLines.Get(front);
    }

    public void BeginService(Action onComplete, Func<bool> isValid)
    {
        mGauge ??= new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.YELLOW);
        mGauge.SetPosition(ToFacingOverlay(mGaugeOffset));
        mQueue ??= new TimedServiceQueue(mGauge, () => ServiceSeconds);
        mQueue.Enqueue(onComplete, isValid);
    }

    // 정면 기준 막대·말풍선 자리를 시설이 놓인 방향에 맞춘다.
    protected Vector3 ToFacingOverlay(Vector3 offset) => mFacing != null ? mFacing.ToFacingOverlay(offset) : offset;
}
