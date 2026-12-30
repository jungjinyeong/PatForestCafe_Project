using System.Collections.Generic;
using UnityEngine;

// 손님이 사는 순서: 빵(진열대 → 키오스크) → 음료(계산대 → 픽업대) → 테라스 또는 퇴장.
// 모든 손님은 음료를 한 잔 사고, 카페 단계에 따라 일부는 빵도 먼저 산다.
public partial class CharNpc
{
    private enum eGuestStep
    {
        Enter,      // 목표 층으로 가는 중
        PickBread,  // 진열대로 가서 고르는 중
        PayBread,   // 빵을 들고 키오스크에서 결제하는 중
        OrderDrink, // 계산대에서 주문하는 중
        WaitDrink,  // 픽업대에서 음료를 기다리는 중
        Terrace,    // 테라스에서 쉬는 중
        Leave,      // 나가는 중
    }

    private const float BROWSE_SECONDS = 0.8f;
    private const float PICK_SECONDS = 0.5f;
    // 시설을 유저가 들고 옮기는 중일 때 다시 확인하는 간격.
    private const float RETRY_SECONDS = 1f;
    private const float PICKUP_CHECK_SECONDS = 0.2f;

    private const float TERRACE_USE_MIN_SECONDS = 3f;
    private const float TERRACE_USE_MAX_SECONDS = 5f;
    // 테라스 가구를 하나 쓸 때마다 더 머물 확률이 이만큼씩 줄어든다.
    private const float TERRACE_STAY_RATE = 0.5f;
    // 의자 앞 칸(좌석 웨이포인트)에서 의자 윗면까지.
    private static readonly Vector3 SEAT_OFFSET = new Vector3(0f, 1.45f, 0f);

    private eGuestStep mStep;
    private int mWantedBreadTid;
    private int mWantedDrinkTid;

    private Intaraction_PickupTable mPickupTable;
    private PickupDrink mPickupDrink;

    private Waypoint mReservedSeat;
    private WaypointGroup mReservedSeatGroup;
    private Waypoint mTerraceUseTarget;
    private Waypoint mLastTerraceUse;
    private int mTerraceUseCount;
    private bool mIsSitting;

    private readonly List<Waypoint> mWaypointBuffer = new List<Waypoint>();

    private static bool IsClosing => GameInstance.Model.Business.State.Value != eBusinessState.Open;

    private void SetStep(eGuestStep step)
    {
        mStep = step;
        mStuckSeconds = 0f;
    }

    private void BeginVisit()
    {
        mWantedDrinkTid = PickDrink(false);
        mWantedBreadTid = PickBread();

        if (mWantedBreadTid != 0 && TryFindBread(null, out var stand, out var group))
        {
            TravelTo(group, () => GoToStand(stand));
            return;
        }

        // 찾는 빵이 어디에도 없으면 아쉬워하고 음료만 산다.
        if (mWantedBreadTid != 0)
            AskMissingBread();

        var target = GameInstance.WayPoint.GetRandomUnlockedStoreGroup();
        TravelTo(target != null ? target : mEntranceGroup, GoToCounter);
    }

    // 마감: 고른 빵이나 주문한 음료가 있으면 마저 끝내고, 아니면 바로 나간다.
    public void OnClosing()
    {
        bool isFinishing = mStep == eGuestStep.PayBread || mStep == eGuestStep.WaitDrink || mStep == eGuestStep.Leave || HasUnpaidBread
            || (mStep == eGuestStep.OrderDrink && mPaymentLine != null);
        if (!isFinishing)
            LeaveStore();
    }

    #region 빵

    // 빵을 사는 손님이면 배운 빵 중 하나를 고르게 고른다. 사지 않으면 0.
    // 추가 재료를 넣은 빵도 진열돼 있으면 원래 빵을 찾는 손님이 그중 하나를 고른다.
    private static int PickBread()
    {
        if (Random.value >= (GameInstance.Model.Cafe.StageRow?.BreadBuyRate ?? 0f))
            return 0;

        var breads = GameInstance.Model.RecipeBook.GetKnownBreads();
        if (breads.Count == 0)
            return 0;

        int baseTid = breads[Random.Range(0, breads.Count)];
        var displayed = GameInstance.Model.Stand.GetDisplayedKinds(baseTid);
        return displayed.Count > 0 ? displayed[Random.Range(0, displayed.Count)] : baseTid;
    }

