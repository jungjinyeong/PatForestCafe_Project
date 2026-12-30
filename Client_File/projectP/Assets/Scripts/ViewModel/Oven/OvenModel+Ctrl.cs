using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;
using UnityEngine;

public partial class OvenModel
{
    #region 놓기·치우기

    // 오븐 가구가 놓이거나 세이브에서 복원될 때(Intaraction_Oven).
    public OvenData Attach(int placementId)
    {
        if (mOvens.TryGetValue(placementId, out var oven))
            return oven;

        oven = new OvenData(placementId);
        if (mStoredOvens.Count > 0)
        {
            // 되돌리기로 돌아온 오븐이면 치우기 전의 그 오븐을, 아니면 트레이가 가장 많은 오븐을 이어 쓴다.
            var stored = mStoredOvens.OrderByDescending(s => s.PlacementId == placementId).ThenByDescending(s => s.TrayCount).First();
            mStoredOvens.Remove(stored);
            oven.TrayCount.Value = stored.TrayCount;
            oven.BreadTid.Value = stored.BreadTid;
            oven.Quantity.Value = ClampQuantity(oven, stored.Quantity);
        }
        mOvens[placementId] = oven;
        RefreshIdleState(oven);
        mChanged.OnNext(Unit.Default);
        return oven;
    }

    // 오븐을 보관함으로 치울 때.
    public void Detach(int placementId)
    {
        if (!mOvens.TryGetValue(placementId, out var oven))
            return;

        mOvens.Remove(placementId);
        Store(oven);
        mChanged.OnNext(Unit.Default);
    }

    // 트레이 업그레이드와 고른 빵은 남겨 두고, 오븐에서 기다리던 빵은 창고로 옮긴다.
    // 배치 초기화·되돌리기처럼 굽던 중에 치워지면 넣었던 재료를 돌려준다.
    private void Store(OvenData oven)
    {
        var storage = GameInstance.Model.Storage;
        if (oven.DoneCount > 0)
            storage.Return(oven.DoneTid, oven.DoneCount);
        var bread = GameInstance.Model.Bread;
        var baking = oven.IsBaking ? bread.GetRow(oven.BakingTid) : null;
        if (baking != null)
        {
            foreach (var need in BreadModel.GetNeeds(baking, bread.GetExtras(oven.BakingTid)))
                storage.Return(need.Key, need.Value * oven.BakingCount);
        }

        mStoredOvens.Add(new StoredOven
        {
            PlacementId = oven.PlacementId, TrayCount = oven.TrayCount.Value, BreadTid = oven.BreadTid.Value, Quantity = oven.Quantity.Value,
        });
        oven.Dispose();
    }

    // 굽는 중이거나 다 된 빵이 남아 있으면 옮기거나 치울 수 없다.
    public bool IsMovable(int placementId)
    {
        var oven = Get(placementId);
        return oven == null || (!oven.IsBaking && oven.DoneCount == 0);
    }

    #endregion

    #region 진행

    // 영업 중에만 부른다.
    public void Tick(float dt)
    {
        foreach (var oven in mOvens.Values)
            TickOven(oven, dt);
    }

    private void TickOven(OvenData oven, float dt)
    {
        float left = dt;
        while (true)
        {
            if (oven.DoneCount > 0 && !TryStoreDone(oven))
            {
                oven.State.Value = eOvenState.WaitStorage;
                return;
            }

            if (oven.IsBaking)
            {
                oven.State.Value = eOvenState.Baking;
                oven.Progress += left;
                if (oven.Progress < Balance.BakeTime)
                    return;

                left = oven.Progress - Balance.BakeTime;
                oven.DoneTid = oven.BakingTid;
                oven.DoneCount = oven.BakingCount;
                oven.BakingTid = 0;
                oven.BakingCount = 0;
                oven.Progress = 0f;
                mBaked.OnNext((oven, oven.DoneTid, oven.DoneCount));
                continue;
            }

            if (!TryStartBake(oven))
                return;
        }
    }

    // 들어갈 만큼만 넣는다. 모두 들어가면 true.
    private static bool TryStoreDone(OvenData oven)
    {
        oven.DoneCount -= GameInstance.Model.Storage.Add(oven.DoneTid, oven.DoneCount);
        if (oven.DoneCount > 0)
            return false;

        oven.DoneTid = 0;
        return true;
    }

