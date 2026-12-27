using CTable;
using UniRx;
using UnityEngine;

public enum eFarmSlotState
{
    Empty,      // 비어 있음 — 심은 것이 없음
    Growing,    // 생산 중 — 직원이 없어도 자란다
    Ready,      // 수확 대기 — 다 자랐지만 직원이 없음. 누르거나 직원이 오면 들어온다
    Paused,     // 일시 정지 — 창고의 이 재료가 가득 참. 진행 시간은 그대로 둔다
}

// 밭·목장 슬롯 한 칸. 시간은 모두 누적 실행 시간(TimeManager.PlayTime) 기준이라 기기 시각과 관계없다.
public class FarmSlotData
{
    public eIngredientPlace Place { get; }
    // 1부터 센다("밭 1번").
    public int Index { get; }

    public readonly ReactiveProperty<bool> IsUnlocked = new ReactiveProperty<bool>(false);
    public readonly ReactiveProperty<int> ItemTid = new ReactiveProperty<int>(0);
    public readonly ReactiveProperty<eFarmSlotState> State = new ReactiveProperty<eFarmSlotState>(eFarmSlotState.Empty);

    // 이번 주기에서 자란 시간(초 / 돌보는 동안은 배속으로 쌓인다).
    public float Progress;
    public double CareEndAt;
    public double CareReadyAt;

    public IngredientRow Row => ItemTid.Value != 0 ? GameInstance.Table.Get<IngredientRow>(ItemTid.Value) : null;
    public float Cycle => Row != null ? Balance.GetCycle(Row.CropKind) : 0f;
    public int BaseYield => Row != null ? Balance.GetYield(Row.CropKind) : 0;
    public float Ratio => Cycle > 0f ? Mathf.Clamp01(Progress / Cycle) : 0f;

    // 직원 한 명이 맡는 두 칸 묶음(1,2번 = 1 / 3,4번 = 2 / 5,6번 = 3).
    public int PairIndex => (Index + 1) / 2;
    public eStaffPost Post => StaffModel.GetFarmPost(Place, PairIndex);

    public float CareLeft => Mathf.Max(0f, (float)(CareEndAt - GameInstance.Time.PlayTime));
    public float CareCooldownLeft => Mathf.Max(0f, (float)(CareReadyAt - GameInstance.Time.PlayTime));
    public bool IsCaring => CareLeft > 0f;

    // 지금 속도로 다 자랄 때까지 남은 시간(초). 돌보기가 중간에 끝나면 앞부분만 배속으로 계산한다.
    public float SecondsLeft
    {
        get
        {
            float left = Mathf.Max(0f, Cycle - Progress);
            float careLeft = CareLeft;
            float careWork = careLeft * Balance.CareSpeed;
            return careWork >= left ? left / Balance.CareSpeed : careLeft + (left - careWork);
        }
    }

    public FarmSlotData(eIngredientPlace place, int index)
    {
        Place = place;
        Index = index;
    }

    public void Dispose()
    {
        IsUnlocked.Dispose();
        ItemTid.Dispose();
        State.Dispose();
    }
}
