using Extension;
using UnityEngine;

// 결제 줄 서기와 손에 든 물건(고른 빵, 받은 음료).
public partial class CharNpc
{
    // 줄이 꽉 찼을 때 자리를 다시 확인하는 간격.
    private const float LINE_RECHECK_SECONDS = 1f;
    // 시설 앞에서 결제가 이 시간 안에 끝나지 않으면(시설이 사라짐 등) 포기한다.
    private const float SERVICE_TIMEOUT_SECONDS = 20f;

    private int mBreadTid;
    private int mBreadStandId = -1;
    private bool mIsBreadPaid;
    private bool mHasDrink;
    private bool mIsSoldOut;

    private ServiceLine mPaymentLine;
    private Waypoint mPaymentFront;
    private IPaymentFacility mPaymentFacility;
    private System.Action mOnPaid;
    private bool mIsWaitingForLine;

    // 진열대에서 골랐지만 아직 결제하지 않은 빵(저장할 때 창고로 돌려놓을 몫).
    public int UnpaidBreadTid => HasUnpaidBread ? mBreadTid : 0;
    private bool HasUnpaidBread => mBreadTid != 0 && !mIsBreadPaid;

    #region 산 물건

    private void HoldBread(int standId, int breadTid)
    {
        mBreadTid = breadTid;
        mBreadStandId = standId;
        mIsBreadPaid = false;
        LobbyUI?.SetHeadIcon(GetMenuIcon(breadTid));
    }

    private void PayBread()
    {
        mIsBreadPaid = true;
        GameInstance.Model.Business.SellBread(mBreadTid);
        LobbyUI?.ClearHeadIcon();
        LobbyUI?.SetBreadSprite(GetMenuIcon(mBreadTid));
        LobbyUI?.PlayCoin();
    }

    // 결제하지 않은 빵을 진열대(치워졌으면 창고)로 돌려놓는다.
    private void ReturnBread()
    {
        if (!HasUnpaidBread)
            return;

        GameInstance.Model.Stand.Return(mBreadStandId, mBreadTid);
        mBreadTid = 0;
        mBreadStandId = -1;
        LobbyUI?.ClearHeadIcon();
    }

    private void ResetPurchase()
    {
        mBreadTid = 0;
        mBreadStandId = -1;
        mIsBreadPaid = false;
        mHasDrink = false;
        mIsSoldOut = false;
        LobbyUI?.ClearAll();
    }

    private static Sprite GetMenuIcon(int menuTid)
    {
        var row = GameInstance.Table.Get<CTable.MenuItemRow>(GameInstance.Model.Bread.GetBaseTid(menuTid));
        return row != null ? ExtensionUI.GetAtlasSprite(row.Atlas, row.Icon) : null;
    }

    #endregion

    #region 결제 줄

    // 결제 줄에 선다. 자리가 있으면 받은 칸으로 가고(0번 칸 = 시설 앞이면 도착해서 결제), 꽉 찼으면 근처에서 기다린다.
    private void JoinPaymentLine(Waypoint front, IPaymentFacility facility, System.Action onPaid)
    {
        if (!IsFacilityAlive(facility) || front == null)
        {
            LeaveStore();
            return;
        }

        var line = facility.GetLine(front);
        if (line.TryJoin(this, Guarded<int>(GoToLineSlot), out int slot))
        {
            mPaymentLine = line;
            mPaymentFront = front;
            mPaymentFacility = facility;
            mOnPaid = onPaid;
            mIsWaitingForLine = false;
            GoToLineSlot(slot);
            return;
        }

        WaitForLineRoom(front, facility, onPaid);
    }

    // 0번 칸이면 시설 앞으로 가서 결제를 시작하고, 아니면 대기 칸에 서서 기다린다(앞 손님이 빠지면 ServiceLine이 다시 부른다).
    private void GoToLineSlot(int slot)
    {
        if (mPaymentLine == null)
            return;

        if (slot == 0)
        {
            MoveTo(mPaymentFront, BeginServiceAtFront);
            return;
        }

        MoveToPoint(mPaymentLine.GetSlotPosition(slot), () => PlayAnimation(CharAnimName.IDLE),
            mPaymentFront != null ? mPaymentFront.transform : null);
    }

    private void BeginServiceAtFront()
    {
        PlayAnimation(CharAnimName.IDLE);

        var facility = mPaymentFacility;
        var onPaid = mOnPaid;
        if (!IsFacilityAlive(facility))
        {
            RejoinPaymentLine();
            return;
        }

        facility.BeginService(Guarded(() =>
        {
            StopWait();
            LeavePaymentLine();
            onPaid?.Invoke();
        }), MakeVisitGuard());

        Wait(SERVICE_TIMEOUT_SECONDS, LeaveStore);
    }

    // 서 있던 줄의 시설이 없어졌을 때(테마를 바꾸거나 치움): 같은 층의 같은 시설을 다시 찾아가 줄을 선다.
    private void RejoinPaymentLine()
    {
        StopWait();
        LeavePaymentLine();
        if (mStep == eGuestStep.PayBread)
            GoToKiosk();
        else
            GoToCounter();
    }

    // 파괴된 시설(Unity 오브젝트)은 인터페이스 참조로는 null로 보이지 않아 따로 확인한다.
    private static bool IsFacilityAlive(IPaymentFacility facility)
    {
        if (facility is Object unityObject)
            return unityObject != null;
        return facility != null;
    }

    // 줄이 꽉 찼을 때: 근처에서 기다리며 1초마다 자리를 확인한다. 너무 오래 기다리면 끼임 검사(PickupStuckTime)가 내보낸다.
    private void WaitForLineRoom(Waypoint front, IPaymentFacility facility, System.Action onPaid)
    {
        if (!mIsWaitingForLine)
        {
            mIsWaitingForLine = true;
            MoveToPoint(facility.GetLine(front).GetOverflowPosition(), () => PlayAnimation(CharAnimName.IDLE), front.transform);
        }

        // MoveToPoint가 대기 타이머를 지우므로 이동을 시작한 뒤에 타이머를 건다.
        Wait(LINE_RECHECK_SECONDS, () =>
        {
            if (!IsFacilityAlive(facility) || front == null)
                RejoinPaymentLine();
            else if (IsClosing && !HasUnpaidBread)
                LeaveStore();
            else
                JoinPaymentLine(front, facility, onPaid);
        });
    }

    private void LeavePaymentLine()
    {
        mPaymentLine?.Leave(this);
        mPaymentLine = null;
        mPaymentFront = null;
        mPaymentFacility = null;
        mOnPaid = null;
        mIsWaitingForLine = false;
    }

    #endregion
}