    // 고른 수만큼 굽고, 재료가 모자라면 되는 만큼만 굽는다. 재료는 시작할 때 쓴다.
    private static bool TryStartBake(OvenData oven)
    {
        var bread = oven.Bread;
        if (bread == null)
        {
            oven.State.Value = eOvenState.Empty;
            return false;
        }

        var extras = GameInstance.Model.Bread.GetExtras(oven.BreadTid.Value);
        int count = Mathf.Min(oven.Quantity.Value, BreadModel.GetMakeableCount(bread, extras));
        if (count < 1)
        {
            oven.State.Value = eOvenState.LackProcessed;
            return false;
        }

        GameInstance.Model.Storage.TryConsume(BreadModel.GetNeeds(bread, extras).ToDictionary(n => n.Key, n => n.Value * count));
        oven.BakingTid = oven.BreadTid.Value;
        oven.BakingCount = count;
        oven.Progress = 0f;
        oven.State.Value = eOvenState.Baking;
        return true;
    }

    // 고른 빵 1개를 만들기에도 모자란 첫 재료. 없으면 0.
    public static int GetLackTid(OvenData oven)
    {
        var bread = oven.Bread;
        return bread == null ? 0 : BreadModel.GetNeeds(bread, GameInstance.Model.Bread.GetExtras(oven.BreadTid.Value))
            .FirstOrDefault(n => !GameInstance.Model.Storage.HasEnough(n.Key, n.Value)).Key;
    }

    // 영업 중이 아닐 때도 카드에 보이는 상태를 맞춘다(빵을 고르거나 가공품이 들어온 직후).
    public void RefreshIdleState(OvenData oven)
    {
        if (oven == null || oven.IsBaking || oven.DoneCount > 0)
            return;

        oven.State.Value = oven.Bread == null ? eOvenState.Empty
            : GetLackTid(oven) == 0 ? eOvenState.Baking
            : eOvenState.LackProcessed;
    }

    public void RefreshIdleStates()
    {
        foreach (var oven in mOvens.Values)
            RefreshIdleState(oven);
    }

    #endregion

    #region 조작

