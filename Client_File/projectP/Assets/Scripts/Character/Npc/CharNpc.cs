using System;
using System.Collections.Generic;
using UnityEngine;

// 손님 — 이동·층 이동·드나들기(이 파일), 벽을 피해 걷는 길(CharNpc+Path), 사는 순서와 테라스(CharNpc+Behavior), 결제 줄과 산 물건(CharNpc+Payment).
// 흐름: 1층 출입구 → 목표 매장층 → (빵을 찾으면 진열대 → 키오스크) → 계산대에서 음료 주문 → 픽업대 → 테라스 또는 퇴장.
// 모든 시간은 영업 쪽 시간(GameInstance.Time.WorldDelta)으로 흐른다. 이동은 MoveTo(목표, 도착 콜백) 하나로 처리한다.
public partial class CharNpc : CharBase, IWorldTarget
{
    private const float BLOCKED_PASS_THROUGH_SECONDS = 1f;

    [Header("Movement")]
    [SerializeField] private float mMoveSpeed = 3f;
    [SerializeField] private float mArrivalThreshold = 0.1f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask mObstacleLayerMask;
    [SerializeField] private float mAvoidanceLookAhead = 0.5f;
    [SerializeField] private float mAvoidanceAngle = 45f;

    [Header("Terrace")]
    [SerializeField] private float mTerraceLingerMinSeconds = 3f;
    [SerializeField] private float mTerraceLingerMaxSeconds = 6f;

    private bool mIsMoving;
    private float mBlockedSeconds;

    // 이번 방문 번호. 풀에서 재사용되면 바뀌므로, 늦게 도착한 콜백(카운터 대기열·연출 타이머)이 다음 손님에게 실행되지 않게 막는다.
    private int mVisitId;

    private WaypointGroup mEntranceGroup;
    private WaypointGroup mCurrentGroup;
    private Waypoint mCurrentWaypoint;
    private float mWaitLeft;
    private Action mWaitDone;
    // 같은 단계에 머문 시간. 너무 오래 멈춰 있으면 내보낸다(길에 끼임 등).
    private float mStuckSeconds;

    private List<Waypoint> mSubPath;
    private int mSubPathIndex;
    private Action mArriveAction;
    private Action mLostAction;
    // 웨이포인트가 아닌 지점(결제 대기 줄 칸 등)으로 걸어갈 때.
    private bool mHasPointTarget;
    private Vector3 mPointTarget;
    // 지점이 시설 기준 자리(결제 줄 칸·키오스크 옆)면 그 시설 기준 상대 위치로 따라간다(영업 중 가구를 옮겨도 목표가 같이 움직인다).
    private Transform mPointAnchor;
    private Vector3 mPointAnchorOffset;

    // 멈춰 서 있는 동안 붙어 있는 기준(도착한 웨이포인트나 시설). 영업 중 가구 배치로 그 가구가 움직이면
    // (들고 있는 동안·내려놓을 때·취소로 돌아갈 때 모두) 손님도 같은 만큼 따라 움직인다. 기준이 철거되면 그 자리에 남는다.
    private Transform mStandAnchor;
    private Vector3 mStandAnchorOffset;

    private LobbyCharUI mLobbyCharUI;

    public Waypoint CurrentWaypoint => mCurrentWaypoint;
    public bool IsMoving => mIsMoving;

    // SpawnManager가 Init 뒤에 붙이므로 처음 필요할 때 찾는다.
    private LobbyCharUI LobbyUI
    {
        get
        {
            if (mLobbyCharUI == null)
                mLobbyCharUI = GetComponentInChildren<LobbyCharUI>();
            return mLobbyCharUI;
        }
    }

    private void Update()
    {
        float dt = GameInstance.Time != null ? GameInstance.Time.WorldDelta : 0f;
        if (dt <= 0f)
            return;

        mStuckSeconds += dt;
        if (mStuckSeconds >= Balance.PickupStuckTime)
        {
            Logger.Warning($"[CharNpc] {mStep} 단계에서 {Balance.PickupStuckTime}초 동안 움직이지 못해 내보냅니다.");
            ForceLeave();
            return;
        }

        if (mPaymentFacility != null && !IsFacilityAlive(mPaymentFacility))
            RejoinPaymentLine();

        TickWait(dt);
        if (!mIsMoving) return;

        if (mHasPointTarget)
        {
            MoveTowardsPoint();
            return;
        }

        if (mSubPath == null || mSubPathIndex >= mSubPath.Count) return;

        MoveTowardsSubTarget();
    }

