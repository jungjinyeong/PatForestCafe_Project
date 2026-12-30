using CTable;
using UniRx;
using UnityEngine;

public enum eOvenState
{
    Empty,          // 비어 있음 — 구울 빵을 고르지 않음
    LackProcessed,  // 재료 부족 — 가공품이나 추가 재료가 빵 1개 분량도 없음
    Baking,         // 굽는 중(영업 중에만 진행)
    WaitStorage,    // 완성 대기 — 창고의 그 빵이 가득 차 오븐에서 기다림
}

// 놓인 오븐 한 대(배치 id 기준). 층·칸은 PlacementModel의 배치 기록이 들고 있다.
public class OvenData
{
    public int PlacementId { get; }

    public readonly ReactiveProperty<int> TrayCount = new ReactiveProperty<int>(1);
    // 굽기로 고른 빵(0 = 고르지 않음). 굽는 중에 바꾸면 다음 굽기부터 바뀐다.
    // 추가 재료를 넣었으면 그 조합의 번호(BreadModel)다.
    public readonly ReactiveProperty<int> BreadTid = new ReactiveProperty<int>(0);
    // 한 번에 굽기로 고른 수(1 ~ MaxQuantity).
    public readonly ReactiveProperty<int> Quantity = new ReactiveProperty<int>(1);
    public readonly ReactiveProperty<eOvenState> State = new ReactiveProperty<eOvenState>(eOvenState.Empty);

    // 지금 굽는 빵과 개수. 0이면 굽는 중이 아니다.
    public int BakingTid;
    public int BakingCount;
    public float Progress;

    // 다 구웠지만 창고가 가득 차 못 넣은 빵.
    public int DoneTid;
    public int DoneCount;

    public bool IsBaking => BakingCount > 0;
    public float Ratio => IsBaking && Balance.BakeTime > 0f ? Mathf.Clamp01(Progress / Balance.BakeTime) : 0f;
    public float SecondsLeft => IsBaking ? Mathf.Max(0f, Balance.BakeTime - Progress) : 0f;
    // 한 번에 구울 수 있는 최대 수.
    public int MaxQuantity => TrayCount.Value * Balance.BreadPerTray;

    // 고른 빵의 표 행(추가 재료를 뺀 원래 빵).
    public DessertRow Bread => GameInstance.Model.Bread.GetRow(BreadTid.Value);

    public OvenData(int placementId)
    {
        PlacementId = placementId;
        Quantity.Value = MaxQuantity;
    }

    public void Dispose()
    {
        TrayCount.Dispose();
        BreadTid.Dispose();
        Quantity.Dispose();
        State.Dispose();
    }
}