    // extras: 추가 재료 Tid. quantity: 한 번에 굽는 수.
    public bool SetBread(OvenData oven, int baseTid, IReadOnlyCollection<int> extras, int quantity)
    {
        var bread = GameInstance.Table.Get<DessertRow>(baseTid);
        if (oven == null || bread == null || !GameInstance.Model.RecipeBook.IsDiscovered(baseTid))
            return false;
        if (extras.Count > Balance.BreadExtraMax || extras.Except(BreadModel.GetUsableExtras(bread).Select(e => e.Tid)).Any())
            return false;

        oven.BreadTid.Value = GameInstance.Model.Bread.GetOrCreate(baseTid, extras);
        oven.Quantity.Value = ClampQuantity(oven, quantity);
        RefreshIdleState(oven);
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    public static int TrayLimit => CafeModel.GetStages().Select(s => s.TrayMax).DefaultIfEmpty(1).Max();

    // trayCount번째 트레이를 열 수 있는 단계(Stage.csv TrayMax). 없으면 0.
    public static int GetTrayStage(int trayCount) => CafeModel.GetStages().FirstOrDefault(s => s.TrayMax >= trayCount)?.Tid ?? 0;

    public static long GetTrayCost(int trayCount) => CafeModel.GetStageRow(GetTrayStage(trayCount))?.TrayCost ?? 0;

    public bool CanUpgradeTray(OvenData oven)
    {
        if (oven == null || oven.TrayCount.Value >= TrayLimit)
            return false;
        int stage = GetTrayStage(oven.TrayCount.Value + 1);
        return stage > 0 && stage <= GameInstance.Model.Cafe.Stage.Value;
    }

    public bool TryUpgradeTray(OvenData oven)
    {
        if (!CanUpgradeTray(oven) || !GameInstance.Model.Item.TrySpendGold(GetTrayCost(oven.TrayCount.Value + 1)))
            return false;

        // 최대로 굽던 오븐은 늘어난 최대로 이어서 굽는다.
        bool isMax = oven.Quantity.Value >= oven.MaxQuantity;
        oven.TrayCount.Value++;
        if (isMax)
            oven.Quantity.Value = oven.MaxQuantity;
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    // 오븐 최대 수를 한 대 늘릴 수 있는 단계. 다 늘렸으면 0.
    public int GetNextOvenStage() => CafeModel.GetStages().FirstOrDefault(s => s.OvenMax >= mOvenMax.Value + 1)?.Tid ?? 0;

    public long GetNextOvenCost() => CafeModel.GetStageRow(GetNextOvenStage())?.OvenCost ?? 0;

    // 한 대 늘리면 놓을 오븐도 함께 온다(배치 화면의 가진 가구에 들어간다).
    public bool TryBuyOven()
    {
        int stage = GetNextOvenStage();
        if (stage == 0 || stage > GameInstance.Model.Cafe.Stage.Value || !GameInstance.Model.Item.TrySpendGold(GetNextOvenCost()))
            return false;

        mOvenMax.Value++;
        GameInstance.Model.Placement.GrantDefaultOven();
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        data.OvenMax = mOvenMax.Value;
        foreach (var stored in mStoredOvens)
            data.StoredOvens.Add(new OvenSaveEntry { PlacementId = -1, TrayCount = stored.TrayCount, BreadTid = stored.BreadTid, Quantity = stored.Quantity });
        foreach (var oven in mOvens.Values)
        {
            data.Ovens.Add(new OvenSaveEntry
            {
                PlacementId = oven.PlacementId,
                TrayCount = oven.TrayCount.Value,
                BreadTid = oven.BreadTid.Value,
                BakingTid = oven.BakingTid,
                BakingCount = oven.BakingCount,
                Progress = oven.Progress,
                DoneTid = oven.DoneTid,
                DoneCount = oven.DoneCount,
                Quantity = oven.Quantity.Value,
            });
        }
    }

    // v5 이전 세이브는 층마다 오븐이 있었다. 이미 가진 수만큼은 계속 놓을 수 있게 한다.
    public void RestoreLegacyMax(int placedCount) => mOvenMax.Value = Mathf.Max(mOvenMax.Value, placedCount);

    // 배치 기록이 먼저 복원돼 있어야 한다. 배치가 지워진 오븐(층 모양이 바뀐 세이브)은 보관함으로 돌린다.
    public void ReadSave(SaveData data)
    {
        mOvenMax.Value = Mathf.Max(mOvenMax.Value, data.OvenMax);
        mStoredOvens.Clear();
        foreach (var entry in data.StoredOvens)
            mStoredOvens.Add(new StoredOven { PlacementId = -1, TrayCount = ClampTrayCount(entry.TrayCount), BreadTid = GetSavedBread(entry.BreadTid), Quantity = entry.Quantity });

        var placedIds = new HashSet<int>(GameInstance.Model.Placement.GetAllPlacements().Select(p => p.Key));
        foreach (var entry in data.Ovens)
        {
            if (mOvens.ContainsKey(entry.PlacementId))
                continue;

            bool isPlaced = placedIds.Contains(entry.PlacementId);
            var oven = new OvenData(isPlaced ? entry.PlacementId : -1);
            oven.TrayCount.Value = ClampTrayCount(entry.TrayCount);
            oven.BreadTid.Value = GetSavedBread(entry.BreadTid);
            oven.Quantity.Value = ClampQuantity(oven, entry.Quantity);
            if (GameInstance.Model.Bread.GetRow(entry.BakingTid) != null)
            {
                oven.BakingTid = entry.BakingTid;
                oven.BakingCount = Mathf.Max(0, entry.BakingCount);
                oven.Progress = Mathf.Max(0f, entry.Progress);
            }
            if (GameInstance.Model.Bread.GetRow(entry.DoneTid) != null)
            {
                oven.DoneTid = entry.DoneTid;
                oven.DoneCount = Mathf.Max(0, entry.DoneCount);
            }
            if (!isPlaced)
            {
                Store(oven);
                continue;
            }

            mOvens[entry.PlacementId] = oven;
            oven.State.Value = oven.DoneCount > 0 ? eOvenState.WaitStorage : eOvenState.Baking;
            RefreshIdleState(oven);
        }
    }

    private static int ClampTrayCount(int trayCount) => Mathf.Clamp(trayCount, 1, Mathf.Max(1, TrayLimit));

    // 표에서 빠진 빵이면 고르지 않은 것으로 본다.
    private static int GetSavedBread(int breadTid) => GameInstance.Model.Bread.GetRow(breadTid) != null ? breadTid : 0;

    // 고른 수가 없던 세이브(0)는 최대로 굽는다.
    private static int ClampQuantity(OvenData oven, int quantity) => quantity <= 0 ? oven.MaxQuantity : Mathf.Min(quantity, oven.MaxQuantity);

    #endregion
}