    // 가구 배치(PlacementModel)는 Update 중에 가구를 옮기므로, 따라가기는 그 뒤(LateUpdate)에 맞춘다.
    private void LateUpdate()
    {
        if (mIsMoving || mStandAnchor == null)
            return;

        // 들고 있는 가구가 놓을 수 없는 곳(커서를 따라 다른 층·영역 밖)에 있는 동안은 따라가지 않는다.
        // 놓을 수 있는 칸에 맞춰지면 다시 따라가고, 취소하면 원래 자리로 돌아간 가구를 따라 돌아온다.
        if (IsOnHeldFurniture(mStandAnchor, out bool isValidSpot) && !isValidSpot)
            return;

        var target = mStandAnchor.position + mStandAnchorOffset;
        target.z = transform.position.z;
        if (transform.position != target)
            transform.position = target;
    }

    // entrance: 로비 1층(나타나는 층), spawnPoint: 1층 출입구.
    public void Init(WaypointGroup entrance, Waypoint spawnPoint)
    {
        mVisitId++;
        ResetPurchase();
        ResetTerraceVisit();
        SetStep(eGuestStep.Enter);

        mEntranceGroup = entrance;
        PlaceAt(entrance, spawnPoint);
        BeginVisit();
    }

    // 손님을 바로 내보낸다. 고른 빵은 결제 없이 진열대(없으면 창고)로 돌아간다.
    public void ForceLeave()
    {
        DespawnToPool();
    }

    #region Movement

    // target까지 웨이포인트 경로로 걸어가 도착하면 onArrive를 부른다. 가는 도중 목표가 사라지면(가구 철거) onLost,
    // 없으면 매장을 나간다.
    private void MoveTo(Waypoint target, Action onArrive, Action onLost = null)
    {
        StopWait();

        if (target == null)
        {
            (onLost ?? LeaveStore).Invoke();
            return;
        }

        mArriveAction = onArrive;
        mLostAction = onLost;
        mHasPointTarget = false;
        ClearAnchors();
        ClearFloorPath();
        mIsMoving = true;
        mBlockedSeconds = 0f;
        mStuckSeconds = 0f;
        PlayAnimation(CharAnimName.WALK);
        BeginSegmentTo(target);
    }

    // 웨이포인트가 아닌 지점까지 걸어간다(길 찾기는 웨이포인트 이동과 같다). 도착하면 onArrive.
    // anchor: 그 지점이 딸린 시설(결제 웨이포인트·키오스크). 주면 시설이 옮겨져도 같은 상대 위치로 가고, 도착 뒤에도 따라간다.
    private void MoveToPoint(Vector3 point, Action onArrive, Transform anchor = null)
    {
        StopWait();

        mSubPath = null;
        // 웨이포인트를 떠나므로 다음 경로 탐색은 지금 위치에서 곧장 시작하게 한다(BeginSegmentTo의 null 처리).
        mCurrentWaypoint = null;
        mArriveAction = onArrive;
        mLostAction = null;
        mPointTarget = new Vector3(point.x, point.y, transform.position.z);
        ClearAnchors();
        ClearFloorPath();
        if (anchor != null)
        {
            mPointAnchor = anchor;
            mPointAnchorOffset = point - anchor.position;
        }
        mHasPointTarget = true;
        mIsMoving = true;
        mBlockedSeconds = 0f;
        PlayAnimation(CharAnimName.WALK);
    }

    private void MoveTowardsPoint()
    {
        // 목표 시설을 들고 있는 동안에는 커서를 쫓지 않고 내려놓을 때까지 기다린다.
        if (IsOnHeldFurniture(mPointAnchor, out _))
            return;

        if (mPointAnchor != null)
        {
            var anchored = KeepInRoom(mPointAnchor.position, mPointAnchor.position + mPointAnchorOffset);
            mPointTarget = new Vector3(anchored.x, anchored.y, transform.position.z);
        }

        Vector3 toTarget = mPointTarget - transform.position;
        if (toTarget.magnitude <= mArrivalThreshold)
        {
            transform.position = mPointTarget;
            mHasPointTarget = false;
            mIsMoving = false;
            if (mPointAnchor != null)
                SetStandAnchor(mPointAnchor, mPointTarget - mPointAnchor.position);
            mPointAnchor = null;

            var action = mArriveAction;
            mArriveAction = null;
            action?.Invoke();
            return;
        }

        WalkTowards(mPointTarget);
    }

