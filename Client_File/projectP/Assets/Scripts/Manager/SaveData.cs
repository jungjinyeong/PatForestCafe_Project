using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ItemSaveEntry
{
    public int Tid;
    public int Count;
}

[Serializable]
public class DessertSaveEntry
{
    public int Tid;
    // 품질 도입 전 세이브 호환용(합계). 품질별 배열이 비어 있으면 이 값을 하급으로 이관한다.
    public int Count;
    public int ProducedCount;
    // 품질별(인덱스 0=하급 1=중급 2=고급) 진열 수량 / 생산 재고.
    public List<int> CountByQuality = new List<int>();
    public List<int> ProducedByQuality = new List<int>();
}

[Serializable]
public class OvenTraySaveEntry
{
    public eOvenTrayState State;
    public int RecipeTid;
    public int Quantity;
    public List<int> BaseIngredientTids = new List<int>();
    public List<int> ExtraIngredientTids = new List<int>();
    public eDessertQuality Quality;
    public long BakeEndUnixSeconds;
    public int BakeDurationSeconds;
}

[Serializable]
public class PlacedFurnitureSaveEntry
{
    public int PlacementId;
    public int Tid;
    public Vector3 Position;
    // 층(WaypointGroup.Order) + footprint 기준 셀. 0층이면 Floor/Cell이 없던 구 세이브.
    public int Floor;
    public Vector2Int Cell;
    public int AssignedDessertTid;
    // true면 CTable.SubFurnitureRow, false면 CTable.FurnitureRow 소속 Tid.
    public bool IsSub;
    // 가구 방향(CTable.eFurnitureDirection, 바닥타일은 그림 회전 단계). 구 세이브는 0(Down).
    public int Direction;
    // 좌우반전(벽가구, 반전 허용 바닥타일). 구 세이브는 false.
    public bool FlipX;
    // 층 기본 배치의 고정 가구(옮기기/철거 불가, 보유 수에 안 잡힘).
    public bool Fixed;
    // 색상 번호(FurnitureVisualData 색상 목록 순서). 구 세이브는 0.
    public int ColorIndex;
}

// 칠해진 바닥 칸 1개. 층(WaypointGroup.Order) + 배치 칸 + 바닥타일 종류(FurnitureRow Tid).
[Serializable]
public class FloorTileSaveEntry
{
    public int Floor;
    public Vector2Int Cell;
    public int Tid;
}

// 보유 가구 수(구매한 총 개수, 배치된 것 포함). 보관 중 = Count − 배치 수.
[Serializable]
public class OwnedFurnitureSaveEntry
{
    public int Tid;
    public bool IsSub;
    public int Count;
    // 색상 번호. 구 세이브는 0(색별 보유 이전 기록은 모두 0번 색으로 본다).
    public int ColorIndex;
}

[Serializable]
public class DeliveryOrderSaveEntry
{
    public int OrderNo;
    public int DrinkTid;
    public int ToppingIngredientTid;
    public string IncludeTag;
    public string ExcludeTag;
}

[Serializable]
public class PickupDrinkSaveEntry
{
    // false면 빈 칸(JsonUtility는 리스트 원소 null을 저장하지 못해 칸 위치 유지를 위해 플래그로 둔다).
    public bool HasDrink;
    public int DrinkTid;
    public CTable.eDrinkTempType Temp;
    public List<int> BaseIngredientTids = new List<int>();
    public List<int> CustomIngredientTids = new List<int>();
}

[Serializable]
public class SaveData
{
    public List<ItemSaveEntry> Items = new List<ItemSaveEntry>();
    public List<ItemSaveEntry> Ingredients = new List<ItemSaveEntry>();
    public List<DessertSaveEntry> Desserts = new List<DessertSaveEntry>();
    public List<PlacedFurnitureSaveEntry> PlacedFurniture = new List<PlacedFurnitureSaveEntry>();
    // 바닥타일은 가구 배치(PlacedFurniture)가 아니라 칸 단위로 저장한다(2026-11-01~). 그 전 세이브의 바닥 배치는 불러올 때 버린다.
    public List<FloorTileSaveEntry> FloorTiles = new List<FloorTileSaveEntry>();
    // 없던 구 세이브는 배치된 가구 수로 채운다(PlacementModel.EnsureOwnedCoversPlacements).
    public List<OwnedFurnitureSaveEntry> OwnedFurniture = new List<OwnedFurnitureSaveEntry>();
    public List<int> DiscoveredRecipeTids = new List<int>();
    public int GoldIncomeUpgradeLevel;
    public int CafeLevel;
    public int CafeExp;
    public int BusinessDay;
    public bool BusinessClosed;
    public bool BusinessPreparing;
    // 마감 중(손님 퇴장 대기)에 저장된 세이브. 로드하면 마감 중으로 복원해 GameModeLobby가 마감을 끝내고 정산까지 진행한다.
    public bool BusinessClosing;
    public BusinessStats TodayStats = new BusinessStats();
    public BusinessStats NextDayStats = new BusinessStats();
    public int HiredWorkerCount;
    public List<int> WorkshopSlotIngredientTids = new List<int>();
    // 구 세이브(FloorLayoutVersion < 2) 읽기 전용 — "Order 1~N층까지 열림". 새 세이브는 UnlockedFloors를 쓴다.
    public int HighestUnlockedFloor;
    // 열린 층 ID 목록(Floor.csv Tid = WaypointGroup.Order).
    public List<int> UnlockedFloors = new List<int>();
    // 층 기본 배치(FloorPresetData)를 이미 깐 층 ID 목록. 여기 없는 열린 층은 로비 진입 시 기본 배치가 깔린다.
    public List<int> AppliedPresetFloors = new List<int>();
    // 층 ID 체계 버전. 3 = 아래→위 1~7(특별 공방 B2 B1 1F T1 T2 T3, 웹시안 층 모양). 2 = 같은 ID의 B3~T3 직사각형 층. 0/1 = 그 이전(B2가 Order 1이던 6층 구성).
    public int FloorLayoutVersion;
    // 가구 크기 체계 버전. 1 = 가구 그림 PPU 32·칸 2배(2026-12-22). 0 = 그 이전(PPU 64) — 불러올 때 배치를 다시 깐다.
    public int FurnitureScaleVersion;
    public List<int> HiredStaffTids = new List<int>();
    public List<DeliveryOrderSaveEntry> DeliveryOrders = new List<DeliveryOrderSaveEntry>();
    public List<PickupDrinkSaveEntry> PickupDrinks = new List<PickupDrinkSaveEntry>();
    public long NextOrderRefillUnixSeconds;
    public int NextOrderNo;
    public int OvenLevel;
    public List<OvenTraySaveEntry> OvenTrays = new List<OvenTraySaveEntry>();
    public long LastSaveUnixSeconds;
}
