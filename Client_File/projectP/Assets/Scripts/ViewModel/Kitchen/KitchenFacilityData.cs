using CTable;
using UniRx;
using UnityEngine;

public enum eKitchenState
{
    NoStaff,        // 배정된 직원이 없음
    TargetReached,  // 재고가 목표에 닿아 쉼
    LackRaw,        // 남길 수량을 빼면 원재료가 모자람
    Processing,     // 가공 중
}

// 조리실 가공 시설 하나(버터·크림 공방, 치즈공방, 맷돌 공방).
public class KitchenFacilityData
{
    public KitchenFacilityRow Row { get; }
    public int Tid => Row.Tid;
    public eStaffPost Post => StaffModel.GetKitchenPost(Tid);

    public readonly ReactiveProperty<bool> IsUnlocked = new ReactiveProperty<bool>(false);
    // 만들기로 고른 가공품. 가공 중에 바꾸면 이번 것이 끝난 뒤 바뀐다.
    public readonly ReactiveProperty<int> ProductTid = new ReactiveProperty<int>(0);
    public readonly ReactiveProperty<int> TargetStock = new ReactiveProperty<int>(0);
    public readonly ReactiveProperty<eKitchenState> State = new ReactiveProperty<eKitchenState>(eKitchenState.NoStaff);
    public readonly ReactiveProperty<bool> IsBonusPending = new ReactiveProperty<bool>(false);

    // 지금 만드는 묶음. BatchCount가 0이면 가공 중이 아니다.
    public int BatchTid;
    public int BatchCount;
    public float Progress;

    // 마지막으로 끝난 묶음(보너스로 한 번 더 받는 양).
    public int LastTid;
    public int LastYield;
    public double BonusReadyAt;

    // 원재료가 모자라 멈췄을 때 모자란 재료(카드·말풍선 표시).
    public int LackTid;

    public bool IsWorking => BatchCount > 0;
    public float Ratio => IsWorking && Balance.ProcessTime > 0f ? Mathf.Clamp01(Progress / Balance.ProcessTime) : 0f;
    public float SecondsLeft => IsWorking ? Mathf.Max(0f, Balance.ProcessTime - Progress) : 0f;

    public KitchenFacilityData(KitchenFacilityRow row)
    {
        Row = row;
        IsUnlocked.Value = row.IsDefaultOpen;
        ProductTid.Value = row.DefaultProductTid;
        TargetStock.Value = Balance.TargetDefault;
    }

    public void Dispose()
    {
        IsUnlocked.Dispose();
        ProductTid.Dispose();
        TargetStock.Dispose();
        State.Dispose();
        IsBonusPending.Dispose();
    }
}
