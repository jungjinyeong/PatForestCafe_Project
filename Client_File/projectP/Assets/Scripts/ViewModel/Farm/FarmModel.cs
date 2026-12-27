using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 밭과 목장. 슬롯마다 심은 재료(또는 동물)가 주기마다 자라 창고에 들어간다. 게임을 켜 둔 동안 영업 상태와 관계없이 돌아간다.
// 무엇을 키울지는 태블릿에서 똘이에게 문자로 정하고, 수확은 배정한 직원이 한다(직원이 없으면 직접 눌러 거둔다).
public partial class FarmModel : IModelBase
{
    public const int SLOT_COUNT = 6;
    public const int SLOTS_PER_STAFF = 2;

    private readonly List<FarmSlotData> mFarmSlots = new List<FarmSlotData>();
    private readonly List<FarmSlotData> mRanchSlots = new List<FarmSlotData>();
    // 한 번 산 씨앗·동물은 계속 쓴다.
    private readonly HashSet<int> mUnlockedSeeds = new HashSet<int>();

    public IReadOnlyList<FarmSlotData> FarmSlots => mFarmSlots;
    public IReadOnlyList<FarmSlotData> RanchSlots => mRanchSlots;
    public IEnumerable<int> UnlockedSeeds => mUnlockedSeeds;

    // 창고에 들어간 순간(화면의 +n 표시). 값 = (슬롯, 재료 Tid, 들어간 수).
    public IObservable<(FarmSlotData slot, int tid, int count)> Harvested => mHarvested;
    private readonly Subject<(FarmSlotData slot, int tid, int count)> mHarvested = new Subject<(FarmSlotData slot, int tid, int count)>();

    // 슬롯이 열리거나 씨앗을 사는 등 목록이 바뀌었을 때(태블릿·상점 갱신).
    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init()
    {
        mFarmSlots.Clear();
        mRanchSlots.Clear();
        for (int i = 1; i <= SLOT_COUNT; i++)
        {
            mFarmSlots.Add(new FarmSlotData(eIngredientPlace.Farm, i));
            mRanchSlots.Add(new FarmSlotData(eIngredientPlace.Ranch, i));
        }

        mUnlockedSeeds.Clear();
        foreach (var row in GetSeedRows(eIngredientPlace.Farm).Concat(GetSeedRows(eIngredientPlace.Ranch)))
        {
            if (row.IsDefaultSeed)
                mUnlockedSeeds.Add(row.Tid);
        }

        EnsureBaseSlots();
    }

    public void Dispose()
    {
        foreach (var slot in mFarmSlots.Concat(mRanchSlots))
            slot.Dispose();
        mFarmSlots.Clear();
        mRanchSlots.Clear();
        mUnlockedSeeds.Clear();
        mHarvested.Dispose();
        mChanged.Dispose();
    }
}
