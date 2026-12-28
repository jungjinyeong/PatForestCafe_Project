using System.Collections.Generic;
using UniRx;
using UnityEngine;

// 우편함 — 아직 수락하지 않은 배달 요청이 있으면 편지 말풍선을 띄우고 소포가 쌓인 그림으로 바꾼다.
// 그림은 PlaceableObject가 칠한다(IFurnitureStateSprite) — 방향·색 변경으로 다시 칠해도 상태 그림이 유지된다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Mailbox : MonoBehaviour, IFurnitureStateSprite, IPlacedBehaviour
{
    private const int SHAKE_COUNT = 3;

    private static readonly List<Intaraction_Mailbox> mAll = new List<Intaraction_Mailbox>();

    [SerializeField] private Sprite mEmptySprite;
    [SerializeField] private Sprite mOrderSprite;

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 1.7f, 0f);

    [Header("Delivery Dove")]
    [Tooltip("편지를 가져온 둘기가 앉는 자리(발끝).")]
    [SerializeField] private Vector3 mDoveOffset = new Vector3(-0.3125f, 1.1875f, 0f);
    [Tooltip("편지가 떨어지는 자리.")]
    [SerializeField] private Vector3 mLetterOffset = new Vector3(0f, 0.875f, 0f);

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private PlaceableObject mPlaceable;
    private WorldBadge mBadge;
    private int mPlacementId = -1;
    private bool mIsPlaced;
    private bool mHasOrder;
    // 둘기가 편지를 떨어뜨릴 때까지 편지 표시를 미루는 중.
    private bool mIsHeld;

    // 아직 놓이지 않았으면 null → PlaceableObject는 아트 설정(FurnitureVisualData) 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mIsPlaced ? (mHasOrder ? mOrderSprite : mEmptySprite) : null;

    // 배달 요청이 없을 때의 그림.
    public Sprite EmptySprite => mEmptySprite;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    public Vector3 DovePerch => transform.position + mDoveOffset;
    public Vector3 LetterSlot => transform.position + mLetterOffset;

    private void OnEnable() => mAll.Add(this);

    private void OnDisable() => mAll.Remove(this);

    private void OnDestroy() => mSubscription.Dispose();

    public void OnPlaced(int placementId)
    {
        mPlacementId = placementId;
        mIsPlaced = true;
        var delivery = GameInstance.Model.Delivery;
        mSubscription.Disposable = delivery.Changed.StartWith(Unit.Default).Subscribe(_ => Refresh(delivery.NewOrderCount > 0));
    }

    public void OnRemoved(int placementId)
    {
        mPlacementId = -1;
        mIsPlaced = false;
        mSubscription.Disposable = null;
    }

    public static Intaraction_Mailbox GetOnFloor(int floor)
    {
        foreach (var mailbox in mAll)
        {
            if (mailbox.mPlacementId >= 0 && GameInstance.Model.Placement.GetFloorOf(mailbox.mPlacementId) == floor)
                return mailbox;
        }
        return null;
    }

    // 새 요청의 편지 표시를 ReleaseArrival까지 미룬다. 이미 떠 있던 표시는 그대로 둔다.
    public void HoldArrival() => mIsHeld = true;

    public void ReleaseArrival()
    {
        if (!mIsHeld)
            return;
        mIsHeld = false;
        mPlaceable.SetHopHeight(0f);
        if (mIsPlaced)
            Refresh(GameInstance.Model.Delivery.NewOrderCount > 0);
    }

    // 편지를 받고 한 칸씩 들썩인다. progress 0~1.
    public void Shake(float progress) => mPlaceable.SetHopHeight(progress < 1f && (int)(progress * SHAKE_COUNT * 2) % 2 == 0 ? WorldMotion.DOT : 0f);

    private void Refresh(bool hasOrder)
    {
        if (mIsHeld && hasOrder)
            return;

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
