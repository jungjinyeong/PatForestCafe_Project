using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

public partial class PlacementModel
{
    public IEnumerable<KeyValuePair<int, PlacedFurnitureRecord>> GetAllPlacements() => mDicPlacedFurniture;

    public PlacedFurnitureRecord GetRecord(int placementId) => mDicPlacedFurniture.TryGetValue(placementId, out var record) ? record : null;

    // 배치가 놓인 층. 없으면 0.
    public int GetFloorOf(int placementId) => GetRecord(placementId)?.Floor ?? 0;

    // 켜고 끄는 가구의 상태. 배치가 없으면 Auto.
    public eFurnitureSwitch GetSwitch(int placementId) => GetRecord(placementId)?.Switch ?? eFurnitureSwitch.Auto;

    public void SetSwitch(int placementId, eFurnitureSwitch state)
    {
        var record = GetRecord(placementId);
        if (record != null)
            record.Switch = state;
    }

    // 그 종류로 놓인 배치 id(floor 0 = 모든 층).
    public List<int> GetPlacementIds(CTable.eFurnitureType type, int floor = 0) => mDicPlacedFurniture
        .Where(p => !p.Value.IsSub && (floor == 0 || p.Value.Floor == floor) && GetFurnitureType(p.Value) == type)
        .Select(p => p.Key).ToList();

