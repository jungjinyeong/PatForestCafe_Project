using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;
using UnityEngine;

// 조리실. 시설마다 직원 한 명이 원재료를 가공품으로 바꾼다. 게임을 켜 둔 동안 영업 상태와 관계없이 돌아간다.
public class KitchenModel : IModelBase
{
    private readonly List<KitchenFacilityData> mFacilities = new List<KitchenFacilityData>();
    public IReadOnlyList<KitchenFacilityData> Facilities => mFacilities;

    // 창고에 들어간 순간(화면의 +n 표시).
    public IObservable<(KitchenFacilityData facility, int tid, int count)> Produced => mProduced;
    private readonly Subject<(KitchenFacilityData facility, int tid, int count)> mProduced = new Subject<(KitchenFacilityData facility, int tid, int count)>();

    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init()
    {
        mFacilities.Clear();
        var table = GameInstance.Table.GetTable<KitchenFacilityRow>();
        if (table == null)
            return;
        foreach (var row in table.All.Values.OrderBy(r => r.Tid))
            mFacilities.Add(new KitchenFacilityData(row));
    }

    public KitchenFacilityData Get(int tid) => mFacilities.Find(f => f.Tid == tid);
    public KitchenFacilityData GetByPost(eStaffPost post) => mFacilities.Find(f => f.Post == post);
    public KitchenFacilityData GetByFurniture(int furnitureTid) => mFacilities.Find(f => f.Row.FurnitureTid == furnitureTid);

    // 이 가공품을 만드는 시설(없으면 null).
    public KitchenFacilityData GetMaker(int productTid)
    {
        var process = GameInstance.Table.Get<ProcessRow>(productTid);
        return process != null ? Get(process.FacilityTid) : null;
    }

    public static List<ProcessRow> GetProducts(int facilityTid)
    {
        var table = GameInstance.Table?.GetTable<ProcessRow>();
        return table == null ? new List<ProcessRow>() : table.All.Values.Where(r => r.FacilityTid == facilityTid).OrderBy(r => r.Tid).ToList();
    }

    #region 진행

    public void Tick(float dt)
    {
        foreach (var facility in mFacilities)
        {
            if (facility.IsUnlocked.Value)
                TickFacility(facility, dt);
        }
    }

    private void TickFacility(KitchenFacilityData facility, float dt)
    {
        var worker = GameInstance.Model.Staff.GetWorker(facility.Post);
        if (worker == null)
        {
            facility.State.Value = eKitchenState.NoStaff;
            return;
        }

        float left = dt;
        while (true)
        {
            if (facility.IsWorking)
            {
                facility.State.Value = eKitchenState.Processing;
                facility.Progress += left;
                if (facility.Progress < Balance.ProcessTime)
                    return;

                left = facility.Progress - Balance.ProcessTime;
                CompleteBatch(facility);
            }

            // 곧 자리를 옮길 직원은 하던 것만 마치고 새로 시작하지 않는다(StaffModel이 이동시킨다).
            if (GameInstance.Model.Staff.IsMovePending(facility.Post))
                return;

            if (!TryStartBatch(facility, worker.Level.Value))
                return;
        }
    }

    private void CompleteBatch(KitchenFacilityData facility)
    {
        int added = GameInstance.Model.Storage.Add(facility.BatchTid, facility.BatchCount);
        facility.LastTid = facility.BatchTid;
        facility.LastYield = facility.BatchCount;
        facility.BatchTid = 0;
        facility.BatchCount = 0;
        facility.Progress = 0f;

        // 누르지 않아도 여러 번 쌓이지 않는다.
        if (GameInstance.Time.PlayTime >= facility.BonusReadyAt)
            facility.IsBonusPending.Value = true;

        if (added > 0)
            mProduced.OnNext((facility, facility.LastTid, added));
    }

    // 재고 < 목표이고, 원재료를 남길 수량만큼 남기고도 만들 수 있으면 시작한다. 원재료는 시작할 때 쓴다.
    private bool TryStartBatch(KitchenFacilityData facility, int workerLevel)
    {
        var storage = GameInstance.Model.Storage;
        int productTid = facility.ProductTid.Value;
        var process = GameInstance.Table.Get<ProcessRow>(productTid);
        if (process == null)
        {
            facility.State.Value = eKitchenState.TargetReached;
            return false;
        }

        if (storage.GetCount(productTid) >= facility.TargetStock.Value || storage.IsFull(productTid))
        {
            facility.State.Value = eKitchenState.TargetReached;
            return false;
        }

        int count = Mathf.Max(1, workerLevel);
        facility.LackTid = 0;
        for (int i = 0; i < process.RawTids.Count; i++)
        {
            int need = GetRawCount(process, i);
            int usable = Mathf.Max(0, storage.GetCount(process.RawTids[i]) - Balance.RawReserve);
            int possible = usable / need;
            if (possible < 1 && facility.LackTid == 0)
                facility.LackTid = process.RawTids[i];
            count = Mathf.Min(count, possible);
        }

        if (count < 1)
        {
            facility.State.Value = eKitchenState.LackRaw;
            return false;
        }

        for (int i = 0; i < process.RawTids.Count; i++)
            storage.TryConsume(process.RawTids[i], GetRawCount(process, i) * count);

        facility.BatchTid = productTid;
        facility.BatchCount = count;
        facility.Progress = 0f;
        facility.State.Value = eKitchenState.Processing;
        return true;
    }

