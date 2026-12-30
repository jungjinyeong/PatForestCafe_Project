using System;
using System.Collections.Generic;
using CTable;
using UnityEngine;

[Serializable]
public class ItemSaveEntry
{
    public int Tid;
    public int Count;
}

[Serializable]
public class PlacedFurnitureSaveEntry
{
    public int PlacementId;
    public int Tid;
    public Vector3 Position;
    // 층(WaypointGroup.Order) + footprint 기준 셀.
    public int Floor;
    public Vector2Int Cell;
    // true면 CTable.SubFurnitureRow, false면 CTable.FurnitureRow 소속 Tid.
    public bool IsSub;
    // 가구 방향(CTable.eFurnitureDirection, 바닥타일은 그림 회전 단계).
    public int Direction;
    // 좌우반전(벽가구, 반전 허용 바닥타일).
    public bool FlipX;
    // 층 기본 배치의 고정 가구(옮기기/철거 불가, 보유 수에 안 잡힘).
    public bool Fixed;
    // 색상 번호(FurnitureVisualData 색상 목록 순서).
    public int ColorIndex;
    // 켜고 끄는 가구의 상태(eFurnitureSwitch). 구 세이브는 0(자동).
    public int Switch;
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
    public int ColorIndex;
}

[Serializable]
public class FarmSlotSaveEntry
{
    public int Place;
    public int Index;
    public bool IsUnlocked;
    public int ItemTid;
    public int State;
    public float Progress;
    public double CareEndAt;
    public double CareReadyAt;
}

[Serializable]
public class KitchenSaveEntry
{
    public int Tid;
    public bool IsUnlocked;
    public int ProductTid;
    public int TargetStock;
    public int BatchTid;
    public int BatchCount;
    public float Progress;
    public int LastTid;
    public int LastYield;
    public bool IsBonusPending;
    public double BonusReadyAt;
}

[Serializable]
public class OvenSaveEntry
{
    public int PlacementId;
    public int TrayCount;
    public int BreadTid;
    public int BakingTid;
    public int BakingCount;
    public float Progress;
    public int DoneTid;
    public int DoneCount;
    // 한 번에 굽기로 고른 수. 이 값이 없던 세이브는 0이고, 최대로 굽는다.
    public int Quantity;
}

// 추가 재료를 넣은 빵 종류. 창고·진열대·오븐의 빵 Tid가 이 번호를 가리킨다.
[Serializable]
public class BreadMixSaveEntry
{
    public int Tid;
    public int BaseTid;
    public List<int> Extras = new List<int>();
}

[Serializable]
public class StandSaveEntry
{
    public int PlacementId;
    public List<int> BreadTids = new List<int>();
}

[Serializable]
public class TerraceShopSaveEntry
{
    public int PlacementId;
    public int Stock;
    public int TodaySold;
    public int TodayGold;
}

[Serializable]
public class StaffSaveEntry
{
    public int Tid;
    public int Level;
    public int Post;
    public bool HasPending;
    public int PendingPost;
    public double WorkedHours;
    public double EarnedWage;
    public long UnpaidWage;
}

[Serializable]
public class ResumeSaveEntry
{
    public int Tid;
    public int Level;
}

[Serializable]
public class WageLineSaveEntry
{
    public string Name;
    public float Hours;
    public long Wage;
}

// 배달 요청과 픽업대의 컵이 같은 형식을 쓴다(컵은 OrderNo·IsAccepted를 쓰지 않음).
[Serializable]
public class DeliveryOrderSaveEntry
{
    public int OrderNo;
    public bool IsAccepted;
    public int DrinkTid;
    public eDrinkTempType Temp;
    public List<DrinkStrengthSaveEntry> Strengths = new List<DrinkStrengthSaveEntry>();
    // 옛 세이브의 블렌더·탬핑. 읽기만 한다(Strengths가 비어 있을 때).
    public int Blend;
    public int Tamp;
    public List<int> Extras = new List<int>();
}

// 세기 항목(DrinkStrength.csv) 하나와 고른 단계(1~3).
[Serializable]
public class DrinkStrengthSaveEntry
{
    public int Tid;
    public int Level;
}

[Serializable]
public class DeliveryReviewSaveEntry
{
    public int OrderNo;
    public int DrinkTid;
    public int Stars;
    public string ReasonKey;
    public int Gold;
    public double ArriveAt;
}

[Serializable]
public class RecipeHintSaveEntry
{
    public int DrinkTid;
    public List<int> IngredientTids = new List<int>();
}

[Serializable]
public class ChatNotifiedSaveEntry
{
    public int Place;
    public int Index;
    public int State;
}

[Serializable]
public class SaveData
{
    // 저장 형식 버전. 1 = 기획서 v5(2026-12-25~). 0 = 그 이전 — SaveManager가 이어 쓸 수 있는 값만 옮긴다.
    public int Version;
    // 플레이어가 정한 저장 이름. 비면 칸 번호로 된 기본 이름을 보여 준다.
    public string SlotName;