    public static CTable.eFurnitureType? GetFurnitureType(PlacedFurnitureRecord record) =>
        record == null || record.IsSub ? null : GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid)?.FurnitureType;

    // notify=false면 목록 UI 갱신(InventoryVersion)을 호출부가 모아서 한 번에 한다(대량 설치).
    public int RegisterPlacement(int tid, Vector3 position, int floor, Vector2Int cell, CTable.eFurnitureDirection direction, bool flipX,
        bool isSub = false, bool notify = true, int colorIndex = 0)
    {
        int placementId = mNextPlacementId++;
        mDicPlacedFurniture[placementId] = new PlacedFurnitureRecord { Tid = tid, Position = position, Floor = floor, Cell = cell, IsSub = isSub, Direction = direction, FlipX = flipX,
            ColorIndex = colorIndex };
        if (notify)
            mInventoryVersion.Value++;
        return placementId;
    }

    // 방향/좌우반전을 빠뜨리면 저장된 회전이 조용히 초기화되므로 기본값 없이 항상 넘긴다.
    public void UpdatePlacementPosition(int placementId, Vector3 position, int floor, Vector2Int cell, CTable.eFurnitureDirection direction, bool flipX)
    {
        if (!mDicPlacedFurniture.TryGetValue(placementId, out var record))
            return;

        record.Position = position;
        record.Floor = floor;
        record.Cell = cell;
        record.Direction = direction;
        record.FlipX = flipX;
    }

    // 세이브 로드 복원 전용 — 저장된 id를 그대로 재사용해야 이후 이동 시 같은 레코드를 갱신한다.
    public void RestorePlacement(int placementId, int tid, Vector3 position, int floor, Vector2Int cell, CTable.eFurnitureDirection direction, bool flipX,
        bool isSub = false, bool isFixed = false, int colorIndex = 0, eFurnitureSwitch switchState = eFurnitureSwitch.Auto)
    {
        mDicPlacedFurniture[placementId] = new PlacedFurnitureRecord { Tid = tid, Position = position, Floor = floor, Cell = cell, IsSub = isSub,
            Direction = direction, FlipX = flipX, Fixed = isFixed, ColorIndex = colorIndex, Switch = switchState };

        if (placementId >= mNextPlacementId)
            mNextPlacementId = placementId + 1;
    }

    // 가구배치 리셋 전용 — keepIds(고정 가구와 그것을 받친 베이스)를 뺀 배치 기록을 비우고 placementId 발급 카운터를 남은 기록 다음부터 다시 시작한다.
    // 씬의 실제 가구 GameObject 제거는 호출부(ResetAllPlacedFurniture())가 함께 처리해야 한다.
    private void ClearAllPlacements(HashSet<int> keepIds)
    {
        var removeIds = mDicPlacedFurniture.Keys.Where(id => !keepIds.Contains(id)).ToList();
        foreach (int id in removeIds)
            mDicPlacedFurniture.Remove(id);

        mNextPlacementId = mDicPlacedFurniture.Count > 0 ? mDicPlacedFurniture.Keys.Max() + 1 : 1;
        mInventoryVersion.Value++;
    }

    #region Owned Furniture

    // 구매한 총 개수(배치된 것 포함, 모든 색 합계).
    public int GetOwnedCount(int tid, bool isSub)
    {
        int count = 0;
        foreach (var pair in mOwnedFurniture)
        {
            if (pair.Key.tid == tid && pair.Key.isSub == isSub)
                count += pair.Value;
        }
        return count;
    }

    // 그 색으로 구매한 개수(배치된 것 포함).
    public int GetOwnedCount(int tid, bool isSub, int colorIndex) => mOwnedFurniture.TryGetValue((isSub, tid, colorIndex), out int count) ? count : 0;

    // 고정 가구(층 기본 배치)는 보유 수에 없으므로 배치 수에서도 뺀다. 모든 색 합계.
    public int GetPlacedCount(int tid, bool isSub)
    {
        int count = 0;
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.Tid == tid && record.IsSub == isSub && !record.Fixed)
                count++;
        }
        return count;
    }

    public int GetPlacedCount(int tid, bool isSub, int colorIndex)
    {
        int count = 0;
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.Tid == tid && record.IsSub == isSub && record.ColorIndex == colorIndex && !record.Fixed)
                count++;
        }
        return count;
    }

    // 바닥타일·벽지는 한 번 사면(보유 1) 골드 없이 몇 개든 깔 수 있다. 나머지 가구는 1개씩 사서 보유 수만큼 놓는다.
    public static bool IsUnlimitedFurniture(int tid, bool isSub)
    {
        if (isSub)
            return false;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row != null && (row.FurnitureType == CTable.eFurnitureType.Tile || row.FurnitureType == CTable.eFurnitureType.Wall);
    }

    // 무제한 설치 가구(바닥타일·벽지)를 이미 샀는지.
    public bool IsUnlimitedUnlocked(int tid, bool isSub) => IsUnlimitedFurniture(tid, isSub) && GetOwnedCount(tid, isSub) > 0;

    // 보관 중(배치하지 않은) 개수(모든 색 합계). 무제한 설치 가구는 보관 개념이 없어 0.
    public int GetStoredCount(int tid, bool isSub) => IsUnlimitedFurniture(tid, isSub)
        ? 0
        : Mathf.Max(0, GetOwnedCount(tid, isSub) - GetPlacedCount(tid, isSub));

    // 그 색의 보관 중 개수. 배치 화면은 이 수만큼 꺼내 놓을 수 있다.
    public int GetStoredCount(int tid, bool isSub, int colorIndex) => IsUnlimitedFurniture(tid, isSub)
        ? 0
        : Mathf.Max(0, GetOwnedCount(tid, isSub, colorIndex) - GetPlacedCount(tid, isSub, colorIndex));

    public IEnumerable<KeyValuePair<(bool isSub, int tid, int color), int>> GetAllOwned() => mOwnedFurniture;

    // 세이브 복원 전용.
    public void RestoreOwned(int tid, bool isSub, int count, int colorIndex = 0)
    {
        if (count > 0)
            mOwnedFurniture[(isSub, tid, colorIndex)] = count;
    }

    // 보유 수 기록이 없던 구 세이브 — 배치된 가구는 이미 산 것이므로 색별 보유 수가 배치 수보다 적으면 맞춰 준다.
    // 무제한 설치 가구(바닥타일·벽지)는 하나라도 깔려 있으면 산 것(0번 색 보유 1)으로 본다.
    // RestorePlacement/RestoreOwned를 모두 끝낸 뒤 호출한다.
    public void EnsureOwnedCoversPlacements()
    {
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.Fixed)
                continue;

            if (IsUnlimitedFurniture(record.Tid, record.IsSub))
            {
                if (GetOwnedCount(record.Tid, record.IsSub) <= 0)
                    mOwnedFurniture[(record.IsSub, record.Tid, 0)] = 1;
                continue;
            }

            int placed = GetPlacedCount(record.Tid, record.IsSub, record.ColorIndex);
            if (GetOwnedCount(record.Tid, record.IsSub, record.ColorIndex) < placed)
                mOwnedFurniture[(record.IsSub, record.Tid, record.ColorIndex)] = placed;
        }
        mInventoryVersion.Value++;
    }

    // notify=false면 목록 UI 갱신(InventoryVersion)을 호출부가 모아서 한 번에 한다(대량 설치).
    private void AddOwned(int tid, bool isSub, int colorIndex, int count = 1, bool notify = true)
    {
        mOwnedFurniture[(isSub, tid, colorIndex)] = GetOwnedCount(tid, isSub, colorIndex) + count;
        if (notify)
            mInventoryVersion.Value++;
    }

    #endregion

    public void ToggleEditMode()
    {
        SetEditMode(!mIsEditMode.Value);
    }

    // 영업 중에도 켜고 끌 수 있다(가구를 쓰던 손님은 CharNpc 앵커로 가구를 따라 움직인다).
    public void SetEditMode(bool isEdit)
    {
        // 배치 모드를 끄는데 드래그 중이었다면 원래 위치로 되돌리고 정리한다.
        if (!isEdit && mIsPlacing.Value)
            Cancel();

        if (!isEdit)
            mIsDemolishMode.Value = false;

        // 되돌리기·선택은 배치 모드 한 번(켜기~끄기) 안에서만 의미가 있다.
        if (mIsEditMode.Value != isEdit)
        {
            ClearUndo();
            mSelected.Value = SelectedFurniture.None;
        }

        mIsEditMode.Value = isEdit;
    }

    public void ToggleGridOverlay()
    {
        mIsGridOverlayOn.Value = !mIsGridOverlayOn.Value;
    }

    public void SetGridOverlay(bool isOn)
    {
        mIsGridOverlayOn.Value = isOn;
    }

    public void ToggleDemolishMode()
    {
        SetDemolishMode(!mIsDemolishMode.Value);
    }

    // 배치 모드가 아니거나 가구를 들고 있으면 켜지 않는다.
    public void SetDemolishMode(bool isDemolish)
    {
        if (isDemolish && (!mIsEditMode.Value || mIsPlacing.Value))
            return;

        mIsDemolishMode.Value = isDemolish;
    }

    // 배치된 가구를 철거해 보관함으로 회수한다(보유 수는 그대로 → 보관 수량 +1). 베이스 위에 올라간 sub가구도 함께 회수하고,
    // 빵 진열대면 진열된 빵을 창고 재고로 되돌린다. 아직 한 번도 놓지 않은 가구(PlacementId<0)나 들고 있는 동안에는 하지 않는다.
    public bool Demolish(PlaceableObject target)
    {
        if (target == null || target.PlacementId < 0 || target.IsFixed || mIsPlacing.Value
            || IsProtectedFacility(target))
            return false;
        string lockReason = GetMoveLockReason(target);
        if (lockReason != null)
        {
            GameInstance.Model.Alert.ShowRefusal(lockReason);
            return false;
        }

        var victims = new List<PlaceableObject> { target };
        if (!target.IsSubFurniture && target.Area != null)
        {
            foreach (int subId in target.Area.GetSubPlacementIdsOnBase(target.PlacementId))
            {
                var sub = PlaceableObject.FindByPlacementId(target.Area, subId);
                // 위에 고정 sub가구가 있으면 베이스도 치울 수 없다.
                if (sub != null && sub.IsFixed)
                    return false;
                if (sub != null)
                    victims.Add(sub);
            }
        }

        CloseUndoGroup();
        var undo = new PlacementUndoEntry();
        foreach (var victim in victims)
        {
            if (mDicPlacedFurniture.TryGetValue(victim.PlacementId, out var record))
                undo.RemovedRecords.Add(new KeyValuePair<int, PlacedFurnitureRecord>(victim.PlacementId, record.Clone()));
            if (mSelected.Value.PlacementId == victim.PlacementId)
                mSelected.Value = SelectedFurniture.None;

            int victimId = victim.PlacementId; // ReleasePlacedObject가 id를 비우므로 먼저 받아 둔다.
            ReleasePlacedObject(victim);
            mDicPlacedFurniture.Remove(victimId);
        }
        PushUndo(undo);

        mInventoryVersion.Value++;
        Physics2D.SyncTransforms();
        mPlacedLayoutChanged.OnNext(Unit.Default);
        return true;
    }

    // 지금 옮기거나 회수할 수 없는 이유(굽는 중인 오븐, 손님이 쓰는 좌석). 옮길 수 있으면 null.
    public string GetMoveLockReason(PlaceableObject placeable)
    {
        if (placeable.IsFixed)
            return Localize.Get("Placement_Fixed");
        if (!GameInstance.Model.Oven.IsMovable(placeable.PlacementId))
            return Localize.Get("Placement_OvenBaking");
        if (GameInstance.WayPoint != null && GameInstance.WayPoint.HasReservedSeat(placeable.transform))
            return Localize.Get("Placement_SeatUsed");
        return null;
    }

    // 배치된 오브젝트를 씬에서 치운다(칸 점유 해제 + 빵 진열대 정리 + 파괴). 배치 기록 정리는 호출부가 한다.
    // 끝나면 placeable.PlacementId가 -1이 되므로, 호출부는 id가 필요하면 미리 받아 두어야 한다.
    // Destroy는 프레임 끝에 일어나므로 먼저 비활성화해 같은 프레임의 클릭 판정(FindTopmostAt)에 다시 걸리지 않게 한다.
    private static void ReleasePlacedObject(PlaceableObject placeable)
    {
        // 진열된 빵·오븐 트레이처럼 배치에 딸린 것을 보관함으로 돌린다.
        foreach (var behaviour in placeable.GetComponents<IPlacedBehaviour>())
            behaviour.OnRemoved(placeable.PlacementId);
        ReleaseObject(placeable);
    }

    private static void ReleaseObject(PlaceableObject placeable)
    {
        if (placeable.Area != null)
            placeable.Area.ReleaseByPlacementId(placeable.PlacementId);
        // Destroy는 프레임 끝에 일어나므로, 그 전에 같은 id로 다시 놓인 오브젝트(되돌리기)와 헷갈리지 않게 id를 비운다.
        placeable.SetPlacementId(-1);
        placeable.gameObject.SetActive(false);
        Object.Destroy(placeable.gameObject);
    }

    public void BeginPlacement(Transform target, TilePlacementArea area, Vector2Int footprint)
    {
        if (target == null || area == null)
            return;

        var placeable = target.GetComponent<PlaceableObject>();

        // 이미 확정된 가구를 재드래그하는 경우: 베이스인데 위에 sub가구가 올라가 있으면 먼저 치우게 하고 거부한다.
        // 그 외에는 스스로와의 겹침 오탐을 막기 위해 기존 점유를 먼저 해제해둔다(Confirm/Cancel에서 다시 점유).
        if (placeable != null && placeable.PlacementId >= 0)
        {
            if (!placeable.IsSubFurniture && area.HasAnySubOccupant(placeable.PlacementId))
            {
                GameInstance.Model.Alert.ShowRefusal(Localize.Get("Placement_HasSub"));
                return;
            }
            string lockReason = GetMoveLockReason(placeable);
            if (lockReason != null)
            {
                GameInstance.Model.Alert.ShowRefusal(lockReason);
                return;
            }

            area.ReleaseByPlacementId(placeable.PlacementId);
        }

        // 드래그 칠하기 묶음이 열려 있었다면 여기서 끝낸다(새 작업은 따로 되돌린다).
        CloseUndoGroup();
        mHoldingMoveBefore = placeable != null && placeable.PlacementId >= 0 && mDicPlacedFurniture.TryGetValue(placeable.PlacementId, out var moveBefore)
            ? moveBefore.Clone()
            : null;
        if (placeable != null && placeable.FurnitureTid > 0)
            mSelected.Value = new SelectedFurniture(placeable.FurnitureTid, placeable.IsSubFurniture, placeable.PlacementId, placeable.ColorIndex);

        // 철거 모드에서 목록으로 새 가구를 꺼내는 경우 등 — 들고 있는 동안은 철거 모드가 아니다.
        mIsDemolishMode.Value = false;

        mTarget = target;
        mPlaceable = placeable;
        mArea = area;
        mFootprint = footprint;
        mOriginPosition = target.position;
        mOriginDirection = placeable != null ? placeable.Direction : CTable.eFurnitureDirection.Down;
        mOriginFlipX = placeable != null && placeable.FlipX;

        mIsValidPosition.Value = false;
        mIsPlacing.Value = true;

        ShowPlacingHighlight();
    }

    // 들고 있는 것이 새로 꺼낸 대량 설치 가구(바닥타일/벽지)인지. 들고 있는 미리보기는 커서에 둔 채 지나가는 칸마다 놓는다(PlaceBulk).
    // - 바닥타일: 가구 오브젝트로 놓지 않고 층의 바닥 Tilemap에 칠한다. 칠해진 바닥은 집어서 옮기지 않는다(철거 후 다시 칠함).
    // - 벽지: 칸마다 벽지 오브젝트를 하나씩 놓는다. 다른 벽지가 붙어 있던 칸은 새 벽지로 바꿔 붙인다(이전 벽지는 그냥 치움 — 무제한 설치라 회수할 수량이 없다).
    public bool IsBulkPlacing => mIsPlacing.Value && mPlaceable != null && mPlaceable.PlacementId < 0 && mPlaceable.IsBulkPlaceable;

    // 들고 있는 가구가 벽에 붙는 가구인지(벽지 드래그 설치가 시작한 벽 줄을 유지하는 데 쓴다).
    public bool IsPlacingOnWall => mIsPlacing.Value && mPlaceable != null && mPlaceable.Surface == ePlacementSurface.Wall;

    // 들고 있는 가구가 차지하는 칸 수(회전 반영). 대량 설치가 footprint 간격으로 칸을 고르는 데 쓴다.
    public Vector2Int PlacingFootprint => mFootprint;

    // 월드 좌표 → 들고 있는 가구 footprint 기준 셀(좌하단). 들고 있지 않으면 false.
    public bool TryGetPlacingCell(Vector3 worldPos, out Vector3Int cell)
    {
        cell = default;
        if (!mIsPlacing.Value || mArea == null)
            return false;

        cell = mArea.GetFootprintOrigin(worldPos, mFootprint);
        return true;
    }

    // 사각형 채우기 범위 미리보기. UpdatePreview가 매번 미리보기를 지우므로 그 다음에 호출한다.
    public void ShowBulkFillPreview(IEnumerable<Vector3Int> cells)
    {
        if (mIsPlacing.Value && mArea != null)
            mArea.ShowFillPreview(cells, mFootprint);
    }

    #region Floor Role

    // 매장 전용 가구 제한 사용 여부. 테마 가구 일괄 교체(2026-12-23) 동안 꺼 두었다 — 켜면 IsStoreOnlyFurniture 규칙이 살아난다.
    // 테라스 전용 규칙(IsTerraceOnlyFurniture)은 언제나 쓴다.
    private static readonly bool sIsStoreRoleLimited = false;

    // 매장층에만 놓는 가구: 빵 테이블(진열)·계산대·키오스크·오븐. 테라스층에는 배치할 수 없다.
    public static bool IsStoreOnlyFurniture(int tid)
    {
        if (!sIsStoreRoleLimited)
            return false;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        if (row == null)
            return false;

        var type = row.FurnitureType;
        return type == CTable.eFurnitureType.DessertTable || type == CTable.eFurnitureType.Counter || type == CTable.eFurnitureType.Kiosk
            || type == CTable.eFurnitureType.Oven;
    }

    // 테라스층에만 놓는 가구: 좌석(의자)·휴식 테이블·수입 가구(자판기·포장마차). 매장층에는 배치할 수 없다.
    public static bool IsTerraceOnlyFurniture(int tid)
    {
        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        if (row == null)
            return false;

        var type = row.FurnitureType;
        return type == CTable.eFurnitureType.Stool || type == CTable.eFurnitureType.DiningTable
            || type == CTable.eFurnitureType.VendingMachine || type == CTable.eFurnitureType.FoodStall;
    }

    // 지금 보고 있는 층에 이 종류의 가구를 놓을 수 없는 까닭. 놓을 수 있으면 null.
    public static string GetPlaceLockReason(int tid, bool isSub)
    {
        int floor = GameInstance.Model.Floor.ViewingFloor.Value;
        if (!GameInstance.Model.Floor.IsCafeFloor(floor))
            return Localize.Get("Placement_CafeOnly");
        if (isSub)
            return null;
        if (GetFloorType(floor) == CTable.eFloorType.Terrace)
            return IsStoreOnlyFurniture(tid) ? Localize.Get("Placement_StoreOnly") : null;
        return IsTerraceOnlyFurniture(tid) ? Localize.Get("Placement_TerraceOnly") : null;
    }

    // 시설: 계산대·음료 픽업대·키오스크·계단실·출입구·우편함·연구대·가공 시설·자판기·포장마차. 층마다 저절로 놓이고 상점에서 팔지 않는다(테마는 커스텀에서 바꾼다).
    public static bool IsFacilityFurniture(int tid, bool isSub)
    {
        if (isSub)
            return false;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row != null && IsFacilityType(row.FurnitureType);
    }

    // 철거·보관할 수 없는 시설 = 그 층에 같은 종류 시설이 이것 하나뿐일 때(손님 동선이 끊기지 않게). 둘 이상이면 나머지는 일반 가구처럼 치울 수 있다.
    public bool IsProtectedFacility(PlaceableObject target)
    {
        if (target == null || !IsFacilityFurniture(target.FurnitureTid, target.IsSubFurniture))
            return false;
        return !mDicPlacedFurniture.TryGetValue(target.PlacementId, out var record) || IsLastFacility(record);
    }

    private bool IsLastFacility(PlacedFurnitureRecord targetRecord)
    {
        int key = GetFacilityKey(GameInstance.Table.Get<CTable.FurnitureRow>(targetRecord.Tid));
        int sameTypeCount = 0;
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.IsSub || record.Floor != targetRecord.Floor)
                continue;
            var row = GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid);
            if (row != null && GetFacilityKey(row) == key)
                sameTypeCount++;
        }
        return sameTypeCount <= 1;
    }

    // 같은 시설로 셀 기준. 가공 시설은 종류가 하나라 어느 시설(KitchenFacility Tid)인지로 나누고, 나머지는 가구 종류로 나눈다.
    private static int GetFacilityKey(CTable.FurnitureRow row)
    {
        if (row == null)
            return -1;
        if (row.FurnitureType == CTable.eFurnitureType.ProcessingMachine)
            return PROCESSING_MACHINE_KEY_BASE + (GameInstance.Model.Kitchen.GetByFurniture(row.Tid)?.Tid ?? 0);
        return (int)row.FurnitureType;
    }

    private const int PROCESSING_MACHINE_KEY_BASE = 100000;

    private static bool IsFacilityType(CTable.eFurnitureType type)
    {
        return type == CTable.eFurnitureType.Counter || type == CTable.eFurnitureType.PickupTable || type == CTable.eFurnitureType.Kiosk
            || type == CTable.eFurnitureType.Stairwell || type == CTable.eFurnitureType.Exit
            || type == CTable.eFurnitureType.RecipeLab || type == CTable.eFurnitureType.Mailbox
            || type == CTable.eFurnitureType.ProcessingMachine || TerraceModel.IsShop(type);
    }

    // 층 종류별 필수 시설. 매장 = 계산대·픽업대·키오스크·계단실·출입구, 테라스 = 계단실·출입구(퇴장·층 이동)·자판기·포장마차,
    // 조리실(손님 없음) = 레시피 연구대 + 가공 시설 3개(KitchenFacility.csv — GetMissingKitchenFacilities).
    // 1F(기본 개방 매장층)에는 우편함(배달)이 더 붙는다. 오븐은 유저가 원하는 자리에 놓으므로 필수가 아니다.
    private static readonly CTable.eFurnitureType[] STORE_FACILITY_TYPES =
        { CTable.eFurnitureType.Counter, CTable.eFurnitureType.PickupTable, CTable.eFurnitureType.Kiosk, CTable.eFurnitureType.Stairwell,
          CTable.eFurnitureType.Exit };
    private static readonly CTable.eFurnitureType[] TERRACE_FACILITY_TYPES =
        { CTable.eFurnitureType.Stairwell, CTable.eFurnitureType.Exit, CTable.eFurnitureType.VendingMachine, CTable.eFurnitureType.FoodStall };
    private static readonly CTable.eFurnitureType[] KITCHEN_FACILITY_TYPES =
        { CTable.eFurnitureType.RecipeLab };
    private static readonly CTable.eFurnitureType[] MAIN_FLOOR_FACILITY_TYPES =
        { CTable.eFurnitureType.Mailbox };

    private static CTable.eFloorType GetFloorType(int floor)
    {
        var row = GameInstance.Table.Get<CTable.FloorRow>(floor);
        return row != null ? row.FloorType : CTable.eFloorType.Store;
    }

    // 1F = 매장층 중 해금 순서 0(처음부터 열린 층). 층 ID를 박지 않고 Floor.csv로 판정한다.
    private static bool IsMainStoreFloor(int floor)
    {
        var row = GameInstance.Table.Get<CTable.FloorRow>(floor);
        return row != null && row.FloorType == CTable.eFloorType.Store && row.UnlockOrder == 0;
    }

    #endregion

    #region Wallpaper

    // 벽지(FurnitureType=벽)인지.
    public static bool IsWallpaperFurniture(int tid, bool isSub)
    {
        if (isSub)
            return false;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row != null && row.FurnitureType == CTable.eFurnitureType.Wall;
    }

    // 새로 꺼낸 벽지를 들고 있는 동안에는 다른 벽지가 붙은 칸도 놓을 수 있는 칸으로 본다(바꿔 붙이기). 그 밖에는 null(겹치면 무효).
    private System.Func<int, bool> GetPlacingReplacePredicate()
    {
        if (!IsBulkPlacing || !IsWallpaperFurniture(mPlaceable.FurnitureTid, false))
            return null;

        return placementId => mDicPlacedFurniture.TryGetValue(placementId, out var record) && IsWallpaperFurniture(record.Tid, record.IsSub);
    }

    // origins마다 들고 있는 벽지를 하나씩 놓는다. 같은 칸에 같은 벽지가 이미 있으면 건너뛰고, 다른 벽지는 치운 뒤 놓는다.
    private int PlaceWallpapers(IReadOnlyList<Vector3Int> origins)
    {
        var prefab = LoadFurniturePrefab(mPlaceable.FurnitureTid, false);
        if (prefab == null)
            return 0;

        int tid = mPlaceable.FurnitureTid;
        var canReplace = GetPlacingReplacePredicate();
        int placed = 0;
        foreach (var origin in origins)
        {
            if (!mArea.IsBasePlacementValidAt(origin, mFootprint, mPlaceable.Surface, mPlaceable.LayoutOrder, canReplace))
                continue;

            var occupantIds = mArea.GetBaseOccupantIds(origin, mFootprint, mPlaceable.LayoutOrder);
            var cell = new Vector2Int(origin.x, origin.y);
            // 같은 칸에 같은 벽지가 같은 모양(좌우반전 포함)으로 이미 있으면 건너뛴다. 반전만 다르면 새 모양으로 바꿔 붙인다.
            if (occupantIds.Count == 1 && mDicPlacedFurniture.TryGetValue(occupantIds[0], out var existing) &&
                existing.Tid == tid && existing.Cell == cell && existing.Direction == mPlaceable.Direction && existing.FlipX == mPlaceable.FlipX)
                continue;

            var undo = GetOpenUndoGroup();
            foreach (int occupantId in occupantIds)
            {
                // 같은 드래그에서 방금 붙인 벽지를 다시 덮었으면 "추가"에서만 빼고 "치움"으로 기록하지 않는다(되돌리면 원래 빈 벽이어야 한다).
                if (undo.AddedIds.Remove(occupantId))
                {
                    RemovePlacedObject(occupantId);
                    continue;
                }
                if (mDicPlacedFurniture.TryGetValue(occupantId, out var replaced))
                    undo.RemovedRecords.Add(new KeyValuePair<int, PlacedFurnitureRecord>(occupantId, replaced.Clone()));
                RemovePlacedObject(occupantId);
            }

            var position = mArea.GetFootprintCenterWorld(origin, mFootprint, mTarget.position.z);
            var instance = Object.Instantiate(prefab, position, Quaternion.identity, mArea.transform);
            var placeable = instance.GetComponent<PlaceableObject>();
            if (placeable == null)
            {
                Object.Destroy(instance);
                continue;
            }

            placeable.SetFurnitureTid(tid);
            placeable.SetOrientation(mPlaceable.Direction, mPlaceable.FlipX);
            placeable.SetArea(mArea);
            placeable.SetPlacementId(RegisterPlacement(tid, position, mArea.Floor, cell, placeable.Direction, placeable.FlipX, notify: false));
            undo.AddedIds.Add(placeable.PlacementId);
            mArea.OccupyBase(position, placeable.Footprint, placeable.PlacementId, placeable.GroupId, placeable.LayoutOrder,
                placeable.AccessOffsets, placeable.ClearanceOffsets);
            placed++;
        }

        // 벽지는 손님 동선과 무관하고(PlacedLayoutChanged 불필요), 무제한 설치라 목록의 보관 수량도 바뀌지 않는다(InventoryVersion 불필요).
        // 드래그 중 매 프레임 씬 전체 동선 재수집·목록 갱신이 일어나지 않도록 둘 다 알리지 않는다.
        if (placed > 0)
            Physics2D.SyncTransforms();
        return placed;
    }

    // 배치된 가구 하나를 씬과 배치 기록에서 지운다(벽지 바꿔 붙이기). 오브젝트를 못 찾아도 기록과 칸 점유는 지운다.
    private void RemovePlacedObject(int placementId)
    {
        var target = PlaceableObject.FindByPlacementId(mArea, placementId);
        if (target != null)
            ReleasePlacedObject(target);
        else
            mArea.ReleaseByPlacementId(placementId);

        mDicPlacedFurniture.Remove(placementId);
    }

    #endregion

    #region Floor Tiles

    // 바닥타일(FurnitureType=타일)인지. 바닥타일은 가구 배치 기록 대신 층별 바닥 칸 기록(mFloorTiles)으로 다룬다.
    public static bool IsFloorTileFurniture(int tid, bool isSub)
    {
        if (isSub)
            return false;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row != null && row.FurnitureType == CTable.eFurnitureType.Tile;
    }

    // 들고 있는 대량 설치 가구를 cells(footprint 기준 셀)마다 놓는다. 놓을 수 없는 칸과 이미 같은 종류인 칸은 건너뛰고,
    // 다른 종류가 있던 칸은 덮어쓴다. 꺼낼 때 산 무제한 설치 가구라 골드가 들지 않는다. 반환값 = 새로 놓은 칸 수.
    public int PlaceBulk(IReadOnlyList<Vector3Int> cells)
    {
        if (!IsBulkPlacing || mArea == null || cells == null || cells.Count == 0)
            return 0;

        return IsFloorTileFurniture(mPlaceable.FurnitureTid, false)
            ? PaintFloorTiles(mArea, mPlaceable.FurnitureTid, cells, mFootprint, GetOpenUndoGroup())
            : PlaceWallpapers(cells);
    }

    // 철거 모드에서 커서 아래의 칠해진 바닥 칸. 바닥타일은 오브젝트가 없어 PlaceableObject 대신 칸으로 찾는다.
    public bool TryGetFloorTileAt(Vector3 worldPos, out TilePlacementArea area, out Vector3Int cell)
    {
        cell = default;
        area = TilePlacementArea.FindContaining(worldPos);
        if (area == null)
            return false;

        cell = area.WorldToCell(worldPos);
        return HasFloorTileRecord(area.Floor, cell);
    }

    // 칠해진 바닥 칸 하나를 지운다. 무제한 설치 가구라 보관함으로 회수할 수량은 없다. 들고 있는 동안에는 하지 않는다.
    // 그림이 아니라 기록으로 판단한다 — 아트 설정이 빠져 그려지지 않은 칸도 지울 수 있게.
    public bool EraseFloorTile(TilePlacementArea area, Vector3Int cell)
    {
        var key = new Vector2Int(cell.x, cell.y);
        if (area == null || mIsPlacing.Value || !mFloorTiles.TryGetValue(area.Floor, out var floorTiles) ||
            !floorTiles.TryGetValue(key, out int erasedTid))
            return false;

        floorTiles.Remove(key);
        RecordFloorTileBefore(GetOpenUndoGroup(), area.Floor, key, erasedTid);
        area.EraseFloorTile(cell);
        return true;
    }

    private bool HasFloorTileRecord(int floor, Vector3Int cell)
    {
        return mFloorTiles.TryGetValue(floor, out var floorTiles) && floorTiles.ContainsKey(new Vector2Int(cell.x, cell.y));
    }

    public IEnumerable<(int floor, Vector2Int cell, int tid)> GetAllFloorTiles()
    {
        foreach (var floorPair in mFloorTiles)
        {
            foreach (var cellPair in floorPair.Value)
                yield return (floorPair.Key, cellPair.Key, cellPair.Value);
        }
    }

    // 세이브 복원 전용. 그림은 RespawnSavedFurniture에서 층 영역을 찾은 뒤 칠한다.
    public void RestoreFloorTile(int floor, Vector2Int cell, int tid)
    {
        GetOrCreateFloorTiles(floor)[cell] = tid;
    }

    // origins = footprint 기준 셀(좌하단). 1×1보다 큰 바닥타일이면 footprint 칸을 모두 칠한다.
    // undo가 있으면 바뀌는 칸의 이전 값을 기록한다(배치 화면 드래그 칠하기). 층 기본 배치는 기록하지 않는다.
    private int PaintFloorTiles(TilePlacementArea area, int tid, IReadOnlyList<Vector3Int> origins, Vector2Int footprint, PlacementUndoEntry undo = null)
    {
        var tile = GetFurnitureVisual(tid, false)?.FloorTile;
        if (tile == null)
        {
            Logger.Warning($"[PlacementModel] 바닥타일 아트 설정에 칠할 타일이 없습니다. Tid={tid}");
            return 0;
        }

        var floorTiles = GetOrCreateFloorTiles(area.Floor);
        var painted = new List<Vector3Int>();
        foreach (var origin in origins)
        {
            for (int x = 0; x < footprint.x; x++)
            {
                for (int y = 0; y < footprint.y; y++)
                {
                    var cell = new Vector3Int(origin.x + x, origin.y + y, 0);
                    var key = new Vector2Int(cell.x, cell.y);
                    // 같은 종류가 기록돼 있어도 그려져 있지 않으면(아트 설정이 늦게 채워진 경우 등) 다시 칠한다.
                    if (!area.IsFloorPaintable(cell) || (floorTiles.TryGetValue(key, out int current) && current == tid && area.HasFloorTile(cell)))
                        continue;

                    if (undo != null)
                        RecordFloorTileBefore(undo, area.Floor, key, floorTiles.TryGetValue(key, out int before) ? before : 0);
                    floorTiles[key] = tid;
                    painted.Add(cell);
                }
            }
        }

        area.SetFloorTiles(painted, tile);
        return painted.Count;
    }

    // 저장된 바닥 칸을 층 영역마다 종류별로 한 번에 칠한다. 영역이나 칠할 타일을 못 찾은 칸은 기록만 남는다.
    private void RespawnFloorTiles(TilePlacementArea[] allAreas)
    {
        foreach (var floorPair in mFloorTiles)
        {
            var area = System.Array.Find(allAreas, a => a != null && a.Floor == floorPair.Key);
            if (area == null)
            {
                Logger.Warning($"[PlacementModel] {floorPair.Key}층의 TilePlacementArea를 찾지 못해 바닥타일을 그리지 못했습니다.");
                continue;
            }

            foreach (var group in floorPair.Value.GroupBy(pair => pair.Value))
            {
                var tile = GetFurnitureVisual(group.Key, false)?.FloorTile;
                if (tile == null)
                {
                    Logger.Warning($"[PlacementModel] 바닥타일 아트 설정에 칠할 타일이 없습니다. Tid={group.Key}");
                    continue;
                }

                area.SetFloorTiles(group.Select(pair => new Vector3Int(pair.Key.x, pair.Key.y, 0)).ToList(), tile);
            }
        }
    }

    private Dictionary<Vector2Int, int> GetOrCreateFloorTiles(int floor)
    {
        if (!mFloorTiles.TryGetValue(floor, out var floorTiles))
        {
            floorTiles = new Dictionary<Vector2Int, int>();
            mFloorTiles[floor] = floorTiles;
        }
        return floorTiles;
    }

    #endregion

    // 배치 중인 가구가 회전 가능한지(확정/취소 팝업의 회전 버튼, 조작 안내 표시용).
    public bool CanRotatePlacing => mIsPlacing.Value && mPlaceable != null && mPlaceable.CanRotate;
    // 배치 중인 가구의 회전 방식(조작 안내에서 "회전"/"좌우 반전" 문구를 고르는 데 쓴다). 배치 중이 아니면 None.
    public CTable.eFurnitureOrientMode PlacingOrientMode => mIsPlacing.Value && mPlaceable != null ? mPlaceable.OrientMode : CTable.eFurnitureOrientMode.None;

    // 배치 중인 가구에 R 한 번(회전 버튼 / R키) — 회전 방식에 따라 시계 방향 90° 회전 또는 좌우반전(PlaceableObject.RotateNext).
    // footprint 가로·세로와 손님 칸/비워둘 칸이 바뀔 수 있으므로 강조 칸과 유효 위치를 다시 계산한다.
    public void RotatePlacing()
    {
        if (!CanRotatePlacing || mTarget == null || mArea == null)
            return;

        mPlaceable.RotateNext();
        mFootprint = mPlaceable.Footprint;

        ShowPlacingHighlight();
        UpdatePreview(mTarget.position);
    }

    // 놓을 수 있는 칸(면/레이어/그룹 조건)을 드래그 동안 강조한다.
    private void ShowPlacingHighlight()
    {
        if (mPlaceable != null && mPlaceable.IsSubFurniture)
            mArea.ShowSubHighlight(mFootprint, mPlaceable.AllowedGroupId, mPlaceable.PlacementId);
        else if (mPlaceable != null)
            mArea.ShowBaseHighlight(mFootprint, mPlaceable.Surface, mPlaceable.LayoutOrder, mPlaceable.PlacementId, mPlaceable.AccessOffsets, mPlaceable.ClearanceOffsets,
                GetPlacingReplacePredicate());

        RefreshPlacementPreview();
    }

    // 들고 있는 가구를 worldPos(커서 위치) 근처 칸에 맞춘다. z는 가구 원래 깊이를 유지한다(호출부는 화면→월드 좌표만 넘기면 됨).
    public void UpdatePreview(Vector3 worldPos)
    {
        if (!mIsPlacing.Value || mTarget == null || mArea == null)
            return;

        worldPos.z = mTarget.position.z;

        bool isValid;
        Vector3 snappedPos;

        if (mPlaceable != null && mPlaceable.IsSubFurniture)
            isValid = mArea.TryGetSnappedPositionForSub(worldPos, mFootprint, mPlaceable.AllowedGroupId, mPlaceable.PlacementId, out snappedPos);
        else
            isValid = mArea.TryGetSnappedPositionForBase(worldPos, mFootprint, mPlaceable != null ? mPlaceable.PlacementId : -1,
                mPlaceable != null ? mPlaceable.Surface : ePlacementSurface.Floor, mPlaceable != null ? mPlaceable.LayoutOrder : 0,
                mPlaceable != null ? mPlaceable.AccessOffsets : null, mPlaceable != null ? mPlaceable.ClearanceOffsets : null, out snappedPos,
                GetPlacingReplacePredicate());

        // 층 역할: 매장층(B2~1F) = 빵 진열·결제, 테라스(T1~T3) = 구입한 것을 들고 올라와 쉬는 공간 + 테라스 전용 가구 수입.
        // 반대쪽 층 전용 가구는 칸에는 맞춰 보여 주되 붉게 표시하고 확정할 수 없다.
        bool isBlockedByFloorRole = false;
        if (mPlaceable != null && !mPlaceable.IsSubFurniture)
        {
            int tid = mPlaceable.FurnitureTid;
            isBlockedByFloorRole = mArea.IsTerrace ? IsStoreOnlyFurniture(tid) : IsTerraceOnlyFurniture(tid);
        }

        mIsValidPosition.Value = isValid && !isBlockedByFloorRole;
        mTarget.position = isValid ? snappedPos : worldPos;

        RefreshPlacementPreview();
    }

    // 들고 있는 가구가 덮을 칸을 가구를 따라 표시한다(놓을 수 있으면 초록, 막혔으면 붉은색). 손님 칸/비워둘 칸도 함께 칠한다.
    private void RefreshPlacementPreview()
    {
        if (mArea == null || mTarget == null || mPlaceable == null || mPlaceable.IsSubFurniture)
            return;

        mArea.ShowPlacementPreview(mArea.GetFootprintOrigin(mTarget.position, mFootprint), mFootprint, mPlaceable.AccessOffsets, mPlaceable.ClearanceOffsets, mIsValidPosition.Value);
    }

    // 들고 있는 가구를 지금 자리에 놓는다. 놓지 못했으면(막힌 칸, 골드 부족) false이고 계속 들고 있다.
    public bool Confirm()
    {
        if (!mIsPlacing.Value || !mIsValidPosition.Value)
            return false;

        var placeable = mPlaceable;
        int buyLeft = 0;
        if (placeable != null && placeable.FurnitureTid > 0)
        {
            var origin = mArea.GetFootprintOrigin(mTarget.position, mFootprint);
            var cell = new Vector2Int(origin.x, origin.y);

            // 새로 꺼낸 대량 설치 가구(확정 버튼)는 들고 있는 미리보기 대신 그 칸에 놓은 뒤(바닥타일은 칠함) 미리보기를 치운다.
            if (IsBulkPlacing)
            {
                PlaceBulk(new[] { origin });
                Cancel();
                return true;
            }

            // [배치 하기]는 자리를 정하는 지금 골드를 쓴다. 그 사이 골드가 모자라졌으면 들고 있는 채로 알려 준다.
            if (mIsBuying)
            {
                if (!GameInstance.Model.Item.TrySpendGold(GetPrice(placeable.FurnitureTid, placeable.IsSubFurniture)))
                {
                    GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NotEnoughGold"));
                    return false;
                }
                AddOwned(placeable.FurnitureTid, placeable.IsSubFurniture, placeable.ColorIndex);
                mIsBuying = false;
                buyLeft = mBuyLeft - 1;
            }

            var undo = new PlacementUndoEntry();
            bool isNew = placeable.PlacementId < 0;
            if (isNew)
            {
                placeable.SetPlacementId(RegisterPlacement(placeable.FurnitureTid, mTarget.position, mArea.Floor, cell, placeable.Direction, placeable.FlipX,
                    placeable.IsSubFurniture, colorIndex: placeable.ColorIndex));
                undo.AddedIds.Add(placeable.PlacementId);
            }
            else
            {
                UpdatePlacementPosition(placeable.PlacementId, mTarget.position, mArea.Floor, cell, placeable.Direction, placeable.FlipX);
                // 제자리에 같은 방향으로 다시 놓았으면 되돌릴 것이 없다.
                if (mHoldingMoveBefore != null && (mHoldingMoveBefore.Cell != cell || mHoldingMoveBefore.Floor != mArea.Floor
                    || mHoldingMoveBefore.Direction != placeable.Direction || mHoldingMoveBefore.FlipX != placeable.FlipX))
                    undo.MovedFrom.Add(new KeyValuePair<int, PlacedFurnitureRecord>(placeable.PlacementId, mHoldingMoveBefore));
            }
            PushUndo(undo);
            mSelected.Value = new SelectedFurniture(placeable.FurnitureTid, placeable.IsSubFurniture, placeable.PlacementId, placeable.ColorIndex);

            if (placeable.IsSubFurniture)
                mArea.OccupySub(mTarget.position, mFootprint, placeable.PlacementId);
            else
                mArea.OccupyBase(mTarget.position, mFootprint, placeable.PlacementId, placeable.GroupId, placeable.LayoutOrder,
                    placeable.AccessOffsets, placeable.ClearanceOffsets);

            if (isNew)
                NotifyPlaced(placeable);
            GameInstance.Save.RequestSave();
        }

        mArea?.HideHighlight();
        mTarget = null;
        mPlaceable = null;
        mArea = null;
        mHoldingMoveBefore = null;
        mIsPlacing.Value = false;

        // 여러 개를 샀으면 다음 것을 이어서 든다.
        if (buyLeft > 0)
            TryBeginPurchase(placeable.FurnitureTid, placeable.IsSubFurniture, placeable.ColorIndex, buyLeft);
        return true;
    }

    // 배치 id가 정해진 가구의 부품(진열대·오븐·자판기 등)을 모델에 연결한다.
    private static void NotifyPlaced(PlaceableObject placeable)
    {
        foreach (var behaviour in placeable.GetComponents<IPlacedBehaviour>())
            behaviour.OnPlaced(placeable.PlacementId);
    }

    public void Cancel()
    {
        if (!mIsPlacing.Value)
            return;

        var placeable = mPlaceable;
        CloseUndoGroup();
        mHoldingMoveBefore = null;
        mIsBuying = false;
        // 새로 꺼낸 가구를 내려놓지 않고 취소하면 선택할 가구가 없다(옮기던 가구는 원위치에 있으니 선택을 유지한다).
        if (placeable == null || placeable.PlacementId < 0)
            mSelected.Value = SelectedFurniture.None;

        // 아직 한 번도 확정된 적 없는(방금 사거나 보관함에서 꺼낸) 가구를 취소하면 오브젝트만 제거한다.
        // 보유 수는 그대로라 보관 중으로 돌아간다.
        if (placeable != null && placeable.FurnitureTid > 0 && placeable.PlacementId < 0)
        {
            mArea?.HideHighlight();
            mTarget = null;
            mPlaceable = null;
            mArea = null;
            mIsPlacing.Value = false;

            Object.Destroy(placeable.gameObject);
            Physics2D.SyncTransforms();
            return;
        }

        if (mTarget != null)
            mTarget.position = mOriginPosition;

        // 드래그 중 돌렸거나 뒤집었다면 시작 상태로 되돌린다(footprint/손님 칸/비워둘 칸도 같이 복원).
        if (placeable != null && (placeable.Direction != mOriginDirection || placeable.FlipX != mOriginFlipX))
        {
            placeable.SetOrientation(mOriginDirection, mOriginFlipX);
            mFootprint = placeable.Footprint;
        }

        // 이미 확정됐던 걸 재드래그하다 취소한 경우 — BeginPlacement에서 해제했던 점유를 원래 위치에 복원한다.
        if (placeable != null && placeable.PlacementId >= 0 && mArea != null)
        {
            if (placeable.IsSubFurniture)
                mArea.OccupySub(mOriginPosition, mFootprint, placeable.PlacementId);
            else
                mArea.OccupyBase(mOriginPosition, mFootprint, placeable.PlacementId, placeable.GroupId, placeable.LayoutOrder,
                    placeable.AccessOffsets, placeable.ClearanceOffsets);
        }

        mArea?.HideHighlight();
        mTarget = null;
        mPlaceable = null;
        mArea = null;
        mIsPlacing.Value = false;

        Physics2D.SyncTransforms();
    }

    #region Furniture Spawn

    // 가구 목록(가구 단위, 색 구분 없음) — 똘이의 가구 탭과 배치 화면의 가진 가구(BuildPlacementCardData)의 바탕.
    // category가 All이 아니면 그 탭(표의 Category)에 속한 가구만 돌려준다.
    public List<FurnitureItemData> BuildFurnitureShopData(CTable.eFurnitureCategory category = CTable.eFurnitureCategory.All)
    {
        var dataList = new List<FurnitureItemData>();

        var furnitureGroup = GameInstance.Table.GetTable<CTable.FurnitureRow>();
        if (furnitureGroup != null)
        {
            foreach (var row in furnitureGroup.All.Values)
            {
                dataList.Add(new FurnitureItemData { Tid = row.Tid, Name = row.Name, Desc = row.Desc, Price = row.Price, IsSub = false,
                    Category = row.Category, Width = Mathf.Max(1, row.Width), Height = Mathf.Max(1, row.Height),
                    StoredCount = GetStoredCount(row.Tid, false), IsUnlimitedUnlocked = IsUnlimitedUnlocked(row.Tid, false), OwnedCount = GetOwnedCount(row.Tid, false) });
            }
        }

        var subFurnitureGroup = GameInstance.Table.GetTable<CTable.SubFurnitureRow>();
        if (subFurnitureGroup != null)
        {
            foreach (var row in subFurnitureGroup.All.Values)
                dataList.Add(new FurnitureItemData { Tid = row.Tid, Name = row.Name, Desc = row.Desc, Price = row.Price, IsSub = true,
                    Category = row.Category, Width = Mathf.Max(1, row.Width), Height = Mathf.Max(1, row.Height),
                    StoredCount = GetStoredCount(row.Tid, true), OwnedCount = GetOwnedCount(row.Tid, true) });
        }

        if (category != CTable.eFurnitureCategory.All)
            dataList.RemoveAll(data => data.Category != category);

        return dataList;
    }

    // 똘이가 파는 가구인지. 시설(테라스의 자판기·포장마차 포함)은 저절로 놓이고, 오븐은 시설 업그레이드로 늘린다.
    public static bool IsSoldInShop(int tid, bool isSub)
    {
        if (GetPrice(tid, isSub) <= 0)
            return false;
        if (isSub)
            return true;

        var type = GameInstance.Table.Get<CTable.FurnitureRow>(tid)?.FurnitureType;
        return type.HasValue && !IsFacilityType(type.Value) && type != CTable.eFurnitureType.Oven;
    }

    // [구매만 하기] — 골드를 바로 쓰고 보관함에 넣는다.
    public bool TryBuyToStorage(int tid, bool isSub, int colorIndex, int count)
    {
        long price = GetPrice(tid, isSub);
        if (price < 0 || count <= 0 || IsUnlimitedFurniture(tid, isSub))
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(price * count))
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NotEnoughGold"));
            return false;
        }

        AddOwned(tid, isSub, colorIndex, count);
        GameInstance.Save.RequestSave();
        return true;
    }

    // [배치 하기] — 가구를 들고 배치 모드로 간다. 골드는 자리를 정하는 순간(Confirm) 하나씩 쓴다. 그만 놓으면 남은 것은 사지 않는다.
    public bool TryBeginPurchase(int tid, bool isSub, int colorIndex, int count = 1)
    {
        long price = GetPrice(tid, isSub);
        if (price < 0 || IsUnlimitedFurniture(tid, isSub))
            return false;
        if (GameInstance.Model.Item.Gold < price)
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NotEnoughGold"));
            return false;
        }

        if (!TryHold(tid, isSub, colorIndex))
            return false;
        mIsBuying = true;
        mBuyLeft = count;
        return true;
    }

    // 바닥·벽지 [사기] — 처음이면 골드를 쓰고, 지금 있는 층 전체에 바로 깐다. 이미 산 것은 비용 없이 다시 깐다.
    public bool TryBuyAndApplyToFloor(int tid)
    {
        var area = GetViewingFloorArea();
        if (!IsUnlimitedFurniture(tid, false) || area == null || !GameInstance.Model.Floor.IsCafeFloor(area.Floor))
            return false;

        if (!IsUnlimitedUnlocked(tid, false))
        {
            if (!GameInstance.Model.Item.TrySpendGold(GetPrice(tid, false)))
            {
                GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NotEnoughGold"));
                return false;
            }
            AddOwned(tid, false, 0);
        }

        if (mIsPlacing.Value)
            Cancel();
        if (!TryHold(tid, false, 0))
            return false;

        PlaceBulk(GetFillOrigins());
        Cancel();
        GameInstance.Save.RequestSave();
        return true;
    }

    // 들고 있는 바닥타일·벽지를 층 전체에 깔 때의 기준 칸(겹치지 않게 footprint 간격으로 고른다).
    private List<Vector3Int> GetFillOrigins()
    {
        var min = mArea.WorldToCell(mArea.Bounds.min);
        var max = mArea.WorldToCell(mArea.Bounds.max);
        bool isWall = mPlaceable.Surface == ePlacementSurface.Wall;
        var canReplace = GetPlacingReplacePredicate();
        var covered = new HashSet<Vector3Int>();
        var origins = new List<Vector3Int>();
        for (int y = min.y; y <= max.y; y++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                var origin = new Vector3Int(x, y, 0);
                bool isUsable = isWall
                    ? mArea.IsBasePlacementValidAt(origin, mFootprint, mPlaceable.Surface, mPlaceable.LayoutOrder, canReplace)
                    : mArea.IsFloorPaintable(origin);
                if (!isUsable)
                    continue;

                var cells = new List<Vector3Int>();
                for (int dx = 0; dx < mFootprint.x; dx++)
                {
                    for (int dy = 0; dy < mFootprint.y; dy++)
                        cells.Add(origin + new Vector3Int(dx, dy, 0));
                }
                if (cells.Any(covered.Contains))
                    continue;

                covered.UnionWith(cells);
                origins.Add(origin);
            }
        }
        return origins;
    }

    // 시설 업그레이드로 오븐 최대 수가 늘 때 함께 오는 오븐. 이미 놓은 오븐과 같은 테마로 준다.
    public void GrantDefaultOven()
    {
        int tid = mDicPlacedFurniture.Values.FirstOrDefault(r => GetFurnitureType(r) == CTable.eFurnitureType.Oven)?.Tid
            ?? SkinModel.GetSkins(CTable.eFurnitureType.Oven).FirstOrDefault()?.Tid ?? 0;
        if (tid != 0)
            AddOwned(tid, false, 0);
    }

    // 시설의 테마를 바꾼다(SkinModel). 배치 id는 그대로 두고 가구 종류만 갈아 끼운다.
    // 칸 수가 다르면(ㄷ자 계산대) 앞줄 가운데를 맞춘 자리에서 가장 가까운 빈자리에 놓고, 놓을 자리가 없으면 원래대로 두고 false.
    public bool ChangeSkin(int placementId, int newTid)
    {
        if (!mDicPlacedFurniture.TryGetValue(placementId, out var record) || record.IsSub)
            return false;
        if (mIsPlacing.Value)
            Cancel();

        var allAreas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        var area = FindAreaByFloor(allAreas, record.Floor);
        var target = area != null ? PlaceableObject.FindByPlacementId(area, placementId) : null;
        int oldTid = record.Tid;
        if (target != null)
            ReleaseObject(target);

        var (oldCell, oldPosition, oldDirection, oldFlipX) = (record.Cell, record.Position, record.Direction, record.FlipX);
        var oldFootprint = GetRotatedFootprint(oldTid, oldDirection);
        var newFootprint = GetRotatedFootprint(newTid, oldDirection);
        record.Tid = newTid;
        bool isSpawned = area == null || oldFootprint == newFootprint
            ? SpawnRecord(placementId, record, allAreas, validate: false)
            : TrySpawnNearCell(placementId, record, oldCell + new Vector2Int((oldFootprint.x - newFootprint.x) / 2, 0), area, allAreas);
        if (!isSpawned)
        {
            record.Tid = oldTid;
            (record.Cell, record.Position, record.Direction, record.FlipX) = (oldCell, oldPosition, oldDirection, oldFlipX);
            SpawnRecord(placementId, record, allAreas, validate: false);
            return false;
        }

        if (!record.Fixed)
        {
            var oldKey = (false, oldTid, record.ColorIndex);
            if (mOwnedFurniture.TryGetValue(oldKey, out int count))
            {
                if (count > 1) mOwnedFurniture[oldKey] = count - 1;
                else mOwnedFurniture.Remove(oldKey);
            }
            AddOwned(newTid, false, record.ColorIndex, notify: false);
        }

        Physics2D.SyncTransforms();
        mInventoryVersion.Value++;
        mPlacedLayoutChanged.OnNext(Unit.Default);
        return true;
    }

    // 표의 칸 수를 놓인 방향으로 돌린 것.
    private static Vector2Int GetRotatedFootprint(int tid, CTable.eFurnitureDirection direction)
    {
        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        var size = new Vector2Int(Mathf.Max(1, row?.Width ?? 1), Mathf.Max(1, row?.Height ?? 1));
        return (int)direction % 2 == 0 ? size : new Vector2Int(size.y, size.x);
    }

    // 표의 골드 비용. 표에 없으면 -1.
    public static long GetPrice(int tid, bool isSub)
    {
        if (isSub)
            return GameInstance.Table.Get<CTable.SubFurnitureRow>(tid)?.Price ?? -1;
        return GameInstance.Table.Get<CTable.FurnitureRow>(tid)?.Price ?? -1;
    }

    // 배치 화면의 가진 가구 — 보관 중인 그 색 가구(또는 이미 산 바닥타일·벽지)를 꺼내 든다.
    public bool TryPlaceStored(FurnitureItemData data)
    {
        if (data == null)
            return false;

        bool hasUnit = IsUnlimitedFurniture(data.Tid, data.IsSub)
            ? IsUnlimitedUnlocked(data.Tid, data.IsSub)
            : GetStoredCount(data.Tid, data.IsSub, data.ColorIndex) > 0;
        return hasUnit && TryHold(data.Tid, data.IsSub, data.ColorIndex);
    }

    // 새 가구를 만들어 든다. 지금 보고 있는 층에 놓을 수 없으면 까닭을 알려 주고 false.
    private bool TryHold(int tid, bool isSub, int colorIndex)
    {
        // 층마다 별도 TilePlacementArea가 있으므로 "지금 카메라가 보고 있는 층"에 배치한다.
        var area = GetViewingFloorArea();
        string lockReason = area == null ? Localize.Get("Placement_CafeOnly") : GetPlaceLockReason(tid, isSub);
        if (lockReason != null)
        {
            GameInstance.Model.Alert.ShowRefusal(lockReason);
            return false;
        }

        // 층마다 놓을 수 있는 가구 수(Floor.csv MaxPlacement)를 넘지 않게 한다. 바닥타일·벽지는 세지 않는다.
        bool isUnlimited = IsUnlimitedFurniture(tid, isSub);
        if (!isUnlimited && IsFloorFull(area.Floor))
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Format("Placement_FloorFull", GetMaxPlacement(area.Floor)));
            return false;
        }

        // 오븐은 층과 관계없이 최대 수까지만 놓는다.
        if (!isSub && GameInstance.Table.Get<CTable.FurnitureRow>(tid)?.FurnitureType == CTable.eFurnitureType.Oven
            && GetPlacementIds(CTable.eFurnitureType.Oven).Count >= GameInstance.Model.Oven.OvenMax.Value)
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Format("Placement_OvenFull", GameInstance.Model.Oven.OvenMax.Value));
            return false;
        }

        var prefab = LoadFurniturePrefab(tid, isSub);
        if (prefab == null)
            return false;

        // 다른 가구를 들고 있으면 그 가구를 취소하고 새 가구로 바꿔 든다(새로 꺼낸 것 → 보관함, 옮기던 것 → 원위치).
        // 새 가구를 꺼낼 수 있는지(영역/프리팹/보관품)를 먼저 확인한 뒤에 취소해야 실패했을 때 들고 있던 가구가 사라지지 않는다.
        if (mIsPlacing.Value)
            Cancel();

        // 층별 TilePlacementArea 오브젝트 아래에 생성해서 씬 계층 구조에서 어느 층 소속인지 바로 보이게 한다.
        var instance = Object.Instantiate(prefab, area.Bounds.center, Quaternion.identity, area.transform);
        var placeable = instance.GetComponent<PlaceableObject>();

        if (isSub)
            placeable.SetSubFurnitureTid(tid);
        else
            placeable.SetFurnitureTid(tid);
        // 선택 가구(BeginPlacement)가 색을 읽으므로 들기 전에 색을 정한다.
        placeable.SetColor(isUnlimited ? 0 : colorIndex);

        placeable.BeginPlacementFromSpawn(area);
        InitFacilityBehaviours(instance);
        return true;
    }

    // 세이브에 저장된 배치 목록을 그대로 씬에 재생성한다. 드래그/골드 소모가 필요 없는 복원 전용 경로.
    // 씬의 TilePlacementArea/WaypointGroup이 등록된 뒤(UIRootLobby.Init)에 호출해야 한다.
    public void RespawnSavedFurniture()
    {
        // 층마다 별도 TilePlacementArea가 있어 "아무 영역이나 하나" 쓰면 안 된다 — 저장된 층(Floor)의 영역에 연결하고
        // 위치는 그 영역의 셀(Cell)로 다시 계산한다. 그래야 칸 배치/Grid 위치가 바뀌어도 가구가 같은 칸에 놓인다.
        // Floor가 없는 구 세이브(월드 좌표만 저장)는 저장 좌표를 포함하는 영역을 찾아 층/셀을 역산해 채운다.
        var allAreas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);

        var offWallFacilities = TakeOffWallRecords(allAreas);

        foreach (var kvp in mDicPlacedFurniture.ToList())
            SpawnRecord(kvp.Key, kvp.Value, allAreas, validate: false);

        // 나머지 가구가 칸을 차지한 뒤에 빈 벽을 찾는다. 빈 벽이 없으면 손님 동선이 끊기지 않게 원래 자리에 둔다.
        foreach (var (placementId, record) in offWallFacilities)
        {
            var (cell, position) = (record.Cell, record.Position);
            if (TrySpawnNearCell(placementId, record, cell, FindAreaByFloor(allAreas, record.Floor), allAreas))
                continue;

            Logger.Warning($"[PlacementModel] {record.Floor}층에 {GetFurnitureType(record)}을(를) 붙일 빈 벽이 없어 원래 자리에 둡니다.");
            record.Cell = cell;
            record.Position = position;
            SpawnRecord(placementId, record, allAreas, validate: false);
        }

        RespawnFloorTiles(allAreas);

        // WaypointGroup.Init(UIRootLobby.RegisterWaypointGroups)은 이 복원보다 먼저 웨이포인트를 훑으므로,
        // 복원한 가구의 손님 목표(진열대 Trigger_Dessert·테라스 좌석·테라스 가구)가 후보에 들어가도록 다시 훑게 한다.
        mPlacedLayoutChanged.OnNext(Unit.Default);
    }

    // 바닥 가구에서 벽 가구로 바뀐(2026-12-28) 조명·계단실·출입구가 옛 세이브에서 바닥에 놓여 있으면 배치 기록에서 뺀다.
    // 조명은 보유 수가 그대로라 보관함으로 돌아가고, 계단실·출입구는 손님 동선에 필요하므로 벽으로 옮길 수 있게 돌려준다.
    private List<(int placementId, PlacedFurnitureRecord record)> TakeOffWallRecords(TilePlacementArea[] allAreas)
    {
        var facilities = new List<(int placementId, PlacedFurnitureRecord record)>();
        foreach (var (placementId, record) in mDicPlacedFurniture.Select(pair => (pair.Key, pair.Value)).ToList())
        {
            var type = GetFurnitureType(record);
            bool isFacility = type == CTable.eFurnitureType.Stairwell || type == CTable.eFurnitureType.Exit;
            if (record.IsSub || (!isFacility && type != CTable.eFurnitureType.Light))
                continue;

            var row = GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid);
            var area = record.Floor > 0 ? FindAreaByFloor(allAreas, record.Floor) : null;
            if (area == null || PlaceableObject.GetSurface(row) != ePlacementSurface.Wall || IsOnWall(area, record.Cell, row))
                continue;

            if (isFacility)
                facilities.Add((placementId, record));
            else if (record.Fixed)
                continue;

            mDicPlacedFurniture.Remove(placementId);
        }
        return facilities;
    }

    private static bool IsOnWall(TilePlacementArea area, Vector2Int cell, CTable.FurnitureRow row)
    {
        for (int x = 0; x < Mathf.Max(1, row.Width); x++)
        {
            for (int y = 0; y < Mathf.Max(1, row.Height); y++)
            {
                if (area.GetSurface(new Vector3Int(cell.x + x, cell.y + y, 0)) != ePlacementSurface.Wall)
                    return false;
            }
        }
        return true;
    }

    // 가구배치 리셋 — 남길 가구(고정 가구 + 위에 고정 sub가구가 올라간 베이스)를 뺀 배치 가구를 전부 씬에서 제거하고 배치 기록도 비운 뒤,
    // reapplyPresets면 열린 층마다 층 기본 배치의 고정이 아닌 항목을 보관 재고로 다시 놓는다(재고가 없는 항목은 건너뜀).
    // 가구를 팔지 않는다: 보유 수는 그대로라 기본 배치에 없는 가구는 보관 중으로 돌아가고, 배치 목록에서 골드 없이 다시 놓을 수 있다.
    // 칠해진 바닥타일도 모두 지운 뒤 기본 배치의 바닥타일을 다시 칠한다(무제한 설치라 보유만 하면 된다).
    // 가구를 들고 있으면 먼저 취소해서 PlacementModel/입력이 파괴된 오브젝트를 참조하지 않게 한다.
    public void ResetAllPlacedFurniture(bool reapplyPresets = true)
    {
        if (mIsPlacing.Value)
            Cancel();

        // 초기화는 되돌리지 않는다(배치 id 발급도 다시 시작하므로 이전 기록이 맞지 않게 된다).
        ClearUndo();
        mSelected.Value = SelectedFurniture.None;

        var allAreas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        var placeables = Object.FindObjectsByType<PlaceableObject>(FindObjectsSortMode.None)
            .Where(p => p != null && p.PlacementId >= 0).ToList();

        // 고정 sub가구가 올라간 베이스는 치우면 sub가 허공에 남으므로 함께 남긴다(철거/집기도 같은 이유로 막혀 있다).
        var keepIds = new HashSet<int>(mDicPlacedFurniture.Where(pair => pair.Value.Fixed).Select(pair => pair.Key));
        foreach (var placeable in placeables)
        {
            if (placeable.IsSubFurniture || placeable.Area == null)
                continue;
            if (placeable.Area.GetSubPlacementIdsOnBase(placeable.PlacementId).Any(keepIds.Contains))
                keepIds.Add(placeable.PlacementId);
        }

        foreach (var placeable in placeables)
        {
            if (keepIds.Contains(placeable.PlacementId))
                continue;

            // 철거와 같은 정리(진열 빵·오븐 → 창고, 비활성화 후 파괴).
            ReleasePlacedObject(placeable);
        }

        // 칸 점유는 영역마다 통째로 비우고 남긴 가구만 다시 채운다(비활성 오브젝트 등으로 남은 점유가 칸을 막지 않게). 베이스부터.
        foreach (var area in allAreas)
        {
            area.ClearAllOccupants();
            area.ClearFloorTiles();
        }
        foreach (var placeable in placeables.Where(p => keepIds.Contains(p.PlacementId)).OrderBy(p => p.IsSubFurniture ? 1 : 0))
            OccupyPlaceable(placeable);

        mFloorTiles.Clear();
        ClearAllPlacements(keepIds);

        if (reapplyPresets)
        {
            foreach (int floor in GameInstance.Model.Floor.UnlockedFloors.ToList())
            {
                ApplyFloorPreset(floor, grant: false, allAreas, notify: false);
                // 기본 배치 자리가 막혀 못 놓은 시설은 가까운 빈 칸에라도 놓는다.
                EnsureRequiredFacilities(floor, allAreas, notify: false);
            }
        }

        mInventoryVersion.Value++;
        mPlacedLayoutChanged.OnNext(Unit.Default);
    }

    // 배치된 가구의 칸 점유를 현재 위치로 다시 채운다.
    private static void OccupyPlaceable(PlaceableObject placeable)
    {
        var area = placeable.Area;
        if (area == null)
            return;

        var position = placeable.transform.position;
        if (placeable.IsSubFurniture)
            area.OccupySub(position, placeable.Footprint, placeable.PlacementId);
        else
            area.OccupyBase(position, placeable.Footprint, placeable.PlacementId, placeable.GroupId, placeable.LayoutOrder,
                placeable.AccessOffsets, placeable.ClearanceOffsets);
    }

    #region Floor Preset

    public IEnumerable<int> GetAppliedPresetFloors() => mAppliedPresetFloors;

    // 세이브 복원 전용.
    public void RestoreAppliedPresetFloors(IEnumerable<int> floors)
    {
        mAppliedPresetFloors.Clear();
        if (floors != null)
            mAppliedPresetFloors.UnionWith(floors);
    }

    // 아직 기본 배치를 깔지 않은 층이면 깔고(무료 지급) 적용됨으로 기록한다. 첫 실행(열린 층)과 층 해금 시 UIRootLobby가 호출한다.
    // 씬의 TilePlacementArea가 등록된 뒤(RespawnSavedFurniture 이후)에 호출해야 한다.
    // 기본 배치 에셋이 없는 층은 바로 적용됨으로 기록하고, 층 영역을 못 찾았으면 기록하지 않아 다음 로비 진입 때 다시 시도한다.
    public void ApplyPresetIfFirstTime(int floor)
    {
        if (mAppliedPresetFloors.Contains(floor))
            return;

        var preset = LoadFloorPreset(floor);
        if (preset == null)
        {
            mAppliedPresetFloors.Add(floor);
            return;
        }

        var allAreas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        if (!System.Array.Exists(allAreas, a => a != null && a.Floor == floor))
        {
            Logger.Warning($"[PlacementModel] {floor}층의 TilePlacementArea를 찾지 못해 층 기본 배치를 다음에 다시 시도합니다.");
            return;
        }

        mAppliedPresetFloors.Add(floor);
        ApplyFloorPreset(preset, floor, grant: true, allAreas);
    }

    // 구 세이브 재배치(NeedsLayoutRebuild): 배치 기록은 이미 비어 있으므로, 이미 깐 층이면 기본 배치를 보관 재고로 다시 깐다.
    // 고정 가구는 보유 수와 무관해서 그대로 놓고, 무료 지급은 하지 않는다(처음 깔 때 이미 지급했다). 아직 안 깐 층은 첫 배치(지급 포함)를 그대로 한다.
    public void RebuildPresetLayout(int floor)
    {
        if (!mAppliedPresetFloors.Contains(floor))
        {
            ApplyPresetIfFirstTime(floor);
            return;
        }

        ApplyFloorPreset(floor, grant: false, placeFixed: true);
    }

    // 층 기본 배치(FloorPresetData)를 그 층에 놓는다. 이미 놓인 가구와 겹치거나 놓을 수 없는 항목은 건너뛰고 경고를 남긴다.
    // grant=true면 고정이 아닌 가구를 보유 +1로 무료 지급하고(무제한 설치 가구는 보유 1로), false면(리셋) 보관 재고가 있는 것만 놓는다.
    // 고정 가구는 보유 수와 무관해서 grant일 때만 놓는다(리셋에서는 이미 남아 있다).
    // placeFixed(기본 = grant)면 고정 가구도 놓는다 — 배치 기록을 통째로 버린 구 세이브 재배치(grant=false, placeFixed=true)용.
    // 반환값 = 놓은 가구 수 + 칠한 바닥 칸 수. 기본 배치가 없는 층이면 0.
    public int ApplyFloorPreset(int floor, bool grant, TilePlacementArea[] allAreas = null, bool notify = true, bool? placeFixed = null)
    {
        var preset = LoadFloorPreset(floor);
        return preset != null ? ApplyFloorPreset(preset, floor, grant, allAreas, notify, placeFixed) : 0;
    }

    // 에셋을 직접 넘기는 버전(층 기본 배치 제작 창에서 Addressables 등록 전 에셋도 불러올 수 있게).
    public int ApplyFloorPreset(FloorPresetData preset, int floor, bool grant, TilePlacementArea[] allAreas = null, bool notify = true,
        bool? placeFixed = null)
    {
        if (preset == null)
            return 0;

        allAreas ??= Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        var area = System.Array.Find(allAreas, a => a != null && a.Floor == floor);
        if (area == null)
        {
            Logger.Warning($"[PlacementModel] {floor}층의 TilePlacementArea를 찾지 못해 층 기본 배치를 놓지 못했습니다.");
            return 0;
        }

        int applied = 0;

        // 기본 배치는 툴(디자이너 자유 배치)에서 만든 것이라, 유저가 놓을 수 없는 칸의 데코도 그대로 깐다. 겹침·층 역할만 검사한다.
        bool wasFreePlacement = area.IsFreePlacement;
        area.IsFreePlacement = true;
        try
        {
            applied = ApplyPresetFurniture(preset, floor, grant, placeFixed ?? grant, area, allAreas);
        }
        finally
        {
            area.IsFreePlacement = wasFreePlacement;
        }

        applied += ApplyPresetFloorTiles(preset, area, grant);

        if (notify)
        {
            mInventoryVersion.Value++;
            mPlacedLayoutChanged.OnNext(Unit.Default);
        }
        return applied;
    }

    // 기본 배치의 가구 항목을 놓는다(ApplyFloorPreset 전용). 반환값 = 놓은 가구 수.
    private int ApplyPresetFurniture(FloorPresetData preset, int floor, bool grant, bool placeFixed, TilePlacementArea area,
        TilePlacementArea[] allAreas)
    {
        int applied = 0;

        // sub가구는 베이스의 칸 점유가 있어야 놓을 수 있으므로 베이스부터 놓는다.
        foreach (var entry in preset.Furniture.OrderBy(e => e.IsSub ? 1 : 0))
        {
            if (entry == null || entry.Tid <= 0)
                continue;

            bool isFloorTile = IsFloorTileFurniture(entry.Tid, entry.IsSub);
            bool tableExists = entry.IsSub
                ? GameInstance.Table.Get<CTable.SubFurnitureRow>(entry.Tid) != null
                : GameInstance.Table.Get<CTable.FurnitureRow>(entry.Tid) != null;
            if (!tableExists || isFloorTile)
            {
                Logger.Warning($"[PlacementModel] {floor}층 기본 배치: 표에 없거나 바닥타일인 가구 항목을 건너뜁니다. Tid={entry.Tid}, IsSub={entry.IsSub}");
                continue;
            }

            if (entry.Fixed && !placeFixed)
                continue;

            bool isUnlimited = IsUnlimitedFurniture(entry.Tid, entry.IsSub);
            int colorIndex = isUnlimited ? 0 : entry.ColorIndex;
            if (!entry.Fixed && !grant && !(isUnlimited ? IsUnlimitedUnlocked(entry.Tid, entry.IsSub) : GetStoredCount(entry.Tid, entry.IsSub, colorIndex) > 0))
                continue;

            var record = new PlacedFurnitureRecord
            {
                Tid = entry.Tid, IsSub = entry.IsSub, Floor = floor, Cell = entry.Cell, Position = area.Bounds.center,
                Direction = entry.Direction, FlipX = entry.FlipX, Fixed = entry.Fixed,
                ColorIndex = colorIndex,
            };

            int placementId = mNextPlacementId;
            if (!SpawnRecord(placementId, record, allAreas, validate: true))
            {
                Logger.Warning($"[PlacementModel] {floor}층 기본 배치: 칸 {entry.Cell}에 놓을 수 없어 건너뜁니다. Tid={entry.Tid}, IsSub={entry.IsSub}");
                continue;
            }

            mNextPlacementId++;
            mDicPlacedFurniture[placementId] = record;

            if (grant && !entry.Fixed)
            {
                if (!isUnlimited)
                    AddOwned(entry.Tid, entry.IsSub, colorIndex, notify: false);
                else if (GetOwnedCount(entry.Tid, entry.IsSub) <= 0)
                    mOwnedFurniture[(entry.IsSub, entry.Tid, 0)] = 1;
            }

            applied++;
        }

        return applied;
    }

    // 한 층의 배치 가구(includeFixed면 고정 가구도)와 칠한 바닥타일을 모두 치운다. 치운 가구는 보관함으로 돌아간다.
    // 층 기본 배치 제작 창 전용(게임 UI에는 층 단위 리셋이 없다).
    public void ClearFloorPlacements(int floor, bool includeFixed)
    {
        if (mIsPlacing.Value)
            Cancel();

        ClearUndo();
        mSelected.Value = SelectedFurniture.None;

        foreach (var placeable in Object.FindObjectsByType<PlaceableObject>(FindObjectsSortMode.None))
        {
            if (placeable == null || placeable.PlacementId < 0 || (placeable.IsFixed && !includeFixed))
                continue;
            if (!mDicPlacedFurniture.TryGetValue(placeable.PlacementId, out var record) || record.Floor != floor)
                continue;

            int placementId = placeable.PlacementId; // ReleasePlacedObject가 id를 비우므로 먼저 받아 둔다.
            ReleasePlacedObject(placeable);
            mDicPlacedFurniture.Remove(placementId);
        }

        foreach (var area in Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None))
        {
            if (area.Floor == floor)
                area.ClearFloorTiles();
        }
        mFloorTiles.Remove(floor);

        mInventoryVersion.Value++;
        mPlacedLayoutChanged.OnNext(Unit.Default);
    }

    // 기본 배치의 바닥타일을 종류별로 칠한다. grant면 그 종류를 보유 1로 만들고, 아니면(리셋) 보유한 종류만 칠한다.
    private int ApplyPresetFloorTiles(FloorPresetData preset, TilePlacementArea area, bool grant)
    {
        int painted = 0;
        foreach (var group in preset.FloorTiles.Where(t => t != null && t.Tid > 0).GroupBy(t => t.Tid))
        {
            if (!IsFloorTileFurniture(group.Key, false))
            {
                Logger.Warning($"[PlacementModel] {area.Floor}층 기본 배치: 바닥타일이 아닌 Tid를 건너뜁니다. Tid={group.Key}");
                continue;
            }

            if (grant && GetOwnedCount(group.Key, false) <= 0)
                mOwnedFurniture[(false, group.Key, 0)] = 1;
            else if (!grant && !IsUnlimitedUnlocked(group.Key, false))
                continue;

            var origins = group.Select(t => new Vector3Int(t.Cell.x, t.Cell.y, 0)).ToList();
            painted += PaintFloorTiles(area, group.Key, origins, Vector2Int.one);
        }
        return painted;
    }

    // 그 층에 빠진 필수 시설 종류(위 층 종류별 필수 시설, 1F는 우편함까지). 다 있으면 빈 목록.
    // 가공 시설은 시설마다 따로 세므로 GetMissingKitchenFacilities로 본다. 층 종류는 Floor.csv로 정한다.
    // 가구 테스트 창의 '층 기본 배치'가 빠진 시설 경고를 띄울 때도 쓴다.
    public List<CTable.eFurnitureType> GetMissingRequiredFacilities(int floor)
    {
        var placedTypes = new HashSet<CTable.eFurnitureType>();
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.Floor != floor || record.IsSub)
                continue;
            var row = GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid);
            if (row != null)
                placedTypes.Add(row.FurnitureType);
        }

        var floorType = GetFloorType(floor);
        if (floorType == CTable.eFloorType.Farm || floorType == CTable.eFloorType.Ranch || floorType == CTable.eFloorType.Village)
            return new List<CTable.eFurnitureType>();

        IEnumerable<CTable.eFurnitureType> requiredTypes = floorType == CTable.eFloorType.Terrace ? TERRACE_FACILITY_TYPES
            : floorType == CTable.eFloorType.Kitchen ? KITCHEN_FACILITY_TYPES : STORE_FACILITY_TYPES;
        if (floorType == CTable.eFloorType.Store && IsMainStoreFloor(floor))
        {
            requiredTypes = requiredTypes.Concat(MAIN_FLOOR_FACILITY_TYPES);
            if (NeedsFirstStand)
                requiredTypes = requiredTypes.Append(CTable.eFurnitureType.DessertTable);
            if (!HasAnyOven())
                requiredTypes = requiredTypes.Append(CTable.eFurnitureType.Oven);
        }
        return requiredTypes.Where(type => !placedTypes.Contains(type)).ToList();
    }

    // 놓은 오븐이나 보관 중인 오븐이 한 대라도 있는지. 첫 오븐은 기본 배치로만 받고 상점에서 살 수 없으므로,
    // 기본 배치 때 못 받은 세이브에는 1F 필수 시설로 채워 준다. 유저가 보관함에 넣어 둔 오븐은 다시 꺼내 놓지 않는다.
    private bool HasAnyOven() =>
        mDicPlacedFurniture.Values.Any(r => GetFurnitureType(r) == CTable.eFurnitureType.Oven)
        || mOwnedFurniture.Any(p => !p.Key.isSub && p.Value > 0
            && GameInstance.Table.Get<CTable.FurnitureRow>(p.Key.tid)?.FurnitureType == CTable.eFurnitureType.Oven);

    // 조리실에 빠진 가공 시설. 잠긴 시설도 자리에 놓여 있어야 눌러서 열 수 있다. 조리실이 아니면 빈 목록.
    public List<CTable.KitchenFacilityRow> GetMissingKitchenFacilities(int floor)
    {
        if (GetFloorType(floor) != CTable.eFloorType.Kitchen)
            return new List<CTable.KitchenFacilityRow>();

        var placedTids = new HashSet<int>(mDicPlacedFurniture.Values.Where(r => r.Floor == floor && !r.IsSub).Select(r => r.Tid));
        return GameInstance.Model.Kitchen.Facilities.Select(f => f.Row).Where(r => !placedTids.Contains(r.FurnitureTid)).ToList();
    }

    // 시설 종류 이름(카드·책장·커스텀).
    public static string GetFacilityTypeName(CTable.eFurnitureType type) => Localize.Get("Facility_" + type);

    // 층 필수 시설(층 종류별 필수 시설 + 조리실의 가공 시설)이 그 층에 없으면 놓는다. 기존 세이브·이미 기본 배치를 깐 층·리셋 후에도 손님 동선이 끊기지 않게 한다.
    // 자리는 층 기본 배치(FP_{floor})에 있는 같은 종류 시설의 칸을 먼저 쓰고, 막혀 있으면 그 칸에서 가까운 빈 칸을 찾는다.
    // 보관 재고가 있으면 그것을 쓰고 없으면 보유 +1로 지급한다. 반환값 = 놓은 시설 수.
    public int EnsureRequiredFacilities(int floor, TilePlacementArea[] allAreas = null, bool notify = true)
    {
        allAreas ??= Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        var area = System.Array.Find(allAreas, a => a != null && a.Floor == floor);
        if (area == null)
            return 0;

        var furnitureTable = GameInstance.Table.GetTable<CTable.FurnitureRow>();
        if (furnitureTable == null)
            return 0;

        FloorPresetData preset = null;
        bool isPresetLoaded = false;
        int placedCount = 0;

        // 빠진 시설마다 (이름, 기본 배치에서 고를 조건, 기본 Tid).
        var needs = new List<(string name, System.Func<int, bool> match, int fallbackTid)>();
        foreach (var type in GetMissingRequiredFacilities(floor))
        {
            var t = type;
            needs.Add((t.ToString(),
                tid => GameInstance.Table.Get<CTable.FurnitureRow>(tid) is { } r && r.FurnitureType == t,
                furnitureTable.All.Values.Where(r => r.FurnitureType == t).Select(r => r.Tid).DefaultIfEmpty(0).Min()));
        }
        foreach (var facility in GetMissingKitchenFacilities(floor))
        {
            int machineTid = facility.FurnitureTid;
            needs.Add((facility.Name, tid => tid == machineTid, machineTid));
        }

        foreach (var (name, match, fallbackTid) in needs)
        {
            if (!isPresetLoaded)
            {
                preset = LoadFloorPreset(floor);
                isPresetLoaded = true;
            }

            // 기본 배치에 있는 그 시설(없으면 표에서 Tid가 가장 작은 행).
            var presetEntry = preset?.Furniture.FirstOrDefault(e => e != null && !e.IsSub && match(e.Tid));
            int tid = presetEntry?.Tid ?? fallbackTid;
            if (tid <= 0 || GameInstance.Table.Get<CTable.FurnitureRow>(tid) == null)
            {
                Logger.Warning($"[PlacementModel] {floor}층 필수 시설 {name}에 해당하는 가구 행이 없습니다.");
                continue;
            }

            var preferredCell = presetEntry?.Cell ?? GetDefaultFacilityCell(floor, tid, area);
            var record = new PlacedFurnitureRecord
            {
                Tid = tid, IsSub = false, Floor = floor, Position = area.Bounds.center,
                Direction = presetEntry?.Direction ?? CTable.eFurnitureDirection.Down, FlipX = presetEntry?.FlipX ?? false,
            };

            // 보관 재고(리셋으로 치운 시설 등)는 배치 기록을 넣기 전에 세야 한다(넣은 뒤엔 보관 0으로 보여 보유가 또 늘어난다).
            bool hasStored = GetStoredCount(tid, false, 0) > 0;
            int placementId = mNextPlacementId;
            if (!TrySpawnNearCell(placementId, record, preferredCell, area, allAreas))
            {
                Logger.Warning($"[PlacementModel] {floor}층에 필수 시설 {name}(Tid={tid})을 놓을 빈 칸을 찾지 못했습니다.");
                continue;
            }

            mNextPlacementId++;
            mDicPlacedFurniture[placementId] = record;
            if (!hasStored)
                AddOwned(tid, false, 0, notify: false);
            placedCount++;
        }

        if (placedCount > 0)
        {
            Logger.Log($"[PlacementModel] {floor}층에 없던 필수 시설 {placedCount}개를 놓았습니다.");
            if (notify)
            {
                mInventoryVersion.Value++;
                mPlacedLayoutChanged.OnNext(Unit.Default);
            }
        }
        return placedCount;
    }

    // 기본 배치에 없는 시설의 자리. 픽업대는 손님이 음료를 받아 가기 쉽게 계산대 오른쪽 옆, 나머지는 층 가운데부터 찾는다.
    private Vector2Int GetDefaultFacilityCell(int floor, int tid, TilePlacementArea area)
    {
        if (GameInstance.Table.Get<CTable.FurnitureRow>(tid)?.FurnitureType == CTable.eFurnitureType.PickupTable)
        {
            var counter = mDicPlacedFurniture.Values.FirstOrDefault(r => r.Floor == floor && GetFurnitureType(r) == CTable.eFurnitureType.Counter);
            if (counter != null)
                return counter.Cell + new Vector2Int(GameInstance.Table.Get<CTable.FurnitureRow>(counter.Tid).Width, 0);
        }
        return (Vector2Int)area.WorldToCell(area.Bounds.center);
    }

    // preferredCell부터 가까운 칸 순서로 놓아 본다(층 영역 안의 칸만). 놓으면 record.Cell/Position이 그 칸으로 채워진다.
    private bool TrySpawnNearCell(int placementId, PlacedFurnitureRecord record, Vector2Int preferredCell, TilePlacementArea area, TilePlacementArea[] allAreas)
    {
        var bounds = area.Bounds;
        var min = area.WorldToCell(bounds.min);
        var max = area.WorldToCell(bounds.max);

        var candidates = new List<Vector2Int> { preferredCell };
        for (int x = min.x; x <= max.x; x++)
        {
            for (int y = min.y; y <= max.y; y++)
            {
                var cell = new Vector2Int(x, y);
                if (cell != preferredCell)
                    candidates.Add(cell);
            }
        }
        candidates.Sort((a, b) => (a - preferredCell).sqrMagnitude.CompareTo((b - preferredCell).sqrMagnitude));

        // 칸마다 프리팹을 만들어 보지 않도록, 표의 크기로 이미 막힌 칸(벽·다른 가구)은 먼저 거른다(벽 가구는 벽 칸만). 손님 칸 등 나머지 검사는 SpawnRecord가 한다.
        var row = GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid);
        var footprint = GetRotatedFootprint(record.Tid, record.Direction);
        int layer = row?.LayoutOrder ?? 0;
        var surface = PlaceableObject.GetSurface(row);

        foreach (var cell in candidates)
        {
            if (!area.IsBasePlacementValidAt(new Vector3Int(cell.x, cell.y, 0), footprint, surface, layer, null))
                continue;

            record.Cell = cell;
            record.Position = bounds.center;
            if (SpawnRecord(placementId, record, allAreas, validate: true))
                return true;
        }
        return false;
    }

    // 층 기본 배치 에셋(Addressables 주소 FloorPreset/FP_{floor}). 기본 배치를 만들지 않은 층이 대부분이라 주소가 없으면 조용히 null.
    // 영업 상태에 따라 바뀌는 그림(출입구)처럼 GameInstance 모델을 구독하는 가구 부품을 초기화한다. 가구 생성 경로마다 부른다.
    // 배치 id가 있어야 하는 부품(진열대·오븐 등)은 IPlacedBehaviour.OnPlaced에서 시작한다.
    public static void InitFacilityBehaviours(GameObject instance)
    {
        instance.GetComponent<FurnitureBusinessSprite>()?.Init();
    }

    private static FloorPresetData LoadFloorPreset(int floor)
    {
        string address = FloorPresetData.GetAddress(floor);
        var locations = UnityEngine.AddressableAssets.Addressables.LoadResourceLocationsAsync(address, typeof(FloorPresetData));
        bool exists = locations.WaitForCompletion() is { Count: > 0 };
        UnityEngine.AddressableAssets.Addressables.Release(locations);
        if (!exists)
            return null;

        var preset = GameInstance.Resource.LoadSync<FloorPresetData>(address);
        if (preset != null && preset.Floor != floor)
            Logger.Warning($"[PlacementModel] 층 기본 배치 '{preset.name}'의 Floor({preset.Floor})가 주소의 층({floor})과 다릅니다. 주소 기준으로 놓습니다.");
        return preset;
    }

    #endregion

    // 배치 기록 하나를 씬에 생성해 층 영역에 연결하고 칸을 점유한다(세이브 복원 / 층 기본 배치 공통).
    // validate=true면 놓기 전에 칸 유효성(겹침·벽/바닥·손님 칸·층 역할)을 검사해 안 되면 생성한 오브젝트를 치우고 false.
    private bool SpawnRecord(int placementId, PlacedFurnitureRecord record, TilePlacementArea[] allAreas, bool validate)
    {
        var prefab = LoadFurniturePrefab(record.Tid, record.IsSub);
        if (prefab == null)
            return false;

        var area = record.Floor > 0 ? FindAreaByFloor(allAreas, record.Floor) : null;
        if (area == null)
            area = FindAreaContaining(allAreas, record.Position);
        if (area == null && validate)
            return false;

        var instance = Object.Instantiate(prefab, record.Position, Quaternion.identity, area != null ? area.transform : null);
        var placeable = instance.GetComponent<PlaceableObject>();
        if (placeable == null)
        {
            if (validate)
                Object.Destroy(instance);
            return false;
        }

        if (record.IsSub)
            placeable.SetSubFurnitureTid(record.Tid);
        else
        {
            placeable.SetFurnitureTid(record.Tid);
            // 아트 설정의 회전 방식에서 쓸 수 없는 방향/반전이 남아 있으면(회전 방식을 바꿨을 때 등) SetOrientation이 기본값으로 정리한다.
            placeable.SetOrientation(record.Direction, record.FlipX);
            record.Direction = placeable.Direction;
            record.FlipX = placeable.FlipX;
        }
        // 색 목록에서 빠진 색이면 그림만 0번 색으로 보이고, 기록(보유·보관 계산)은 저장된 색 그대로 둔다.
        placeable.SetColor(record.ColorIndex);

        // footprint는 Tid 지정 후에야 알 수 있으므로 위치 보정은 여기서 한다.
        if (area != null)
        {
            if (record.Floor <= 0 || area.Floor != record.Floor)
            {
                var legacyOrigin = area.GetFootprintOrigin(record.Position, placeable.Footprint);
                record.Floor = area.Floor;
                record.Cell = new Vector2Int(legacyOrigin.x, legacyOrigin.y);
            }

            var origin = new Vector3Int(record.Cell.x, record.Cell.y, 0);
            record.Position = area.GetFootprintCenterWorld(origin, placeable.Footprint, record.Position.z);
            instance.transform.position = record.Position;
        }

        if (validate && !IsSpawnPlacementValid(placeable, area, record.Position))
        {
            instance.SetActive(false);
            Object.Destroy(instance);
            return false;
        }

        placeable.SetPlacementId(placementId);
        placeable.SetArea(area);
        placeable.SetFixed(record.Fixed);

        // 점유 상태는 런타임 전용(TilePlacementArea)이라 세이브에 없다 — 복원 시 다시 채워야
        // 이후 재드래그(겹침/그룹 판정)가 올바르게 동작한다. footprint/groupId는 방금 SetFurnitureTid/
        // SetSubFurnitureTid가 테이블에서 계산해 둔 값을 그대로 쓴다.
        if (area != null)
        {
            if (record.IsSub)
                area.OccupySub(record.Position, placeable.Footprint, placementId);
            else
                area.OccupyBase(record.Position, placeable.Footprint, placementId, placeable.GroupId, placeable.LayoutOrder,
                    placeable.AccessOffsets, placeable.ClearanceOffsets);
        }

        InitFacilityBehaviours(instance);
        // 진열대·오븐 등은 배치 id로 저장된 상태(진열된 빵, 트레이 수)를 찾는다. 기록이 먼저 등록돼 있어야 층을 알 수 있다.
        mDicPlacedFurniture[placementId] = record;
        NotifyPlaced(placeable);
        return true;
    }

    // 층 기본 배치 항목이 그 칸에 놓일 수 있는지. 드래그 확정(UpdatePreview)과 같은 검사(칸 + 층 역할)다.
    private static bool IsSpawnPlacementValid(PlaceableObject placeable, TilePlacementArea area, Vector3 position)
    {
        if (placeable.IsSubFurniture)
            return area.TryGetSnappedPositionForSub(position, placeable.Footprint, placeable.AllowedGroupId, -1, out _);

        if (area.IsTerrace ? IsStoreOnlyFurniture(placeable.FurnitureTid) : IsTerraceOnlyFurniture(placeable.FurnitureTid))
            return false;

        return area.TryGetSnappedPositionForBase(position, placeable.Footprint, -1, placeable.Surface, placeable.LayoutOrder,
            placeable.AccessOffsets, placeable.ClearanceOffsets, out _);
    }

    // FloorModel.ViewingFloor(로비 카메라가 보고 있는 층)의 WaypointGroup(Order=층 번호) 첫 영역.
    private TilePlacementArea GetViewingFloorArea()
    {
        if (GameInstance.WayPoint == null)
            return null;

        int floor = GameInstance.Model.Floor.ViewingFloor.Value;
        foreach (var group in GameInstance.WayPoint.WaypointGroups)
        {
            if (group == null || group.Order != floor)
                continue;

            var areas = group.ZoneAreas;
            return areas != null && areas.Length > 0 ? areas[0] : null;
        }
        return null;
    }

    // 가구/소품의 아트 설정(프리팹, 방향별 스프라이트, 회전 방식). CSV의 VisualPath(Addressables 주소)로 로드한다.
    // 표에 없거나 로드에 실패하면 null — 스폰 불가, 이미 있는 오브젝트는 프리팹 그림 그대로·회전 없음으로 취급한다.
    public FurnitureVisualData GetFurnitureVisual(int tid, bool isSub)
    {
        if (mDicVisual.TryGetValue((isSub, tid), out var cached))
            return cached;

        string visualPath = GetVisualPath(tid, isSub);
        var visual = string.IsNullOrEmpty(visualPath) ? null : GameInstance.Resource.LoadSync<FurnitureVisualData>(visualPath);
        if (visual == null && !string.IsNullOrEmpty(visualPath))
            Logger.Warning($"[PlacementModel] 가구 아트 설정을 찾을 수 없습니다. Tid={tid}, IsSub={isSub}, VisualPath={visualPath}");

        mDicVisual[(isSub, tid)] = visual;
        return visual;
    }

    // 목록 미리보기 그림. 아트 설정의 그 색 앞모습(색 그림이 없으면 기본 Front), 없으면 프리팹의 첫 SpriteRenderer 그림. 둘 다 없으면 null.
    public Sprite GetFurnitureIcon(int tid, bool isSub, int colorIndex = 0)
    {
        var visual = GetFurnitureVisual(tid, isSub);
        if (visual == null)
            return null;
        var front = visual.GetFront(colorIndex);
        if (front != null)
            return front;

        var prefab = LoadVisualPrefab(visual);
        var renderer = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        // 그림이 아직 없는 가구도 빈칸으로 보이지 않게 물음표를 보여 준다.
        return renderer != null && renderer.sprite != null ? renderer.sprite : GameIcons.Get("world_question");
    }

    // 아트 설정에 연결된 배치 프리팹(AssetReferenceGameObject → Addressables GUID 키로 로드).
    private GameObject LoadFurniturePrefab(int tid, bool isSub)
    {
        var visual = GetFurnitureVisual(tid, isSub);
        if (visual == null)
            return null;

        return LoadVisualPrefab(visual);
    }

    // 아트 설정에 지정된 프리팹을 직접 로드한다. CSV에 연결되지 않은 아트 설정도 로드할 수 있다(가구 테스트 씬).
    public GameObject LoadVisualPrefab(FurnitureVisualData visual)
    {
        if (visual == null)
            return null;

        if (visual.Prefab == null || !visual.Prefab.RuntimeKeyIsValid())
        {
            Logger.Warning($"[PlacementModel] 아트 설정 '{visual.name}'에 프리팹이 지정되지 않았습니다.");
            return null;
        }

        var prefab = GameInstance.Resource.LoadSync<GameObject>(visual.Prefab.AssetGUID);
        if (prefab == null)
            Logger.Warning($"[PlacementModel] 가구 프리팹을 로드하지 못했습니다. Visual={visual.name}, GUID={visual.Prefab.AssetGUID}");
        return prefab;
    }

    private static string GetVisualPath(int tid, bool isSub)
    {
        if (isSub)
        {
            var subRow = GameInstance.Table.Get<CTable.SubFurnitureRow>(tid);
            if (subRow == null)
                Logger.Warning($"[PlacementModel] sub가구 Tid를 표에서 찾을 수 없습니다. Tid={tid}");
            return subRow?.VisualPath;
        }

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        if (row == null)
            Logger.Warning($"[PlacementModel] 가구 Tid를 표에서 찾을 수 없습니다. Tid={tid}");
        return row?.VisualPath;
    }

    private static TilePlacementArea FindAreaByFloor(TilePlacementArea[] areas, int floor)
    {
        foreach (var area in areas)
        {
            if (area != null && area.Floor == floor)
                return area;
        }

        Logger.Warning($"[PlacementModel] {floor}층의 TilePlacementArea를 찾지 못했습니다. 저장된 월드 좌표로 영역을 다시 찾습니다.");
        return null;
    }

    private static TilePlacementArea FindAreaContaining(TilePlacementArea[] areas, Vector3 position)
    {
        foreach (var area in areas)
        {
            if (area != null && area.Contains(position))
                return area;
        }

        Logger.Warning($"[PlacementModel] 위치 {position}를 포함하는 TilePlacementArea를 찾지 못했습니다. 복원된 가구는 재드래그가 불가능합니다.");
        return null;
    }

    #endregion

    #region Placement Screen (배치 화면: 그룹·카드·배치 수·회수)

    // 가구 패널 탭 분류. 벽지·바닥타일은 FurnitureType으로, 벽가구는 벽고정(FixedType)으로 나눈다.
    public static CTable.eFurniturePlaceGroup GetPlaceGroup(int tid, bool isSub)
    {
        if (isSub)
            return CTable.eFurniturePlaceGroup.FloorFurniture;
        if (IsFloorTileFurniture(tid, false))
            return CTable.eFurniturePlaceGroup.FloorTile;
        if (IsWallpaperFurniture(tid, false))
            return CTable.eFurniturePlaceGroup.WallTile;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row != null && row.FixedType == CTable.eFurnitureFixedType.WallFixed
            ? CTable.eFurniturePlaceGroup.WallFurniture
            : CTable.eFurniturePlaceGroup.FloorFurniture;
    }

    // 가구 패널의 '가진 가구' 목록 — 보관 중인 가구만(이미 산 타일·벽지 포함). 같은 가구도 색별로 칸을 나눈다.
    // 타일 그룹에서는 하위 카테고리를 쓰지 않는다. 가구는 태블릿 똘이 상점에서 산다.
    public List<FurnitureItemData> BuildPlacementCardData(CTable.eFurniturePlaceGroup group, CTable.eFurnitureCategory category)
    {
        bool isTileGroup = group == CTable.eFurniturePlaceGroup.FloorTile || group == CTable.eFurniturePlaceGroup.WallTile;
        var dataList = new List<FurnitureItemData>();

        foreach (var data in BuildFurnitureShopData(isTileGroup ? CTable.eFurnitureCategory.All : category))
        {
            if (GetPlaceGroup(data.Tid, data.IsSub) != group)
                continue;

            if (data.IsUnlimitedUnlocked)
            {
                dataList.Add(data);
                continue;
            }

            // 보유 기록에 있는 색만 훑는다(아트에서 빠진 색도 보관품이면 카드가 남는다).
            foreach (int colorIndex in mOwnedFurniture.Keys
                         .Where(key => key.tid == data.Tid && key.isSub == data.IsSub)
                         .Select(key => key.color).Distinct().OrderBy(color => color))
            {
                int stored = GetStoredCount(data.Tid, data.IsSub, colorIndex);
                if (stored <= 0)
                    continue;

                var colorData = data.Clone();
                colorData.ColorIndex = colorIndex;
                colorData.StoredCount = stored;
                colorData.OwnedCount = GetOwnedCount(data.Tid, data.IsSub, colorIndex);
                dataList.Add(colorData);
            }
        }
        return dataList;
    }

    // 오른쪽 '선택 가구' 패널·상점 상세용 한 개짜리 데이터(보관·보유 수는 그 색 기준). 표에 없으면 null.
    public FurnitureItemData GetFurnitureData(int tid, bool isSub, int colorIndex = 0)
    {
        if (isSub)
        {
            var subRow = GameInstance.Table.Get<CTable.SubFurnitureRow>(tid);
            return subRow == null ? null : new FurnitureItemData { Tid = tid, Name = subRow.Name, Desc = subRow.Desc, Price = subRow.Price, IsSub = true,
                Category = subRow.Category, Width = Mathf.Max(1, subRow.Width), Height = Mathf.Max(1, subRow.Height), ColorIndex = colorIndex,
                StoredCount = GetStoredCount(tid, true, colorIndex), OwnedCount = GetOwnedCount(tid, true, colorIndex) };
        }

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(tid);
        return row == null ? null : new FurnitureItemData { Tid = tid, Name = row.Name, Desc = row.Desc, Price = row.Price, IsSub = false,
            Category = row.Category, Width = Mathf.Max(1, row.Width), Height = Mathf.Max(1, row.Height), ColorIndex = colorIndex,
            StoredCount = GetStoredCount(tid, false, colorIndex), IsUnlimitedUnlocked = IsUnlimitedUnlocked(tid, false),
            OwnedCount = GetOwnedCount(tid, false, colorIndex) };
    }

    // 색 이름(색 목록이 없는 가구는 빈 문자열).
    public string GetColorName(int tid, bool isSub, int colorIndex)
    {
        var visual = GetFurnitureVisual(tid, isSub);
        return visual != null && visual.HasColorVariants ? visual.GetColorName(colorIndex) : string.Empty;
    }

    // 사용 장소 문구(조리실 / 매장 전용 / 테라스 전용 / 둘 다).
    public static string GetUsePlaceText(int tid, bool isSub)
    {
        CTable.eFurnitureType? type = isSub ? null : GameInstance.Table.Get<CTable.FurnitureRow>(tid)?.FurnitureType;
        if (type == CTable.eFurnitureType.RecipeLab || type == CTable.eFurnitureType.ProcessingMachine)
            return Localize.Get("Placement_PlaceKitchen");
        if (!isSub && IsStoreOnlyFurniture(tid))
            return Localize.Get("Placement_PlaceStore");
        if (!isSub && IsTerraceOnlyFurniture(tid))
            return Localize.Get("Placement_PlaceTerrace");
        return Localize.Get("Placement_PlaceBoth");
    }

    // 층에 놓인 가구 수(배치 수 제한 기준). 고정 가구·바닥타일·벽지는 세지 않는다.
    // 층 필수 시설은 종류마다 1개(기본 제공분)만 빼고, 상점에서 더 사서 놓은 시설은 일반 가구처럼 센다.
    public int GetPlacedCountOnFloor(int floor)
    {
        int count = 0;
        var freeFacilityKeys = new HashSet<int>();
        foreach (var record in mDicPlacedFurniture.Values)
        {
            if (record.Floor != floor || record.Fixed || IsUnlimitedFurniture(record.Tid, record.IsSub))
                continue;

            if (IsFacilityFurniture(record.Tid, record.IsSub)
                && freeFacilityKeys.Add(GetFacilityKey(GameInstance.Table.Get<CTable.FurnitureRow>(record.Tid))))
                continue;

            count++;
        }
        return count;
    }

    // 층별 최대 배치 수(Floor.csv MaxPlacement). 0 = 무제한.
    public int GetMaxPlacement(int floor)
    {
        var row = GameInstance.Table.Get<CTable.FloorRow>(floor);
        return row != null ? Mathf.Max(0, row.MaxPlacement) : 0;
    }

    public bool IsFloorFull(int floor)
    {
        int max = GetMaxPlacement(floor);
        return max > 0 && GetPlacedCountOnFloor(floor) >= max;
    }

    // 선택한 가구를 회수할 수 없는 까닭(버튼을 끄고 누르면 보여 준다). 회수할 수 있으면 null.
    public string GetRetrieveLockReason()
    {
        if (!mDicPlacedFurniture.TryGetValue(mSelected.Value.PlacementId, out var record))
            return null;
        if (record.Fixed)
            return Localize.Get("Placement_Fixed");
        if (!IsFacilityFurniture(record.Tid, record.IsSub) || !IsLastFacility(record))
            return null;
        return Localize.Get(GetFurnitureType(record) == CTable.eFurnitureType.Kiosk ? "Placement_NeedKiosk" : "Placement_NeedFacility");
    }

    // 놓인 가구를 고른다. null이면 고른 것을 푼다. 층 기본 배치의 고정 가구는 고르지 않는다.
    public void Select(PlaceableObject target)
    {
        if (mIsPlacing.Value)
            return;

        bool canSelect = target != null && target.PlacementId >= 0 && target.FurnitureTid > 0 && !target.IsFixed;
        mSelected.Value = canSelect
            ? new SelectedFurniture(target.FurnitureTid, target.IsSubFurniture, target.PlacementId, target.ColorIndex)
            : SelectedFurniture.None;
    }

    // 고른 가구의 오브젝트. 아직 놓지 않았거나 고른 것이 없으면 null.
    public PlaceableObject GetSelectedObject()
    {
        int placementId = mSelected.Value.IsValid ? mSelected.Value.PlacementId : -1;
        return placementId >= 0 ? PlaceableObject.FindByPlacementId(placementId) : null;
    }

    // 끌어서 옮길 수 있는 가구인지. 벽지는 벽 전체를 덮고 있어 끌면 화면이 움직이게 한다(옮기려면 골라서 [옮기기]).
    public static bool CanDragMove(PlaceableObject target) =>
        target != null && target.PlacementId >= 0 && !target.IsFixed && !target.IsBulkPlaceable;

    // [회전] — 놓인 자리에서 바로 돌린다. 왼쪽 아래 칸을 기준으로 돌려 여러 번 돌려도 자리가 밀리지 않는다.
    public bool RotateSelected()
    {
        var target = GetSelectedObject();
        if (target == null || mIsPlacing.Value || !target.CanRotate)
            return false;

        target.BeginPickUp();
        if (!mIsPlacing.Value)
            return false;

        var origin = mArea.GetFootprintOrigin(mTarget.position, mFootprint);
        RotatePlacing();
        UpdatePreview(mArea.GetFootprintCenterWorld(origin, mFootprint, mTarget.position.z));
        if (Confirm())
            return true;

        Cancel();
        GameInstance.Model.Alert.ShowRefusal(Localize.Get("Placement_NoRoomToRotate"));
        return false;
    }

    // [회수] — 선택 가구를 보관함으로 돌려놓는다.
    // 새로 꺼내 들고 있던 가구는 취소(보관함으로), 옮기던 가구는 원위치로 돌린 뒤 철거, 놓인 가구는 바로 철거한다.
    public bool RetrieveSelected()
    {
        var selected = mSelected.Value;
        if (!selected.IsValid)
            return false;

        PlaceableObject target = null;
        if (mIsPlacing.Value)
        {
            var holding = mPlaceable;
            Cancel();
            if (holding == null || holding.PlacementId < 0)
            {
                mSelected.Value = SelectedFurniture.None;
                return true;
            }
            target = holding;
        }
        else if (selected.PlacementId >= 0 && mDicPlacedFurniture.TryGetValue(selected.PlacementId, out var record))
        {
            var area = FindAreaByFloor(Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None), record.Floor);
            target = area != null ? PlaceableObject.FindByPlacementId(area, selected.PlacementId) : null;
        }

        if (target == null || target.IsFixed)
            return false;

        // 층에 그 종류가 하나만 남은 필수 시설은 옮기기만 된다. 들고 있던 시설은 위 Cancel로 원위치에 돌아가 있다.
        if (IsProtectedFacility(target))
            return false;

        // 위에 고정 sub가구가 있는 베이스 등 철거할 수 없으면 선택은 그대로 둔다.
        bool isRetrieved = Demolish(target);
        if (isRetrieved)
            mSelected.Value = SelectedFurniture.None;
        return isRetrieved;
    }

    #endregion

    #region Undo (배치 화면 [되돌리기])

    private const int MAX_UNDO_COUNT = 50;

    // 드래그 칠하기·지우기 묶음을 끝낸다(입력 컨트롤러가 버튼을 뗄 때 부른다). 빈 묶음은 쌓지 않는다.
    public void CloseUndoGroup()
    {
        var group = mOpenUndoGroup;
        mOpenUndoGroup = null;
        PushUndo(group);
    }

    // 마지막 작업 하나를 되돌린다. 들고 있던 가구는 먼저 내려놓는다(취소).
    // 순서: 새로 놓은 것 치우기 → 옮긴 것 원위치 → 치운 것 다시 놓기(베이스 먼저) → 바닥 칸.
    public void Undo()
    {
        if (mIsPlacing.Value)
            Cancel();
        CloseUndoGroup();

        if (mUndoStack.Count == 0)
            return;

        var entry = mUndoStack[mUndoStack.Count - 1];
        mUndoStack.RemoveAt(mUndoStack.Count - 1);

        var allAreas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);

        for (int i = entry.AddedIds.Count - 1; i >= 0; i--)
            RemovePlacementForUndo(entry.AddedIds[i], allAreas);

        foreach (var moved in entry.MovedFrom)
            MoveBackForUndo(moved.Key, moved.Value, allAreas);

        foreach (var removed in entry.RemovedRecords.OrderBy(pair => pair.Value.IsSub ? 1 : 0))
        {
            if (mDicPlacedFurniture.ContainsKey(removed.Key))
                continue;

            var record = removed.Value.Clone();
            if (SpawnRecord(removed.Key, record, allAreas, validate: true))
                mDicPlacedFurniture[removed.Key] = record;
            else
                Logger.Warning($"[PlacementModel] 되돌리기: 칸 {record.Cell}에 다시 놓을 수 없어 보관함에 둡니다. Tid={record.Tid}");
        }

        RestoreFloorTilesForUndo(entry.FloorTilesBefore, allAreas);

        // 되돌린 뒤 선택 가구가 더 이상 놓여 있지 않으면 선택을 지운다.
        var selected = mSelected.Value;
        if (selected.IsValid && (selected.PlacementId < 0 || !mDicPlacedFurniture.ContainsKey(selected.PlacementId)))
            mSelected.Value = SelectedFurniture.None;

        Physics2D.SyncTransforms();
        mInventoryVersion.Value++;
        mPlacedLayoutChanged.OnNext(Unit.Default);
        mIsUndoAvailable.Value = mUndoStack.Count > 0;
    }

    private void ClearUndo()
    {
        mOpenUndoGroup = null;
        mUndoStack.Clear();
        mIsUndoAvailable.Value = false;
    }

    private void PushUndo(PlacementUndoEntry entry)
    {
        if (entry == null || entry.IsEmpty)
            return;

        mUndoStack.Add(entry);
        if (mUndoStack.Count > MAX_UNDO_COUNT)
            mUndoStack.RemoveAt(0);
        mIsUndoAvailable.Value = true;
    }

    private PlacementUndoEntry GetOpenUndoGroup()
    {
        mOpenUndoGroup ??= new PlacementUndoEntry();
        return mOpenUndoGroup;
    }

    private static void RecordFloorTileBefore(PlacementUndoEntry undo, int floor, Vector2Int cell, int beforeTid)
    {
        if (undo != null && !undo.FloorTilesBefore.ContainsKey((floor, cell)))
            undo.FloorTilesBefore[(floor, cell)] = beforeTid;
    }

    private void RemovePlacementForUndo(int placementId, TilePlacementArea[] allAreas)
    {
        if (!mDicPlacedFurniture.TryGetValue(placementId, out var record))
            return;

        var area = FindAreaByFloor(allAreas, record.Floor);
        var placeable = area != null ? PlaceableObject.FindByPlacementId(area, placementId) : null;
        if (placeable != null)
            ReleasePlacedObject(placeable);
        else
            area?.ReleaseByPlacementId(placementId);

        mDicPlacedFurniture.Remove(placementId);
    }

    private void MoveBackForUndo(int placementId, PlacedFurnitureRecord before, TilePlacementArea[] allAreas)
    {
        if (!mDicPlacedFurniture.TryGetValue(placementId, out var record))
            return;

        var area = FindAreaByFloor(allAreas, record.Floor);
        var placeable = area != null ? PlaceableObject.FindByPlacementId(area, placementId) : null;
        if (placeable == null)
            return;

        area.ReleaseByPlacementId(placementId);
        placeable.SetOrientation(before.Direction, before.FlipX);
        placeable.transform.position = before.Position;
        OccupyPlaceable(placeable);
        UpdatePlacementPosition(placementId, before.Position, before.Floor, before.Cell, before.Direction, before.FlipX);
    }

    private void RestoreFloorTilesForUndo(Dictionary<(int floor, Vector2Int cell), int> tilesBefore, TilePlacementArea[] allAreas)
    {
        foreach (var floorGroup in tilesBefore.GroupBy(pair => pair.Key.floor))
        {
            var area = FindAreaByFloor(allAreas, floorGroup.Key);
            var floorTiles = GetOrCreateFloorTiles(floorGroup.Key);

            foreach (var tidGroup in floorGroup.GroupBy(pair => pair.Value))
            {
                var cells = tidGroup.Select(pair => new Vector3Int(pair.Key.cell.x, pair.Key.cell.y, 0)).ToList();
                if (tidGroup.Key <= 0)
                {
                    foreach (var pair in tidGroup)
                        floorTiles.Remove(pair.Key.cell);
                    if (area != null)
                        foreach (var cell in cells)
                            area.EraseFloorTile(cell);
                    continue;
                }

                foreach (var pair in tidGroup)
                    floorTiles[pair.Key.cell] = tidGroup.Key;
                var tile = GetFurnitureVisual(tidGroup.Key, false)?.FloorTile;
                if (area != null && tile != null)
                    area.SetFloorTiles(cells, tile);
            }
        }
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        foreach (var pair in mOwnedFurniture)
            data.OwnedFurniture.Add(new OwnedFurnitureSaveEntry { Tid = pair.Key.tid, IsSub = pair.Key.isSub, Count = pair.Value, ColorIndex = pair.Key.color });
        foreach (var pair in mDicPlacedFurniture)
        {
            var record = pair.Value;
            data.PlacedFurniture.Add(new PlacedFurnitureSaveEntry
            {
                PlacementId = pair.Key, Tid = record.Tid, Position = record.Position, Floor = record.Floor, Cell = record.Cell, IsSub = record.IsSub,
                Direction = (int)record.Direction, FlipX = record.FlipX, Fixed = record.Fixed, ColorIndex = record.ColorIndex,
                Switch = (int)record.Switch,
            });
        }
        foreach (var (floor, cell, tid) in GetAllFloorTiles())
            data.FloorTiles.Add(new FloorTileSaveEntry { Floor = floor, Cell = cell, Tid = tid });
        data.AppliedPresetFloors.AddRange(mAppliedPresetFloors);
    }

    // 표에서 빠진 가구는 복원하지 않는다. 씬에 놓는 것은 로비가 준비된 뒤 RespawnSavedFurniture가 한다.
    public void ReadSave(SaveData data)
    {
        foreach (var entry in data.PlacedFurniture)
        {
            if (IsInTable(entry.Tid, entry.IsSub) && !IsFloorTileFurniture(entry.Tid, entry.IsSub))
                RestorePlacement(entry.PlacementId, entry.Tid, entry.Position, entry.Floor, entry.Cell, (CTable.eFurnitureDirection)entry.Direction, entry.FlipX,
                    entry.IsSub, entry.Fixed, entry.ColorIndex, (eFurnitureSwitch)entry.Switch);
        }
        foreach (var entry in data.FloorTiles)
        {
            if (IsFloorTileFurniture(entry.Tid, false))
                RestoreFloorTile(entry.Floor, entry.Cell, entry.Tid);
        }
        foreach (var entry in data.OwnedFurniture)
        {
            if (IsInTable(entry.Tid, entry.IsSub))
                RestoreOwned(entry.Tid, entry.IsSub, entry.Count, entry.ColorIndex);
        }
        EnsureOwnedCoversPlacements();
        RestoreAppliedPresetFloors(data.AppliedPresetFloors);
    }

    private static bool IsInTable(int tid, bool isSub) => isSub
        ? GameInstance.Table.Get<CTable.SubFurnitureRow>(tid) != null
        : GameInstance.Table.Get<CTable.FurnitureRow>(tid) != null;

    #endregion
}