    private void MoveTowardsSubTarget()
    {
        // 가구 철거/리셋으로 목표(또는 경유) 웨이포인트가 파괴됐으면 이번 이동을 포기한다.
        if (mSubPath[mSubPathIndex] == null)
        {
            var lostAction = mLostAction;
            mSubPath = null;
            mArriveAction = null;
            mLostAction = null;
            mIsMoving = false;
            (lostAction ?? LeaveStore).Invoke();
            return;
        }

        Transform target = mSubPath[mSubPathIndex].transform;

        // 가는 길(목표·경유) 웨이포인트가 들고 있는 가구에 딸려 있으면 커서를 쫓지 않고 내려놓을 때까지 기다린다.
        if (IsOnHeldFurniture(target, out _))
            return;

        float distanceToTarget = Vector2.Distance(transform.position, target.position);

        if (distanceToTarget <= mArrivalThreshold)
        {
            transform.position = target.position;
            mSubPathIndex++;

            if (mSubPathIndex >= mSubPath.Count)
                OnArrived(mSubPath[mSubPath.Count - 1]);

            return;
        }

        WalkTowards(target.position);
    }

    // 길을 찾을 수 없을 때(배치 영역이 없는 씬 등)의 한 프레임 이동. 앞·좌·우가 모두 막히면 잠시 멈췄다가(가구 사이에 끼는 경우) 일정 시간 뒤에는 장애물을 무시하고 곧장 간다.
    private void StepTowards(Vector3 desiredDirection)
    {
        Vector3 moveDirection = GetAvoidanceDirection(desiredDirection);
        if (moveDirection == Vector3.zero)
        {
            mBlockedSeconds += GameInstance.Time.WorldDelta;
            if (mBlockedSeconds < BLOCKED_PASS_THROUGH_SECONDS)
                return;
            moveDirection = desiredDirection;
        }
        else
        {
            mBlockedSeconds = 0f;
        }

        if (mSpriteRenderer != null && moveDirection.x != 0)
            mSpriteRenderer.flipX = moveDirection.x < 0;

        transform.position += moveDirection * (mMoveSpeed * GameInstance.Time.WorldDelta);
    }

    private void OnArrived(Waypoint arrived)
    {
        mCurrentWaypoint = arrived;
        SetStandAnchor(arrived != null ? arrived.transform : null, Vector3.zero);
        mSubPath = null;
        mIsMoving = false;
        mLostAction = null;

        var action = mArriveAction;
        mArriveAction = null;
        action?.Invoke();
    }

    private Vector3 GetAvoidanceDirection(Vector3 desiredDirection)
    {
        if (!Physics2D.Raycast(transform.position, desiredDirection, mAvoidanceLookAhead, mObstacleLayerMask))
            return desiredDirection;

        Vector3 right = Quaternion.Euler(0f, 0f, -mAvoidanceAngle) * desiredDirection;
        Vector3 left = Quaternion.Euler(0f, 0f, mAvoidanceAngle) * desiredDirection;

        bool rightBlocked = Physics2D.Raycast(transform.position, right, mAvoidanceLookAhead, mObstacleLayerMask);
        if (!rightBlocked)
            return right.normalized;

        bool leftBlocked = Physics2D.Raycast(transform.position, left, mAvoidanceLookAhead, mObstacleLayerMask);
        if (!leftBlocked)
            return left.normalized;

        return Vector3.zero;
    }

    private void BeginSegmentTo(Waypoint target)
    {
        // 서 있던 웨이포인트(철거된 가구의 손님 칸 등)가 파괴됐으면 경로 탐색 없이 목표로 곧장 간다(mSubPath[0]은 읽지 않음).
        if (mCurrentWaypoint == null)
        {
            mSubPath = new List<Waypoint> { null, target };
            mSubPathIndex = 1;
            return;
        }

        var path = WaypointPathfinder.FindPath(mCurrentWaypoint, target);

        mSubPath = (path == null || path.Count <= 1)
            ? new List<Waypoint> { mCurrentWaypoint, target }
            : path;

        mSubPathIndex = 1;
    }

    #endregion

    #region Floor Travel