    public List<ItemSaveEntry> Items = new List<ItemSaveEntry>();
    // 창고(원재료·가공품·빵).
    public List<ItemSaveEntry> Storage = new List<ItemSaveEntry>();

    public List<BreadMixSaveEntry> BreadMixes = new List<BreadMixSaveEntry>();

    public List<PlacedFurnitureSaveEntry> PlacedFurniture = new List<PlacedFurnitureSaveEntry>();
    // 바닥타일은 가구 배치(PlacedFurniture)가 아니라 칸 단위로 저장한다.
    public List<FloorTileSaveEntry> FloorTiles = new List<FloorTileSaveEntry>();
    public List<OwnedFurnitureSaveEntry> OwnedFurniture = new List<OwnedFurnitureSaveEntry>();
    public List<int> OwnedSkins = new List<int>();
    public List<StandSaveEntry> Stands = new List<StandSaveEntry>();
    public List<OvenSaveEntry> Ovens = new List<OvenSaveEntry>();
    public List<OvenSaveEntry> StoredOvens = new List<OvenSaveEntry>();
    public int OvenMax;
    public List<TerraceShopSaveEntry> TerraceShops = new List<TerraceShopSaveEntry>();

    public List<FarmSlotSaveEntry> FarmSlots = new List<FarmSlotSaveEntry>();
    public List<int> UnlockedSeeds = new List<int>();
    public List<KitchenSaveEntry> Kitchens = new List<KitchenSaveEntry>();
    public List<StaffSaveEntry> Staffs = new List<StaffSaveEntry>();
    public List<ResumeSaveEntry> Resumes = new List<ResumeSaveEntry>();

    public List<int> DiscoveredRecipeTids = new List<int>();
    // 책장에서 아직 보지 않은 새 레시피.
    public List<int> NewRecipeTids = new List<int>();
    public List<string> FailedCombos = new List<string>();
    public List<RecipeHintSaveEntry> RecipeHints = new List<RecipeHintSaveEntry>();

    public List<DeliveryOrderSaveEntry> DeliveryOrders = new List<DeliveryOrderSaveEntry>();
    public List<DeliveryOrderSaveEntry> DeliveryCups = new List<DeliveryOrderSaveEntry>();
    public List<DeliveryReviewSaveEntry> DeliveryReviews = new List<DeliveryReviewSaveEntry>();
    public int DeliveryStamps;
    public int NextOrderNo;

    public List<ChatMessage> ChatLog = new List<ChatMessage>();
    public List<ChatNotifiedSaveEntry> ChatNotified = new List<ChatNotifiedSaveEntry>();

    // 진행
    public double PlayTime;
    public int CafeExp;
    public int BusinessDay;
    public int BusinessState;
    public double ClockHour;
    public BusinessStats TodayStats = new BusinessStats();
    public List<SoldCountEntry> TodaySold = new List<SoldCountEntry>();
    public List<SoldCountEntry> TotalSold = new List<SoldCountEntry>();
    public int YesterdayTopDrinkTid;
    public float GuestCharge;
    public float OrderHours;
    public long LastWagePaid;
    public long LastWageCarriedIn;
    public long LastWageCarriedOut;
    public List<WageLineSaveEntry> LastWageLines = new List<WageLineSaveEntry>();
    public int WeatherToday;
    public int WeatherTomorrow;

    // 열린 층 ID 목록(Floor.csv Tid = WaypointGroup.Order)과 보고 있던 곳.
    public List<int> UnlockedFloors = new List<int>();
    public int CurrentPlace;
    public int LastCafeFloor;
    // 층 기본 배치(FloorPresetData)를 이미 깐 층. 여기 없는 열린 층은 로비 진입 시 기본 배치가 깔린다.
    public List<int> AppliedPresetFloors = new List<int>();
    // 층 모양 버전과 가구 크기 버전(SaveManager.FLOOR_LAYOUT_VERSION / FURNITURE_SCALE_VERSION). 낮으면 배치를 다시 깐다.
    public int FloorLayoutVersion;
    public int FurnitureScaleVersion;
    // 나고 프롤로그를 아직 끝내지 않은 새 게임. 이 값이 없던 세이브는 false라 프롤로그가 나오지 않는다.
    public bool IsProloguePending;
    // 프롤로그를 이어 할 장면. 이 값이 없던 세이브는 0(첫 장면)이다.
    public int PrologueScene;

    // ── Version 0 세이브를 읽을 때만 쓴다. 새로 저장할 때는 비어 있다. ──
    public List<ItemSaveEntry> Ingredients = new List<ItemSaveEntry>();
    public int CafeLevel;
    // "Order 1~N층까지 열림"(FloorLayoutVersion 2 이전).
    public int HighestUnlockedFloor;
}