    public static int GetRawCount(ProcessRow process, int index) =>
        index < process.RawCounts.Count ? Mathf.Max(1, process.RawCounts[index]) : 1;

    // 만들 수 있는 양을 정하는 원재료(필요한 수에 비해 재고가 가장 적은 것). 카드에서 대표로 보여 준다.
    public static int GetScarceRaw(ProcessRow process)
    {
        if (process == null || process.RawTids.Count == 0)
            return 0;

        int index = Enumerable.Range(0, process.RawTids.Count)
            .OrderBy(i => GameInstance.Model.Storage.GetCount(process.RawTids[i]) / GetRawCount(process, i)).First();
        return process.RawTids[index];
    }

    #endregion

    #region 조작

    public void SetProduct(KitchenFacilityData facility, int productTid)
    {
        var process = GameInstance.Table.Get<ProcessRow>(productTid);
        if (facility == null || process == null || process.FacilityTid != facility.Tid || facility.ProductTid.Value == productTid)
            return;

        facility.ProductTid.Value = productTid;
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
    }

    public void SetTarget(KitchenFacilityData facility, int target)
    {
        if (facility == null)
            return;
        facility.TargetStock.Value = Mathf.Clamp(target, 0, Balance.StorageMax);
        mChanged.OnNext(Unit.Default);
    }

    // 가공이 끝난 시설을 누르면 같은 양을 한 번 더 받는다(원재료를 쓰지 않음). 들어간 수를 돌려준다.
    public int ClaimBonus(KitchenFacilityData facility)
    {
        if (facility == null || !facility.IsBonusPending.Value || facility.LastTid == 0 || GameInstance.Model.Storage.IsFull(facility.LastTid))
            return 0;

        facility.IsBonusPending.Value = false;
        facility.BonusReadyAt = GameInstance.Time.PlayTime + Balance.BonusCooldown;
        int added = GameInstance.Model.Storage.Add(facility.LastTid, facility.LastYield);
        if (added > 0)
            mProduced.OnNext((facility, facility.LastTid, added));
        return added;
    }

    #endregion

    #region 해금

    public int UnlockedCount => mFacilities.Count(f => f.IsUnlocked.Value);

    // 다음 시설을 열 수 있는 단계(n번째 시설 = Stage.csv FacilityMax ≥ n인 첫 단계). 없으면 0.
    public int GetNextUnlockStage()
    {
        int next = UnlockedCount + 1;
        foreach (var stage in CafeModel.GetStages())
        {
            if (next <= stage.FacilityMax)
                return stage.Tid;
        }
        return 0;
    }

    public long GetNextUnlockCost() => CafeModel.GetStageRow(GetNextUnlockStage())?.FacilityCost ?? 0;

    public bool TryUnlock(KitchenFacilityData facility)
    {
        int stage = GetNextUnlockStage();
        if (facility == null || facility.IsUnlocked.Value || stage == 0 || stage > GameInstance.Model.Cafe.Stage.Value)
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(GetNextUnlockCost()))
            return false;

        facility.IsUnlocked.Value = true;
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        foreach (var f in mFacilities)
        {
            data.Kitchens.Add(new KitchenSaveEntry
            {
                Tid = f.Tid,
                IsUnlocked = f.IsUnlocked.Value,
                ProductTid = f.ProductTid.Value,
                TargetStock = f.TargetStock.Value,
                BatchTid = f.BatchTid,
                BatchCount = f.BatchCount,
                Progress = f.Progress,
                LastTid = f.LastTid,
                LastYield = f.LastYield,
                IsBonusPending = f.IsBonusPending.Value,
                BonusReadyAt = f.BonusReadyAt,
            });
        }
    }

    public void ReadSave(SaveData data)
    {
        foreach (var entry in data.Kitchens)
        {
            var f = Get(entry.Tid);
            if (f == null)
                continue;

            f.IsUnlocked.Value |= entry.IsUnlocked;
            var process = GameInstance.Table.Get<ProcessRow>(entry.ProductTid);
            if (process != null && process.FacilityTid == f.Tid)
                f.ProductTid.Value = entry.ProductTid;
            f.TargetStock.Value = Mathf.Clamp(entry.TargetStock, 0, Balance.StorageMax);
            f.BatchTid = entry.BatchTid;
            f.BatchCount = GameInstance.Table.Get<ProcessRow>(entry.BatchTid) != null ? Mathf.Max(0, entry.BatchCount) : 0;
            f.Progress = Mathf.Max(0f, entry.Progress);
            f.LastTid = entry.LastTid;
            f.LastYield = Mathf.Max(0, entry.LastYield);
            f.IsBonusPending.Value = entry.IsBonusPending && f.LastYield > 0;
            f.BonusReadyAt = entry.BonusReadyAt;
        }
    }

    #endregion

    public void Dispose()
    {
        foreach (var facility in mFacilities)
            facility.Dispose();
        mFacilities.Clear();
        mProduced.Dispose();
        mChanged.Dispose();
    }
}