    // 다른 층으로 갈 때: 지금 층 계단실까지 걸어가 → 목표 층 계단실에서 나온다(층 사이는 순간 이동).
    // 이미 그 층이면 바로 onArrived. 계단실이 없는 층은 WaypointGroup이 SpawnPoint로 대신 돌려준다.
    private void TravelTo(WaypointGroup target, Action onArrived)
    {
        if (target == null || target == mCurrentGroup)
        {
            onArrived?.Invoke();
            return;
        }

        var stairwell = mCurrentGroup != null ? mCurrentGroup.GetStairwellPoint() : null;
        if (stairwell == null)
        {
            PlaceAt(target, target.GetStairwellPoint());
            onArrived?.Invoke();
            return;
        }

        MoveTo(stairwell, () =>
        {
            PlaceAt(target, target.GetStairwellPoint());
            onArrived?.Invoke();
        });
    }

    private void PlaceAt(WaypointGroup group, Waypoint point)
    {
        mCurrentGroup = group;
        mCurrentWaypoint = point;
        mSubPath = null;
        mLostAction = null;
        mHasPointTarget = false;
        mIsMoving = false;
        ClearAnchors();
        ClearFloorPath();

        if (point != null)
        {
            transform.position = point.transform.position;
            SetStandAnchor(point.transform, Vector3.zero);
        }
    }

    // anchor가 지금 배치 모드에서 들고 있는 가구(커서를 따라다님)에 딸려 있는지. isValidSpot = 그 가구가 놓을 수 있는 칸에 맞춰져 있는지.
    private static bool IsOnHeldFurniture(Transform anchor, out bool isValidSpot)
    {
        isValidSpot = false;
        var placement = GameInstance.Model != null ? GameInstance.Model.Placement : null;
        var held = placement != null ? placement.HoldingPlaceable : null;
        if (held == null || anchor == null || !anchor.IsChildOf(held.transform))
            return false;

        isValidSpot = placement.IsValidPosition.Value;
        return true;
    }

    private void SetStandAnchor(Transform anchor, Vector3 offset)
    {
        mStandAnchor = anchor;
        mStandAnchorOffset = offset;
    }

    private void ClearAnchors()
    {
        mStandAnchor = null;
        mPointAnchor = null;
    }

    #endregion

    #region Lifecycle

    private void DespawnToPool()
    {
        mVisitId++;
        StopWait();
        mIsMoving = false;
        mSubPath = null;
        mHasPointTarget = false;
        ClearAnchors();
        mArriveAction = null;
        mLostAction = null;

        LeavePaymentLine();
        LeavePickup();
        ReleaseTerraceSeat();
        ResetTerraceVisit();
        // 결제하지 못한 빵은 진열대(없으면 창고)로 돌려놓는다.
        ReturnBread();
        ResetPurchase();
        LobbyUI?.StopPaymentEffect();

        if (GameInstance.Spawn != null)
            GameInstance.Spawn.ReturnToPool(this);
        else
            gameObject.SetActive(false);
    }

    // 이번 방문이 아직 진행 중인지(풀로 돌아갔다가 재사용된 손님이 아닌지).
    private Func<bool> MakeVisitGuard()
    {
        int visitId = mVisitId;
        return () => this != null && mVisitId == visitId && gameObject.activeInHierarchy;
    }

    private Action<T> Guarded<T>(Action<T> action)
    {
        var isValid = MakeVisitGuard();
        return value =>
        {
            if (isValid())
                action?.Invoke(value);
        };
    }

    // 이번 방문 중에만 action을 실행하도록 감싼다(연출 타이머·대기열 콜백용).
    private Action Guarded(Action action)
    {
        var isValid = MakeVisitGuard();
        return () =>
        {
            if (isValid())
                action?.Invoke();
        };
    }

    private void Wait(float seconds, Action onDone)
    {
        mWaitLeft = Mathf.Max(0f, seconds);
        mWaitDone = onDone;
    }

    private void StopWait() => mWaitDone = null;

    private void TickWait(float dt)
    {
        if (mWaitDone == null)
            return;

        mWaitLeft -= dt;
        if (mWaitLeft > 0f)
            return;

        var done = mWaitDone;
        mWaitDone = null;
        done.Invoke();
    }

    private void PlayAnimation(string name)
    {
        if (mAnimator2D != null)
            mAnimator2D.PlayAnimation(name);
    }

    #endregion
}
