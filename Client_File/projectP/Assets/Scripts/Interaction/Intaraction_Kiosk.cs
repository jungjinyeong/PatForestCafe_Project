using UnityEngine;

// 키오스크 — 진열대에서 빵을 고른 손님이 저절로 결제한다. 화면은 영업을 시작하면 켜지고 영업이 끝나면 꺼진다.
// 그 층의 진열대가 모두 비면 빈 접시를 띄운다.
public class Intaraction_Kiosk : PaymentFacility, IPlacedBehaviour, IFurnitureStateSprite
{
    private const float REFRESH_INTERVAL = 0.5f;

    [Header("Screen")]
    [SerializeField] private Sprite mOnSprite;
    [SerializeField] private Sprite mOffSprite;

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 1.9f, 0f);

    private PlaceableObject mPlaceable;
    private WorldBadge mBadge;
    private int mPlacementId = -1;
    private bool mIsOff;
    private float mRefreshLeft;

    protected override float ServiceSeconds => Balance.KioskTime;

    // 아직 놓이지 않았으면 null → 아트 설정 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mPlacementId < 0 ? null : mIsOff ? mOffSprite : mOnSprite;

    // 영업하지 않을 때의 그림.
    public Sprite OffSprite => mOffSprite;

    protected override void Awake()
    {
        base.Awake();
        mPlaceable = GetComponent<PlaceableObject>();
    }

    protected override void Update()
    {
        base.Update();

        mRefreshLeft -= Time.unscaledDeltaTime;
        if (mPlacementId < 0 || mRefreshLeft > 0f || GameInstance.Model?.Stand == null)
            return;
        mRefreshLeft = REFRESH_INTERVAL;
        Refresh();
    }

    public void OnPlaced(int placementId)
    {
        mPlacementId = placementId;
        Refresh();
        mPlaceable.RefreshOrientationSprite();
    }

    public void OnRemoved(int placementId) => mPlacementId = -1;

    private void Refresh()
    {
        bool isStandEmpty = GameInstance.Model.Stand.GetFloorCount(GameInstance.Model.Placement.GetFloorOf(mPlacementId)) == 0;
        if (isStandEmpty)
        {
            mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
            mBadge?.Show(GameIcons.Get("world_plate"));
        }
        else
        {
            mBadge?.Hide();
        }

        // 마감 중에는 남은 손님이 결제할 수 있어 켜 둔다.
        var state = GameInstance.Model.Business.State.Value;
        bool isOff = state != eBusinessState.Open && state != eBusinessState.Closing;
        if (isOff == mIsOff)
            return;
        mIsOff = isOff;
        mPlaceable.RefreshOrientationSprite();
    }
}