    // 찾는 빵이 놓인 진열대. 키오스크가 없는 층에서는 빵을 팔지 않는다. onlyGroup이 있으면 그 층에서만 찾는다.
    private bool TryFindBread(WaypointGroup onlyGroup, out Waypoint stand, out WaypointGroup group)
    {
        stand = null;
        group = null;
        var candidates = new List<(Waypoint stand, WaypointGroup group)>();
        foreach (var floor in GameInstance.WayPoint.WaypointGroups)
        {
            if (floor == null || (onlyGroup != null && floor != onlyGroup))
                continue;
            if (!GameInstance.Model.Floor.IsStoreFloor(floor.Order) || !GameInstance.Model.Floor.IsUnlocked(floor.Order))
                continue;
            if (GameInstance.Model.Placement.GetPlacementIds(CTable.eFurnitureType.Kiosk, floor.Order).Count == 0)
                continue;

            mWaypointBuffer.Clear();
            floor.CollectTriggerWaypoints(Waypoint.eWaypointType.Trigger_Dessert, mWaypointBuffer);
            foreach (var waypoint in mWaypointBuffer)
            {
                if ((GetStand(waypoint)?.Data?.CountOf(mWantedBreadTid) ?? 0) > 0)
                    candidates.Add((waypoint, floor));
            }
        }

        if (candidates.Count == 0)
            return false;
        (stand, group) = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    private static Intaraction_DessertStand GetStand(Waypoint waypoint)
    {
        return waypoint != null ? waypoint.GetComponentInParent<Intaraction_DessertStand>() : null;
    }

    private void GoToStand(Waypoint stand)
    {
        SetStep(eGuestStep.PickBread);
        MoveTo(stand, () =>
        {
            PlayAnimation(CharAnimName.IDLE);
            Wait(BROWSE_SECONDS, () => TakeBread(stand));
        }, OnBreadMissing);
    }

    private void TakeBread(Waypoint standWaypoint)
    {
        var stand = GetStand(standWaypoint);
        if (stand != null && stand.PlacementId >= 0 && GameInstance.Model.Stand.TryTake(stand.PlacementId, mWantedBreadTid))
        {
            HoldBread(stand.PlacementId, mWantedBreadTid);
            Wait(PICK_SECONDS, GoToKiosk);
            return;
        }

        // 다른 손님이 먼저 가져갔으면 같은 층의 다른 진열대를 본다.
        if (TryFindBread(mCurrentGroup, out var other, out _))
            GoToStand(other);
        else
            OnBreadMissing();
    }

    private void OnBreadMissing()
    {
        AskMissingBread();
        GoToCounter();
    }

    private void AskMissingBread()
    {
        Say(Localize.Format("Guest_LookBread", GameInstance.Model.Storage.GetName(mWantedBreadTid)));
    }

    private void GoToKiosk()
    {
        SetStep(eGuestStep.PayBread);
        if (mCurrentGroup != null && mCurrentGroup.TryGetRandomWaypoint(Waypoint.eWaypointCategoryType.Trigger, Waypoint.eWaypointType.Trigger_Kiosk, out var kiosk))
            JoinPaymentLine(kiosk, kiosk.GetComponentInParent<IPaymentFacility>(), OnBreadPaid);
        else
            Wait(RETRY_SECONDS, RetryKiosk);
    }

    // 키오스크를 유저가 들고 있는 동안에는 기다린다(끼임 시간은 그대로 쌓인다).
    private void RetryKiosk()
    {
        float stuck = mStuckSeconds;
        GoToKiosk();
        if (mStep == eGuestStep.PayBread && mPaymentLine == null)
            mStuckSeconds = stuck;
    }

    private void OnBreadPaid()
    {
        PayBread();
        if (IsClosing)
            LeaveStore();
        else
            GoToCounter();
    }

    #endregion

    #region 음료

    // 배운 음료 중 하나를 계절 인기(ICE·HOT)를 곱한 가중치로 고른다. onlyMakeable이면 지금 만들 수 있는 것만. 없으면 0.
    private static int PickDrink(bool onlyMakeable)
    {
        var model = GameInstance.Model.Drink;
        int picked = 0;
        float total = 0f;
        foreach (int tid in GameInstance.Model.RecipeBook.GetDiscoveredTids())
        {
            var row = model.Get(tid)?.Row;
            if (row == null || row.Weight <= 0 || (onlyMakeable && !model.CanMake(tid)))
                continue;

            float weight = row.Weight * GameInstance.Model.Business.GetDrinkPopularityRate(row.DrinkTempType);
            total += weight;
            if (Random.Range(0f, total) < weight)
                picked = tid;
        }
        return picked;
    }

    private void GoToCounter()
    {
        if (IsClosing)
        {
            LeaveStore();
            return;
        }

        SetStep(eGuestStep.OrderDrink);
        if (mCurrentGroup != null && mCurrentGroup.TryGetRandomWaypoint(Waypoint.eWaypointCategoryType.Trigger, Waypoint.eWaypointType.Trigger_Order, out var counter))
            JoinPaymentLine(counter, counter.GetComponentInParent<IPaymentFacility>(), OrderDrink);
        else
            Wait(RETRY_SECONDS, RetryCounter);
    }

    // 계산대를 유저가 들고 있는 동안에는 기다린다(끼임 시간은 그대로 쌓인다).
    private void RetryCounter()
    {
        float stuck = mStuckSeconds;
        GoToCounter();
        if (mStep == eGuestStep.OrderDrink && mPaymentLine == null)
            mStuckSeconds = stuck;
    }

    // 주문과 결제. 고른 음료가 품절이면 다른 음료로 바꾸고, 모두 품절이면 아쉬워하며 나간다. 재료는 이때 줄어든다.
    private void OrderDrink()
    {
        var model = GameInstance.Model.Drink;
        if (mWantedDrinkTid == 0 || !model.CanMake(mWantedDrinkTid))
            mWantedDrinkTid = PickDrink(true);
        if (mWantedDrinkTid == 0 || !model.TryConsumeIngredients(mWantedDrinkTid))
        {
            mIsSoldOut = true;
            Say(Localize.Get("Guest_SoldOut"));
            LeaveStore();
            return;
        }

        GameInstance.Model.Business.SellDrink(mWantedDrinkTid);
        mHasDrink = true;
        LobbyUI?.PlayCoin();
        if (!IsClosing)
            TryReserveTerraceSeat();
        GoToPickup();
    }

    private void GoToPickup()
    {
        SetStep(eGuestStep.WaitDrink);
        LobbyUI?.SetHeadIcon(GetMenuIcon(mWantedDrinkTid));

        mPickupTable = Intaraction_PickupTable.GetOnFloor(mCurrentGroup != null ? mCurrentGroup.Order : 0);
        if (mPickupTable == null)
        {
            // 픽업대가 없는 층(자리가 없어 놓지 못한 경우)은 계산대 앞에서 기다렸다가 받는다.
            Wait(Balance.DrinkTime, TakeDrink);
            return;
        }

        mPickupDrink = mPickupTable.AddOrder(mWantedDrinkTid);
        var spot = mPickupTable.JoinWaiting(this);
        MoveToPoint(spot, CheckPickup, mPickupTable.WaitPoint != null ? mPickupTable.WaitPoint.transform : mPickupTable.transform);
    }

    private void CheckPickup()
    {
        PlayAnimation(CharAnimName.IDLE);
        if (mPickupDrink == null || mPickupTable == null || mPickupDrink.IsDone)
            TakeDrink();
        else
            Wait(PICKUP_CHECK_SECONDS, CheckPickup);
    }

    private void TakeDrink()
    {
        LeavePickup();
        LobbyUI?.ClearHeadIcon();
        LobbyUI?.SetDrinkSprite(GetMenuIcon(mWantedDrinkTid));

        if (mReservedSeat != null && mReservedSeatGroup != null && !IsClosing)
        {
            SetStep(eGuestStep.Terrace);
            var seat = mReservedSeat;
            TravelTo(mReservedSeatGroup, () => MoveTo(seat, SitOnSeat));
            return;
        }
        LeaveStore();
    }

    // 픽업대에서 물러난다. 받지 않은 음료가 남아 있으면 치운다.
    private void LeavePickup()
    {
        if (mPickupTable != null)
        {
            if (mPickupDrink != null)
                mPickupTable.Remove(mPickupDrink);
            mPickupTable.LeaveWaiting(this);
        }
        mPickupTable = null;
        mPickupDrink = null;
    }

    #endregion

    #region 테라스

    // 결제할 때 테라스에 갈지 정하고 좌석을 예약한다. 놓인 좌석 수가 테라스 수용 인원이다.
    private void TryReserveTerraceSeat()
    {
        if (mReservedSeat != null || Random.value >= Balance.TerraceRate)
            return;

        if (GameInstance.WayPoint.TryReserveTerraceSeat(this, out var seat, out var group))
        {
            mReservedSeat = seat;
            mReservedSeatGroup = group;
        }
    }

    // 의자 앞 칸에 도착한 뒤 의자 위로 올라앉아 먹는다. 의자보다 앞에 그려야 엉덩이가 가려지지 않는다.
    private void SitOnSeat()
    {
        if (mReservedSeat != null && !mIsSitting)
        {
            mIsSitting = true;
            SetStandAnchor(mReservedSeat.transform, SEAT_OFFSET);
            mSpriteRenderer.sortingOrder++;
        }
        PlayAnimation(CharAnimName.EAT);
        Wait(Random.Range(mTerraceLingerMinSeconds, mTerraceLingerMaxSeconds), ContinueTerraceVisit);
    }

    // 의자 앞 칸으로 내려온다. 길 찾기는 걸을 수 있는 칸에서 시작해야 한다.
    private void StandUp()
    {
        if (!mIsSitting)
            return;

        mIsSitting = false;
        mSpriteRenderer.sortingOrder--;
        transform.position -= SEAT_OFFSET;
        ClearAnchors();
    }

    // 테라스 가구를 하나 골라 쓴다. 쓸 때마다 더 머물 확률이 줄고, 쓸 가구가 없으면 나간다.
    private void ContinueTerraceVisit()
    {
        StandUp();
        ReleaseTerraceUse();
        if (Random.value < Mathf.Pow(TERRACE_STAY_RATE, mTerraceUseCount) && TryPickTerraceFurniture(out var target))
        {
            mTerraceUseTarget = target;
            mStuckSeconds = 0f;
            MoveTo(target, UseTerraceFurniture, ContinueTerraceVisit);
            return;
        }
        LeaveStore();
    }

    private void UseTerraceFurniture()
    {
        PlayAnimation(CharAnimName.IDLE);
        mTerraceUseCount++;
        mLastTerraceUse = mTerraceUseTarget;
        Wait(Random.Range(TERRACE_USE_MIN_SECONDS, TERRACE_USE_MAX_SECONDS), () =>
        {
            BuyFromTerraceShop();
            ContinueTerraceVisit();
        });
    }

    private void BuyFromTerraceShop()
    {
        var shop = mTerraceUseTarget != null ? mTerraceUseTarget.GetComponentInParent<Intaraction_TerraceShop>() : null;
        if (shop == null || shop.Data == null)
            return;

        int gold = GameInstance.Model.Terrace.Sell(shop.Data.PlacementId, GetTerraceFurnitureType(mTerraceUseTarget));
        if (gold > 0)
            LobbyUI?.PlayCoin();
    }

    // 이 층의 테라스 가구 중 비어 있고 재고가 있는 것. 방금 쓴 가구는 다시 고를 확률이 낮다.
    private bool TryPickTerraceFurniture(out Waypoint result)
    {
        result = null;
        if (mCurrentGroup == null || !mCurrentGroup.IsTerraceZone)
            return false;

        mWaypointBuffer.Clear();
        mCurrentGroup.CollectTriggerWaypoints(Waypoint.eWaypointType.Trigger_TerraceUse, mWaypointBuffer);

        float total = 0f;
        foreach (var waypoint in mWaypointBuffer)
        {
            if (GameInstance.WayPoint.IsWaypointReserved(waypoint))
                continue;
            var shop = waypoint.GetComponentInParent<Intaraction_TerraceShop>();
            if (shop != null && (shop.Data == null || shop.Data.Stock.Value <= 0))
                continue;

            float weight = ReferenceEquals(waypoint, mLastTerraceUse) ? Balance.TerraceRepeatRate : 1f;
            total += weight;
            if (Random.Range(0f, total) < weight)
                result = waypoint;
        }

        return result != null && GameInstance.WayPoint.TryReserveWaypoint(result, this);
    }

    private static CTable.eFurnitureType GetTerraceFurnitureType(Waypoint waypoint)
    {
        var placeable = waypoint != null ? waypoint.GetComponentInParent<PlaceableObject>() : null;
        var row = placeable != null ? GameInstance.Table.Get<CTable.FurnitureRow>(placeable.FurnitureTid) : null;
        return row != null ? row.FurnitureType : CTable.eFurnitureType.Deco;
    }

    private void ReleaseTerraceUse()
    {
        // 철거된 가구(Unity에서 == null)여도 예약표에서 지워지도록 참조 자체로 확인한다.
        if (!ReferenceEquals(mTerraceUseTarget, null) && GameInstance.WayPoint != null)
            GameInstance.WayPoint.ReleaseWaypoint(mTerraceUseTarget, this);
        mTerraceUseTarget = null;
    }

    private void ReleaseTerraceSeat()
    {
        if (!ReferenceEquals(mReservedSeat, null) && GameInstance.WayPoint != null)
            GameInstance.WayPoint.ReleaseTerraceSeat(mReservedSeat, this);
        mReservedSeat = null;
        mReservedSeatGroup = null;
    }

    private void ResetTerraceVisit()
    {
        StandUp();
        ReleaseTerraceUse();
        mLastTerraceUse = null;
        mTerraceUseCount = 0;
    }

    #endregion

    #region 퇴장

    // 1층 출입구로 나간다. 테라스에 있거나 마감이면 지금 층의 출입구로 바로 나간다.
    private void LeaveStore()
    {
        SetStep(eGuestStep.Leave);
        StandUp();
        LeavePaymentLine();
        LeavePickup();
        ReleaseTerraceUse();
        ReleaseTerraceSeat();
        ReturnBread();
        LobbyUI?.ClearHeadIcon();

        bool isHere = IsClosing || (mCurrentGroup != null && mCurrentGroup.IsTerraceZone);
        TravelTo(isHere ? mCurrentGroup : mEntranceGroup, GoToExit);
    }

    private void GoToExit()
    {
        if (mCurrentGroup != null && mCurrentGroup.TryGetRandomWaypoint(Waypoint.eWaypointCategoryType.Exit, Waypoint.eWaypointType.Exit_Min, out var exit))
            MoveTo(exit, DespawnToPool, DespawnToPool);
        else
            DespawnToPool();
    }

    #endregion

    #region 누르기

    public Transform TargetTransform => this != null ? transform : null;
    public Bounds TargetBounds => mSpriteRenderer != null ? mSpriteRenderer.bounds : new Bounds(transform.position, Vector3.one);
    public SpriteRenderer TargetRenderer => mSpriteRenderer;

    public string TargetName
    {
        get
        {
            switch (mStep)
            {
                case eGuestStep.PickBread:
                case eGuestStep.PayBread: return Localize.Get("Guest_NameBread");
                case eGuestStep.OrderDrink: return Localize.Get("Guest_NameOrder");
                case eGuestStep.WaitDrink: return Localize.Get("Guest_NameWait");
                default: return Localize.Get("Guest_Name");
            }
        }
    }

    public bool HasClaim => false;
    public void SetPressed(bool isPressed) { }
    public bool HandleTap() => false;
    public bool BuildCard(WorldCardContent card) => false;
    public WorldCardButton GetBubbleButton() => null;

    public string GetBubbleText()
    {
        var storage = GameInstance.Model.Storage;
        switch (mStep)
        {
            case eGuestStep.PickBread: return Localize.Format("Guest_LookBread", storage.GetName(mWantedBreadTid));
            case eGuestStep.PayBread: return Localize.Format("Guest_PayBread", storage.GetName(mWantedBreadTid));
            case eGuestStep.OrderDrink: return mWantedDrinkTid != 0 ? Localize.Format("Guest_OrderDrink", GameInstance.Model.Drink.GetName(mWantedDrinkTid)) : Localize.Get("Guest_SoldOut");
            case eGuestStep.WaitDrink: return Localize.Get("Guest_WaitDrink");
            case eGuestStep.Terrace:
                if (GetTerraceFurnitureType(mTerraceUseTarget) == CTable.eFurnitureType.FoodStall) return Localize.Get("Guest_GoStall");
                if (GetTerraceFurnitureType(mTerraceUseTarget) == CTable.eFurnitureType.VendingMachine) return Localize.Get("Guest_GoVending");
                return Localize.Get("Guest_Terrace");
            case eGuestStep.Leave: return Localize.Get(mHasDrink ? "Guest_Leave" : mIsSoldOut ? "Guest_SoldOut" : "Guest_LeaveEmpty");
            default: return Localize.Get("Guest_Enter");
        }
    }

    // 스스로 하는 말(찾는 빵이 없음, 모두 품절). 누르지 않아도 말풍선이 뜬다.
    private void Say(string text) => WorldBubbleRequest.Send(this, text);

    #endregion
}
