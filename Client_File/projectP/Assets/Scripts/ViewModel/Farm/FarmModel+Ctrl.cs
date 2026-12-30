using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

public partial class FarmModel
{
    public IReadOnlyList<FarmSlotData> GetSlots(eIngredientPlace place) => place == eIngredientPlace.Ranch ? mRanchSlots : mFarmSlots;

    public FarmSlotData GetSlot(eIngredientPlace place, int index)
    {
        var slots = GetSlots(place);
        return index >= 1 && index <= slots.Count ? slots[index - 1] : null;
    }

    public IEnumerable<FarmSlotData> GetAllSlots() => mFarmSlots.Concat(mRanchSlots);

    // 그 자리의 직원이 맡는 열린 칸(두 칸 묶음).
    public IEnumerable<FarmSlotData> GetSlotsByPost(eStaffPost post) => GetAllSlots().Where(s => s.IsUnlocked.Value && s.Post == post);

    // 잠긴 칸이 매 프레임 부르므로 LINQ를 쓰지 않는다.
    public int GetUnlockedCount(eIngredientPlace place)
    {
        var slots = GetSlots(place);
        int count = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsUnlocked.Value)
                count++;
        }
        return count;
    }

    // "밭 3번", "목장 1번"
    public static string GetSlotName(FarmSlotData slot) => Localize.Format("Farm_SlotName", GetPlaceName(slot.Place), slot.Index);

    // "1번 젖소", "2번 커피나무", "3번 빈칸"
    public static string GetGrowerName(FarmSlotData slot)
    {
        var row = slot.Row;
        return Localize.Format("Chat_SlotName", slot.Index, row != null ? row.GrowerName : Localize.Get("Chat_SlotNone"));
    }

    public static string GetPlaceName(eIngredientPlace place)
    {
        switch (place)
        {
            case eIngredientPlace.Farm: return Localize.Get("Common_Farm");
            case eIngredientPlace.Ranch: return Localize.Get("Common_Ranch");
            case eIngredientPlace.Kitchen: return Localize.Get("Common_Kitchen");
            case eIngredientPlace.Shop: return Localize.Get("Shop_NameZzik");
            default: return string.Empty;
        }
    }

    #region 진행

    // dt: 이번 갱신에 흐른 실제 시간(초). TimeManager.PlayTime은 이미 dt만큼 나아가 있다.
    public void Tick(float dt)
    {
        foreach (var slot in mFarmSlots)
            TickSlot(slot, dt);
        foreach (var slot in mRanchSlots)
            TickSlot(slot, dt);
    }

    private void TickSlot(FarmSlotData slot, float dt)
    {
        if (!slot.IsUnlocked.Value || slot.ItemTid.Value == 0)
        {
            slot.State.Value = eFarmSlotState.Empty;
            return;
        }

        if (GameInstance.Model.Storage.IsFull(slot.ItemTid.Value))
        {
            // 진행 시간은 그대로 두고, 1개라도 자리가 나면 이어서 자란다.
            slot.State.Value = eFarmSlotState.Paused;
            return;
        }

        float cycle = slot.Cycle;
        if (cycle <= 0f)
            return;

        if (slot.Progress < cycle)
        {
            // 돌보기가 이번 갱신 중간에 끝나면 앞부분만 배속으로 센다.
            double start = GameInstance.Time.PlayTime - dt;
            float careTime = UnityEngine.Mathf.Clamp((float)(slot.CareEndAt - start), 0f, dt);
            slot.Progress += careTime * Balance.CareSpeed + (dt - careTime);
        }

        var worker = GameInstance.Model.Staff.GetWorker(slot.Post);

        // 주기를 여러 번 넘겼으면 넘긴 횟수만큼 반복한다.
        while (slot.Progress >= cycle)
        {
            if (worker == null)
            {
                slot.Progress = cycle;
                slot.State.Value = eFarmSlotState.Ready;
                return;
            }

            slot.Progress -= cycle;
            StockIn(slot, slot.BaseYield * worker.Level.Value);

            if (GameInstance.Model.Storage.IsFull(slot.ItemTid.Value))
            {
                slot.State.Value = eFarmSlotState.Paused;
                return;
            }
        }

        slot.State.Value = eFarmSlotState.Growing;
    }

    private void StockIn(FarmSlotData slot, int amount)
    {
        int added = GameInstance.Model.Storage.Add(slot.ItemTid.Value, amount);
        if (added > 0)
            mHarvested.OnNext((slot, slot.ItemTid.Value, added));
    }

    #endregion

    #region 조작

    // 수확 대기인 칸을 직접 거둔다(직원 없이 수확량 ×1). 거둔 수를 돌려준다.
    public int Harvest(FarmSlotData slot)
    {
        if (slot == null || slot.State.Value != eFarmSlotState.Ready)
            return 0;

        slot.Progress = 0f;
        int before = GameInstance.Model.Storage.GetCount(slot.ItemTid.Value);
        StockIn(slot, slot.BaseYield);
        slot.State.Value = GameInstance.Model.Storage.IsFull(slot.ItemTid.Value) ? eFarmSlotState.Paused : eFarmSlotState.Growing;
        return GameInstance.Model.Storage.GetCount(slot.ItemTid.Value) - before;
    }

    public bool CanCare(FarmSlotData slot) => slot != null && slot.State.Value == eFarmSlotState.Growing && slot.CareCooldownLeft <= 0f;

    // 돌보기: 지금부터 CareTime 동안 배속. 누른 때부터 CareCooldown 뒤에 다시 누를 수 있다.
    public bool TryCare(FarmSlotData slot)
    {
        if (!CanCare(slot))
            return false;

        double now = GameInstance.Time.PlayTime;
        slot.CareEndAt = now + Balance.CareTime;
        slot.CareReadyAt = now + Balance.CareCooldown;
        mChanged.OnNext(Unit.Default);
        return true;
    }

    // 심기·키우기. 키우던 것이 있으면 진행 중이던 한 주기만 사라진다.
    public bool TryPlant(FarmSlotData slot, int ingredientTid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(ingredientTid);
        if (slot == null || !slot.IsUnlocked.Value || row == null || row.Place != slot.Place || !IsSeedUnlocked(ingredientTid))
            return false;
        if (slot.ItemTid.Value == ingredientTid)
            return false;

        slot.Progress = 0f;
        slot.ItemTid.Value = ingredientTid;
        slot.State.Value = GameInstance.Model.Storage.IsFull(ingredientTid) ? eFarmSlotState.Paused : eFarmSlotState.Growing;
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    #endregion

    #region 씨앗·동물

    // 그 장소에서 키울 수 있는 재료 전부(해금 단계 → Tid 순).
    public static List<IngredientRow> GetSeedRows(eIngredientPlace place)
    {
        var table = GameInstance.Table?.GetTable<IngredientRow>();
        if (table == null)
            return new List<IngredientRow>();
        return table.All.Values.Where(r => r.Place == place && r.CropKind != eCropKind.None)
            .OrderBy(r => r.UnlockStage).ThenBy(r => r.Tid).ToList();
    }

    public bool IsSeedUnlocked(int ingredientTid) => mUnlockedSeeds.Contains(ingredientTid);

    public bool TryBuySeed(int ingredientTid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(ingredientTid);
        if (row == null || row.CropKind == eCropKind.None || IsSeedUnlocked(ingredientTid) || row.UnlockStage > GameInstance.Model.Cafe.Stage.Value)
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(row.SeedPrice))
            return false;

        mUnlockedSeeds.Add(ingredientTid);
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    #endregion

    #region 슬롯 해금

    // index번 칸을 열 수 있는 단계(Stage.csv FarmSlotMax/RanchSlotMax). 표에 없으면 0.
    public static int GetSlotStage(eIngredientPlace place, int index)
    {
        foreach (var stage in CafeModel.GetStages())
        {
            int max = place == eIngredientPlace.Ranch ? stage.RanchSlotMax : stage.FarmSlotMax;
            if (index <= max)
                return stage.Tid;
        }
        return 0;
    }

    public static long GetSlotCost(eIngredientPlace place, int index)
    {
        var stage = CafeModel.GetStageRow(GetSlotStage(place, index));
        return stage == null ? 0 : place == eIngredientPlace.Ranch ? stage.RanchSlotCost : stage.FarmSlotCost;
    }

    // 다음에 열 칸 번호. 모두 열렸으면 0.
    public int GetNextSlotIndex(eIngredientPlace place)
    {
        int next = GetUnlockedCount(place) + 1;
        return next <= SLOT_COUNT ? next : 0;
    }

    public bool TryBuySlot(eIngredientPlace place)
    {
        int index = GetNextSlotIndex(place);
        if (index == 0 || GetSlotStage(place, index) > GameInstance.Model.Cafe.Stage.Value)
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(GetSlotCost(place, index)))
            return false;

        GetSlot(place, index).IsUnlocked.Value = true;
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    // 1단계에서 처음부터 열려 있는 칸.
    private void EnsureBaseSlots()
    {
        var first = CafeModel.GetStageRow(1);
        int farm = first != null ? first.FarmSlotMax : 2;
        int ranch = first != null ? first.RanchSlotMax : 2;
        for (int i = 1; i <= SLOT_COUNT; i++)
        {
            if (i <= farm) GetSlot(eIngredientPlace.Farm, i).IsUnlocked.Value = true;
            if (i <= ranch) GetSlot(eIngredientPlace.Ranch, i).IsUnlocked.Value = true;
        }
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        foreach (var slot in GetAllSlots())
        {
            data.FarmSlots.Add(new FarmSlotSaveEntry
            {
                Place = (int)slot.Place,
                Index = slot.Index,
                IsUnlocked = slot.IsUnlocked.Value,
                ItemTid = slot.ItemTid.Value,
                State = (int)slot.State.Value,
                Progress = slot.Progress,
                CareEndAt = slot.CareEndAt,
                CareReadyAt = slot.CareReadyAt,
            });
        }
        data.UnlockedSeeds.AddRange(mUnlockedSeeds);
    }

    public void ReadSave(SaveData data)
    {
        foreach (var entry in data.FarmSlots)
        {
            var slot = GetSlot((eIngredientPlace)entry.Place, entry.Index);
            if (slot == null)
                continue;

            slot.IsUnlocked.Value |= entry.IsUnlocked;
            var row = entry.ItemTid != 0 ? GameInstance.Table.Get<IngredientRow>(entry.ItemTid) : null;
            slot.ItemTid.Value = row != null && row.Place == slot.Place ? entry.ItemTid : 0;
            slot.Progress = Math.Max(0f, entry.Progress);
            slot.CareEndAt = entry.CareEndAt;
            slot.CareReadyAt = entry.CareReadyAt;
            slot.State.Value = slot.ItemTid.Value == 0 ? eFarmSlotState.Empty : (eFarmSlotState)entry.State;
        }

        foreach (int tid in data.UnlockedSeeds)
        {
            if (GameInstance.Table.Get<IngredientRow>(tid) != null)
                mUnlockedSeeds.Add(tid);
        }
    }

    #endregion
}
