using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UniRx;

public class SaveManager : MonoBehaviour
{
    private const string SaveFileName = "save.json";
    private const float AutoSaveIntervalSeconds = 30f;

    [Header("Offline Income")]
    [Tooltip("카운터 캐릭터 능력치 시스템이 도입되기 전까지 사용하는 임시 고정 초당 코인 수익")]
    [SerializeField] private float mOfflineCoinPerSecond = 1f;
    [Tooltip("오프라인 수익으로 인정하는 최대 경과 시간(초). 기본 8시간")]
    [SerializeField] private float mOfflineMaxSeconds = 8 * 60 * 60;

    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    private IDisposable mAutoSaveDisposable;

    // GameInstance.Restart()가 켠다. 씬을 다시 불러와도 남도록 static. 다음 Load에서 한 번 쓰고 끈다.
    public static bool SkipNextOfflineIncome;

    private bool mHasPendingOfflineIncome;
    private int mPendingOfflineGold;
    private double mPendingOfflineSeconds;

    // DessertModel 항목은 GameInstance.Init() 시점(Load 호출 시점)이 아니라
    // GameModeLobby+FSM.InitDessertStands()에서 씬의 진열대가 Register()한 뒤에야 존재하므로,
    // 로드 시점엔 바로 적용하지 못하고 캐싱해뒀다가 InitDessertStands() 이후 ApplyPendingDessertData()로 적용한다.
    private List<DessertSaveEntry> mPendingDessertSaveEntries;

    // false면 Save()가 아무것도 쓰지 않는다. 가구 테스트 씬(GameModeFurnitureTest)처럼 실제 세이브를 덮어쓰면 안 되는 곳에서 끈다.
    private bool mIsSaveEnabled = true;

    public void Init()
    {
        Load();
        EnsureDefaultRecipes();
        StartAutoSave();
    }

    // 세이브가 없거나(신규) 예전 세이브라도 기본 빵 레시피(ConfigData.DefaultDessertRecipeTid)는 항상 발견된 상태로 시작한다.
    // RecipeBook.SetDiscovered()가 로드 시 목록을 통째로 덮어쓰므로 Load() 이후에 보장해야 한다.
    private void EnsureDefaultRecipes()
    {
        int defaultDessertTid = GameInstance.Config != null ? GameInstance.Config.GetValue(eConfigType.DefaultDessertRecipeTid) : 0;
        if (defaultDessertTid > 0)
            GameInstance.Model.RecipeBook.Discover(defaultDessertTid);
    }

    public void StartAutoSave()
    {
        StopAutoSave();
        mAutoSaveDisposable = Observable.Interval(TimeSpan.FromSeconds(AutoSaveIntervalSeconds))
            .Subscribe(_ => Save())
            .AddTo(this);
    }

    public void StopAutoSave()
    {
        mAutoSaveDisposable?.Dispose();
        mAutoSaveDisposable = null;
    }

