using UnityEngine;

// 키오스크 — 진열대에서 빵을 고른 손님이 저절로 결제한다. 그 층의 진열대가 모두 비면 화면을 끄고 빈 접시를 띄운다.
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

    private void Awake()
    {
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
        bool isOff = GameInstance.Model.Stand.GetFloorCount(GameInstance.Model.Placement.GetFloorOf(mPlacementId)) == 0;
        if (isOff)
        {
            mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
            mBadge?.Show(GameIcons.Get("world_plate"));
        }
        else
        {
            mBadge?.Hide();
        }

        if (isOff == mIsOff)
            return;
        mIsOff = isOff;
        mPlaceable.RefreshOrientationSprite();
    }
}