    // 끄면 자동 저장도 멈춘다(로드한 데이터는 그대로 쓴다). 다시 켜도 자동 저장은 StartAutoSave()로 따로 시작해야 한다.
    public void SetSaveEnabled(bool isEnabled)
    {
        mIsSaveEnabled = isEnabled;
        if (!isEnabled)
            StopAutoSave();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            Save();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    public void Save()
    {
        if (!mIsSaveEnabled)
            return;

        var data = new SaveData();

        foreach (var item in GameInstance.Model.Item.GetAll())
            data.Items.Add(new ItemSaveEntry { Tid = item.Tid, Count = item.Count.Value });

        foreach (var wealth in GameInstance.Model.Item.GetAllWealth())
            data.Items.Add(new ItemSaveEntry { Tid = wealth.Tid, Count = wealth.Count.Value });

        foreach (var ingredient in GameInstance.Model.Ingredient.GetAll())
            data.Ingredients.Add(new ItemSaveEntry { Tid = ingredient.Tid, Count = ingredient.Count.Value });

        // 빵 세이브가 아직 적용 전(로비 FSM의 ApplyPendingDessertData() 이전)에 저장되면 — 자동 저장/OnApplicationPause —
        // DessertModel엔 복원 전 값(0 또는 그 사이 오븐 완료분)만 있어 저장된 재고가 통째로 사라진다.
        // 복원은 "더하기"이므로 대기 중인 세이브 값을 현재 값에 더해 저장하면 적용 후 결과와 같다.
        var pendingDesserts = new Dictionary<int, DessertSaveEntry>();
        if (mPendingDessertSaveEntries != null)
        {
            foreach (var pending in mPendingDessertSaveEntries)
                pendingDesserts[pending.Tid] = pending;
        }

        foreach (var dessert in GameInstance.Model.Dessert.GetAll())
        {
            int[] pendingCounts = null, pendingProduced = null;
            if (pendingDesserts.TryGetValue(dessert.TId, out var pendingEntry))
            {
                GetQualityCounts(pendingEntry, out pendingCounts, out pendingProduced);
                pendingDesserts.Remove(dessert.TId);
            }

            var entry = new DessertSaveEntry();
            entry.Tid = dessert.TId;
            for (int i = 0; i < DessertQuality.COUNT; i++)
            {
                var quality = (eDessertQuality)(i + 1);
                entry.CountByQuality.Add(dessert.GetCount(quality) + (pendingCounts?[i] ?? 0));
                entry.ProducedByQuality.Add(dessert.GetProduced(quality) + (pendingProduced?[i] ?? 0));
            }
            entry.Count = entry.CountByQuality.Sum();
            entry.ProducedCount = entry.ProducedByQuality.Sum();
            data.Desserts.Add(entry);
        }

        // DessertModel에 없는 Tid(테이블에서 빠진 빵 등)의 대기 세이브도 그대로 보존한다.
        data.Desserts.AddRange(pendingDesserts.Values);

        foreach (var kvp in GameInstance.Model.Placement.GetAllOwned())
            data.OwnedFurniture.Add(new OwnedFurnitureSaveEntry { Tid = kvp.Key.tid, IsSub = kvp.Key.isSub, Count = kvp.Value, ColorIndex = kvp.Key.color });

        foreach (var kvp in GameInstance.Model.Placement.GetAllPlacements())
            data.PlacedFurniture.Add(new PlacedFurnitureSaveEntry { PlacementId = kvp.Key, Tid = kvp.Value.Tid, Position = kvp.Value.Position, Floor = kvp.Value.Floor, Cell = kvp.Value.Cell, AssignedDessertTid = kvp.Value.AssignedDessertTid, IsSub = kvp.Value.IsSub, Direction = (int)kvp.Value.Direction, FlipX = kvp.Value.FlipX, Fixed = kvp.Value.Fixed, ColorIndex = kvp.Value.ColorIndex });

        foreach (var (floor, cell, tid) in GameInstance.Model.Placement.GetAllFloorTiles())
            data.FloorTiles.Add(new FloorTileSaveEntry { Floor = floor, Cell = cell, Tid = tid });

        data.DiscoveredRecipeTids.AddRange(GameInstance.Model.RecipeBook.GetDiscoveredTids());
        data.GoldIncomeUpgradeLevel = GameInstance.Model.Upgrade.Level;
        data.CafeLevel = GameInstance.Model.Cafe.Level.Value;
        data.CafeExp = GameInstance.Model.Cafe.Exp.Value;

        var business = GameInstance.Model.Business;
        data.BusinessDay = business.Day.Value;
        data.BusinessClosed = business.State.Value == eBusinessState.Closed;
        data.BusinessPreparing = business.State.Value == eBusinessState.Preparing;
        data.BusinessClosing = business.State.Value == eBusinessState.Closing;
        data.TodayStats = business.GetTodayStats();
        data.NextDayStats = business.NextDayStats;

        data.HiredWorkerCount = GameInstance.Model.Workshop.HiredWorkerCount.Value;
        foreach (var slot in GameInstance.Model.Workshop.Slots)
            data.WorkshopSlotIngredientTids.Add(slot.IngredientTid.Value);

        data.UnlockedFloors.AddRange(GameInstance.Model.Floor.UnlockedFloors);
        data.AppliedPresetFloors.AddRange(GameInstance.Model.Placement.GetAppliedPresetFloors());
        data.FloorLayoutVersion = FLOOR_LAYOUT_VERSION;
        data.FurnitureScaleVersion = FURNITURE_SCALE_VERSION;

        foreach (var staff in GameInstance.Model.Staff.HiredStaff)
            data.HiredStaffTids.Add(staff.Tid);

        SaveDelivery(data);
        SaveOven(data);

        data.LastSaveUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        File.WriteAllText(SavePath, JsonUtility.ToJson(data));
        Logger.Log($"[SaveManager] 저장 완료: {SavePath}");
    }

    public void Load()
    {
        if (!File.Exists(SavePath))
        {
            Logger.Log("[SaveManager] 저장 파일이 없어 기본값으로 시작합니다.");
            return;
        }

        var data = JsonUtility.FromJson<SaveData>(MigrateLegacyKeys(File.ReadAllText(SavePath)));
        if (data?.Items == null) return;

        foreach (var entry in data.Items)
            GameInstance.Model.Item.SetByTid(entry.Tid, entry.Count);

        // 옛 Tid가 새 Tid와 같은 재료로 합쳐졌을 수 있으므로 수량을 더한 뒤 넣는다(MigrateIngredientTid).
        var ingredientCounts = new Dictionary<int, int>();
        foreach (var entry in data.Ingredients)
        {
            int tid = MigrateIngredientTid(entry.Tid);
            ingredientCounts.TryGetValue(tid, out int count);
            ingredientCounts[tid] = count + entry.Count;
        }
        foreach (var pair in ingredientCounts)
            GameInstance.Model.Ingredient.SetByTid(pair.Key, pair.Value);

        mPendingDessertSaveEntries = data.Desserts;

        MigrateFloorLayout(data);
        MigrateFurnitureScale(data);

        // 바닥타일이 칸 단위 저장(FloorTiles)으로 바뀌기 전의 바닥 배치와, 표에서 빠진 가구(합쳐진 바닥 조각 등)는 복원하지 않는다.
        int droppedPlacements = 0;
        foreach (var entry in data.PlacedFurniture)
        {
            if (!IsFurnitureTidValid(entry.Tid, entry.IsSub) || PlacementModel.IsFloorTileFurniture(entry.Tid, entry.IsSub))
            {
                droppedPlacements++;
                continue;
            }

            GameInstance.Model.Placement.RestorePlacement(entry.PlacementId, entry.Tid, entry.Position, entry.Floor, entry.Cell,
                (CTable.eFurnitureDirection)entry.Direction, entry.FlipX, entry.AssignedDessertTid, entry.IsSub, entry.Fixed, entry.ColorIndex);
        }
        if (droppedPlacements > 0)
            Logger.Log($"[SaveManager] 구 바닥타일/표에 없는 가구 배치 {droppedPlacements}건을 버렸습니다.");

        if (data.FloorTiles != null)
        {
            foreach (var entry in data.FloorTiles)
            {
                if (PlacementModel.IsFloorTileFurniture(entry.Tid, false))
                    GameInstance.Model.Placement.RestoreFloorTile(entry.Floor, entry.Cell, entry.Tid);
            }
        }

        if (data.OwnedFurniture != null)
        {
            foreach (var entry in data.OwnedFurniture)
            {
                if (IsFurnitureTidValid(entry.Tid, entry.IsSub))
                    GameInstance.Model.Placement.RestoreOwned(entry.Tid, entry.IsSub, entry.Count, entry.ColorIndex);
            }
        }
        GameInstance.Model.Placement.EnsureOwnedCoversPlacements();

        GameInstance.Model.RecipeBook.SetDiscovered(data.DiscoveredRecipeTids);
        GameInstance.Model.Upgrade.SetLevel(data.GoldIncomeUpgradeLevel);
        GameInstance.Model.Cafe.Restore(data.CafeLevel, data.CafeExp);
        GameInstance.Model.Business.Restore(data.BusinessDay, data.TodayStats, data.BusinessClosed, data.BusinessPreparing, data.BusinessClosing, data.NextDayStats);

        GameInstance.Model.Workshop.SetHiredWorkerCount(data.HiredWorkerCount);
        for (int i = 0; i < data.WorkshopSlotIngredientTids.Count; i++)
            GameInstance.Model.Workshop.SetSlotIngredient(i, MigrateIngredientTid(data.WorkshopSlotIngredientTids[i]));

        GameInstance.Model.Floor.RestoreUnlockedFloors(data.UnlockedFloors);
        GameInstance.Model.Placement.RestoreAppliedPresetFloors(data.AppliedPresetFloors);

        if (data.HiredStaffTids != null)
        {
            foreach (var tid in data.HiredStaffTids)
                GameInstance.Model.Staff.RestoreHiredStaff(tid);
        }

        LoadDelivery(data);
        LoadOven(data);

        if (SkipNextOfflineIncome)
            SkipNextOfflineIncome = false;
        else
            ApplyOfflineIncome(data.LastSaveUnixSeconds);

        Logger.Log($"[SaveManager] 불러오기 완료: {SavePath}");
    }

    private static bool IsFurnitureTidValid(int tid, bool isSub)
    {
        return isSub
            ? GameInstance.Table.Get<CTable.SubFurnitureRow>(tid) != null
            : GameInstance.Table.Get<CTable.FurnitureRow>(tid) != null;
    }

    // 층 ID 체계 버전(SaveData.FloorLayoutVersion). 2 = 아래→위 1~7(B3 B2 B1 1F T1 T2 T3).
    // 3 = 웹시안 맵(2026-12-24): 1 특별 공방, 2 B2, 3 B1, 4 1F, 5~7 T1~T3. 층 모양이 바뀌어 배치·바닥타일 칸이 맞지 않는다.
    // 4 = 층 맵 2배 확대 시안(로컬 테스트 세이브에만 있음). 5 = 1.5배로 확정(LobbyMapLayoutData.CellScale 1.5, 2026-12-24).
    // 맵을 키우면 칸 위치가 모두 바뀌므로 v3과 같은 방식으로 다시 깐다 — 2배 시안으로 저장된 v4 세이브도 같이 다시 깔린다.
    private const int FLOOR_LAYOUT_VERSION = 5;

    private static void MigrateFloorLayout(SaveData data)
    {
        if (data.FloorLayoutVersion >= FLOOR_LAYOUT_VERSION)
            return;

        if (data.FloorLayoutVersion < 2)
            MigrateFloorLayoutToV2(data);

        // v2 → v3(·v4/v5 맵 확대): 층 모양(칸)이 통째로 바뀌었다 — 배치·칠한 바닥타일만 버리고(보유 수는 그대로라 보관 중으로 돌아감)
        // 로비 진입 시 열린 층에 새 기본 배치를 다시 깐다(UIRootLobby → RebuildPresetLayout). 기본 배치 적용 기록은 남겨야
        // 이미 깐 층을 보관 재고로 다시 깔고 무료 지급을 또 하지 않는다. 빠진 시설만 EnsureRequiredFacilities가 지급해 놓는다.
        // 열린 층 ID는 그대로 둔다(옛 1 = B3 → 새 1 = 처음부터 열린 특별 공방).
        int dropped = data.PlacedFurniture.Count;
        data.PlacedFurniture.Clear();
        data.FloorTiles?.Clear();
        GameInstance.Model.Placement.NeedsLayoutRebuild = true;
        data.FloorLayoutVersion = FLOOR_LAYOUT_VERSION;
        Logger.Log($"[SaveManager] 층 모양이 바뀐 구 세이브라 배치 {dropped}건을 보관함으로 돌리고 기본 배치를 다시 깝니다.");
    }

    // 구 세이브는 B2가 Order 1인 6층 구성(B2 B1 1F T1 T2 T3)이라 층 ID가 지금보다 1 작다 — 가구 층과 열린 층을 +1로 옮긴다.
    // 열린 층은 "Order 1~HighestUnlockedFloor"였으므로 그 범위를 +1 한 층들로 바꾼다(기본 개방 층은 FloorModel이 항상 더함).
    private static void MigrateFloorLayoutToV2(SaveData data)
    {
        foreach (var entry in data.PlacedFurniture)
        {
            if (entry.Floor > 0)
                entry.Floor += 1;
        }

        data.UnlockedFloors = new List<int>();
        for (int floor = 1; floor <= data.HighestUnlockedFloor; floor++)
            data.UnlockedFloors.Add(floor + 1);

        data.FloorLayoutVersion = 2;
        Logger.Log($"[SaveManager] 구 층 구성 세이브를 변환했습니다(층 ID +1, 열린 층 {data.UnlockedFloors.Count}개).");
    }

    // 가구 크기 체계 버전(SaveData.FurnitureScaleVersion). 1 = 가구 그림 PPU 32·칸 2배.
    // 2 = 새 도트 그림으로 시설·진열대·테이블 칸 크기 변경(2026-12-23, 계산대 4×2·키오스크 1×1·출입구 2×1·진열대 3×1·테이블 2×1 + 1F 레시피 연구대·우편함).
    private const int FURNITURE_SCALE_VERSION = 2;

    // 구 세이브의 가구 배치는 칸 크기가 절반이던 때의 자리라 그대로 깔면 겹친다 — 배치 기록만 버리고(보유 수는 그대로라 보관 중으로 돌아감)
    // 로비 진입 시 열린 층에 기본 배치를 다시 깔게 한다(UIRootLobby.ApplyFloorPresets). 칠한 바닥타일은 칸 크기가 그대로라 남긴다.
    private static void MigrateFurnitureScale(SaveData data)
    {
        if (data.FurnitureScaleVersion >= FURNITURE_SCALE_VERSION)
            return;

        int dropped = data.PlacedFurniture.Count;
        data.PlacedFurniture.Clear();
        data.FurnitureScaleVersion = FURNITURE_SCALE_VERSION;
        GameInstance.Model.Placement.NeedsLayoutRebuild = true;
        Logger.Log($"[SaveManager] 가구 크기 체계가 바뀐 구 세이브라 배치 {dropped}건을 보관함으로 돌리고 기본 배치를 다시 깝니다.");
    }

    /// <summary>
    /// 로드해둔 빵 진열/생산 재고를 DessertModel에 적용한다.
    /// DessertModel 항목은 씬의 Intaraction_DessertStand가 Register()해야 생기므로,
    /// GameModeLobby+FSM.InitDessertStands()에서 모든 진열대를 등록한 직후 호출해야 한다.
    /// </summary>
    public void ApplyPendingDessertData()
    {
        if (mPendingDessertSaveEntries == null) return;

        foreach (var entry in mPendingDessertSaveEntries)
        {
            GetQualityCounts(entry, out var counts, out var produced);
            GameInstance.Model.Dessert.RestoreFromSave(entry.Tid, counts, produced);
        }

        mPendingDessertSaveEntries = null;
    }

    // 품질 도입 전 세이브는 품질별 배열이 비어 있다 — 합계를 전부 하급으로 이관한다.
    private static void GetQualityCounts(DessertSaveEntry entry, out int[] counts, out int[] produced)
    {
        bool hasQuality = entry.CountByQuality != null && entry.CountByQuality.Count == DessertQuality.COUNT;
        counts = hasQuality ? entry.CountByQuality.ToArray() : new[] { entry.Count, 0, 0 };
        produced = hasQuality && entry.ProducedByQuality != null && entry.ProducedByQuality.Count == DessertQuality.COUNT
            ? entry.ProducedByQuality.ToArray()
            : new[] { entry.ProducedCount, 0, 0 };
    }

    // 2026-10 재료 이름을 Material → Ingredient로 바꾸기 전 세이브의 JSON 키를 새 이름으로 옮긴다.
    // JsonUtility는 모르는 키를 버리므로, 옮기지 않으면 재료 수량·오븐 트레이·주문 토핑·공방 슬롯이 비고
    // "준비 완료" 오븐 트레이가 재료 없이 구워진다. 키는 따옴표+콜론까지 맞춰 값 문자열은 건드리지 않는다.
    private static readonly (string Legacy, string Current)[] LEGACY_SAVE_KEYS =
    {
        ("Materials", "Ingredients"),
        ("BaseMaterialTids", "BaseIngredientTids"),
        ("ExtraMaterialTids", "ExtraIngredientTids"),
        ("CustomMaterialTids", "CustomIngredientTids"),
        ("ToppingMaterialTid", "ToppingIngredientTid"),
        ("WorkshopSlotMaterialTids", "WorkshopSlotIngredientTids"),
    };

    // 2026-12 음료/빵 재료 테이블을 Ingredient.csv로 합치며 빵 재료 우유(200006)를 공용 우유(100002)로 통합했다.
    private static readonly Dictionary<int, int> LEGACY_INGREDIENT_TIDS = new()
    {
        { 200006, 100002 },
    };

    private static int MigrateIngredientTid(int tid)
    {
        return LEGACY_INGREDIENT_TIDS.TryGetValue(tid, out int current) ? current : tid;
    }

    private static string MigrateLegacyKeys(string json)
    {
        foreach (var (legacy, current) in LEGACY_SAVE_KEYS)
            json = json.Replace($"\"{legacy}\":", $"\"{current}\":");
        return json;
    }

    /// <summary>
    /// 대기 중인 오프라인 수익을 1회 소비한다. GameModeLobby의 로비 UI 초기화 단계에서 호출한다.
    /// </summary>
    public bool TryConsumePendingOfflineIncome(out int gold, out double offlineSeconds)
    {
        gold = mPendingOfflineGold;
        offlineSeconds = mPendingOfflineSeconds;

        if (!mHasPendingOfflineIncome)
            return false;

        mHasPendingOfflineIncome = false;
        mPendingOfflineGold = 0;
        mPendingOfflineSeconds = 0;
        return true;
    }

    private void SaveDelivery(SaveData data)
    {
        var delivery = GameInstance.Model.Delivery;

        foreach (var order in delivery.Orders)
        {
            data.DeliveryOrders.Add(new DeliveryOrderSaveEntry
            {
                OrderNo = order.OrderNo,
                DrinkTid = order.DrinkTid,
                ToppingIngredientTid = order.ToppingIngredientTid,
                IncludeTag = order.IncludeTag,
                ExcludeTag = order.ExcludeTag,
            });
        }

        foreach (var slot in delivery.PickupSlots)
        {
            var drink = slot.Value;
            var entry = new PickupDrinkSaveEntry { HasDrink = drink != null };
            if (drink != null)
            {
                entry.DrinkTid = drink.DrinkTid;
                entry.Temp = drink.Temp;
                entry.BaseIngredientTids.AddRange(drink.BaseIngredientTids);
                entry.CustomIngredientTids.AddRange(drink.CustomIngredientTids);
            }
            data.PickupDrinks.Add(entry);
        }

        data.NextOrderRefillUnixSeconds = delivery.NextRefillUnixSeconds;
        data.NextOrderNo = delivery.NextOrderNo;
    }

    private void LoadDelivery(SaveData data)
    {
        var orders = new List<DeliveryOrderData>();
        if (data.DeliveryOrders != null)
        {
            foreach (var entry in data.DeliveryOrders)
                orders.Add(DeliveryOrderData.Create(entry.OrderNo, entry.DrinkTid, entry.ToppingIngredientTid, entry.IncludeTag, entry.ExcludeTag));
        }

        var pickups = new List<PickupDrinkData>();
        if (data.PickupDrinks != null)
        {
            foreach (var entry in data.PickupDrinks)
            {
                pickups.Add(entry.HasDrink
                    ? PickupDrinkData.Create(entry.DrinkTid, entry.Temp, entry.BaseIngredientTids, entry.CustomIngredientTids)
                    : null);
            }
        }

        GameInstance.Model.Delivery.Restore(orders, pickups, data.NextOrderRefillUnixSeconds, data.NextOrderNo);
    }

    private void SaveOven(SaveData data)
    {
        var oven = GameInstance.Model.Oven;
        data.OvenLevel = oven.Level.Value;

        foreach (var tray in oven.Trays)
        {
            data.OvenTrays.Add(new OvenTraySaveEntry
            {
                State = tray.State,
                RecipeTid = tray.RecipeTid,
                Quantity = tray.Quantity,
                BaseIngredientTids = new List<int>(tray.BaseIngredientTids),
                ExtraIngredientTids = new List<int>(tray.ExtraIngredientTids),
                Quality = tray.Quality,
                BakeEndUnixSeconds = tray.BakeEndUnixSeconds,
                BakeDurationSeconds = tray.BakeDurationSeconds,
            });
        }
    }

    private void LoadOven(SaveData data)
    {
        var trays = new List<OvenTrayData>();
        if (data.OvenTrays != null)
        {
            foreach (var entry in data.OvenTrays)
            {
                trays.Add(new OvenTrayData
                {
                    State = entry.State,
                    RecipeTid = entry.RecipeTid,
                    Quantity = entry.Quantity,
                    BaseIngredientTids = entry.BaseIngredientTids?.Select(MigrateIngredientTid).ToList() ?? new List<int>(),
                    ExtraIngredientTids = entry.ExtraIngredientTids?.Select(MigrateIngredientTid).ToList() ?? new List<int>(),
                    Quality = entry.Quality == 0 ? eDessertQuality.Low : entry.Quality,
                    BakeEndUnixSeconds = entry.BakeEndUnixSeconds,
                    BakeDurationSeconds = entry.BakeDurationSeconds,
                });
            }
        }

        GameInstance.Model.Oven.Restore(Mathf.Max(1, data.OvenLevel), trays);
    }

    private void ApplyOfflineIncome(long lastSaveUnixSeconds)
    {
        if (lastSaveUnixSeconds <= 0) return;

        long nowUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        double elapsedSeconds = nowUnixSeconds - lastSaveUnixSeconds;
        double offlineSeconds = Math.Clamp(elapsedSeconds, 0d, (double)mOfflineMaxSeconds);

        int gold = (int)(offlineSeconds * mOfflineCoinPerSecond);
        if (gold <= 0) return;

        GameInstance.Model.Item.GetWealth(CTable.eMoneyType.Gold)?.Add(gold);

        mHasPendingOfflineIncome = true;
        mPendingOfflineGold = gold;
        mPendingOfflineSeconds = offlineSeconds;

        Logger.Log($"[SaveManager] 오프라인 수익 정산: {gold} Gold ({offlineSeconds:F0}초)");
    }
}
