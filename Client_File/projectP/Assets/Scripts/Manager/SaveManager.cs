using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UnityEngine;

// 진행 저장. 구매·배치 확정·직원 이동·레시피 발견·다음 날 준비처럼 중요한 순간에는 RequestSave()로 곧바로,
// 그 밖에는 Balance.AutoSaveInterval(60초)마다, 그리고 게임을 끌 때 저장한다.
// 게임을 꺼 둔 동안의 수익은 없다 — 모든 곳이 끈 시점부터 이어진다.
public class SaveManager : MonoBehaviour
{
    // 저장 형식 버전(SaveData.Version). 1 = 기획서 v5.
    private const int SAVE_VERSION = 1;
    // 연달아 들어온 저장 요청을 한 번으로 묶는 시간(초).
    private const float REQUEST_DELAY = 0.5f;

    // 지금 하는 저장 칸(1~SaveSlotFile.SLOT_COUNT). 0이면 아직 고르지 않았다.
    // 언어를 바꿔 다시 시작(GameInstance.Restart)해도 같은 칸으로 이어지도록 static이다.
    private static int sCurrentSlot;
    public static int CurrentSlot => sCurrentSlot;

    // false면 Save()가 아무것도 쓰지 않는다. 가구 테스트 씬(GameModeFurnitureTest)처럼 실제 세이브를 덮어쓰면 안 되는 곳에서 끈다.
    private bool mIsSaveEnabled = true;
    private bool mIsReady;
    private float mRequestLeft = -1f;
    private float mAutoSaveLeft;
    // 지금 하는 저장의 이름(플레이어가 정함). 비면 칸 번호로 된 기본 이름을 보여 준다.
    private string mSlotName;

    // 나고 프롤로그를 봐야 하는지. 저장 파일 없이 시작한 새 게임에서만 켜지고, 끝까지 보거나 건너뛰면 꺼진다.
    public bool IsProloguePending { get; private set; }
    // 마지막으로 시작한 프롤로그 장면(PrologueDirector.ePrologueScene). 껐다 켜면 그 장면 처음부터 이어 한다.
    public int PrologueScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSlot() => sCurrentSlot = 0;

    // slot을 불러온다. 빈 칸이면 새 게임을 시작하고 바로 저장해 칸을 채운다.
    // 고르기 전에는 아무것도 불러오지도 저장하지도 않는다. GameInstance.BeginGame이 부른다.
    public void Begin(int slot, string newName)
    {
        sCurrentSlot = slot;
        mSlotName = newName;
        bool isNew = !SaveSlotFile.Exists(slot);
        Load();
        mAutoSaveLeft = Balance.AutoSaveInterval;
        mRequestLeft = -1f;
        mIsReady = true;
        if (isNew)
            Save();
    }

    // 끄면 자동 저장도 멈춘다(로드한 데이터는 그대로 쓴다).
    public void SetSaveEnabled(bool isEnabled) => mIsSaveEnabled = isEnabled;

    // 프롤로그를 끝까지 봤거나 건너뛰었다. 다시 나오지 않게 바로 저장한다.
    public void CompletePrologue()
    {
        if (!IsProloguePending)
            return;

        IsProloguePending = false;
        Save();
    }

    // 프롤로그 장면을 시작했다. 중간에 꺼도 여기서 이어지게 바로 저장한다.
    public void SetPrologueScene(int scene)
    {
        if (!IsProloguePending || PrologueScene == scene)
            return;

        PrologueScene = scene;
        Save();
    }

    // 게임이 바뀌는 동안(재시작·종료 처리) 더 저장하지 않게 한다.
    public void StopAutoSave() => mIsReady = false;

    // 잠시 뒤 한 번 저장한다. 같은 순간에 여러 곳에서 불러도 파일은 한 번만 쓴다.
    public void RequestSave()
    {
        if (mIsReady && mRequestLeft < 0f)
            mRequestLeft = REQUEST_DELAY;
    }

    // SimulationManager가 매 갱신 마지막에 부른다.
    public void Tick(float dt)
    {
        mAutoSaveLeft -= dt;
        if (mRequestLeft >= 0f)
        {
            mRequestLeft -= dt;
            if (mRequestLeft < 0f)
                mAutoSaveLeft = 0f;
        }

        if (mAutoSaveLeft <= 0f)
            Save();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            Save();
    }

    private void OnApplicationQuit() => Save();

    #region 저장

    public void Save()
    {
        mRequestLeft = -1f;
        mAutoSaveLeft = Balance.AutoSaveInterval;
        if (!mIsSaveEnabled || !mIsReady || GameInstance.Model?.Item == null)
            return;

        SaveSlotFile.Write(sCurrentSlot, CreateSaveData());
    }

    private SaveData CreateSaveData()
    {
        var model = GameInstance.Model;
        var data = new SaveData
        {
            Version = SAVE_VERSION,
            FloorLayoutVersion = FLOOR_LAYOUT_VERSION,
            FurnitureScaleVersion = FURNITURE_SCALE_VERSION,
            IsProloguePending = IsProloguePending,
            PrologueScene = PrologueScene,
            SlotName = mSlotName,
            PlayTime = GameInstance.Time.PlayTime,
            ClockHour = GameInstance.Time.ExactHour,
            CafeExp = model.Cafe.Exp.Value,
        };

        foreach (var item in model.Item.GetAll())
            data.Items.Add(new ItemSaveEntry { Tid = item.Tid, Count = item.Count.Value });
        foreach (var wealth in model.Item.GetAllWealth())
            data.Items.Add(new ItemSaveEntry { Tid = wealth.Tid, Count = wealth.Count.Value });

        // 손님은 저장하지 않으므로, 집었지만 아직 결제하지 않은 빵은 창고 수량에 더해 둔다.
        var heldBreads = GameInstance.Spawn != null ? GameInstance.Spawn.GetUnpaidBreads() : new List<int>();
        foreach (var item in model.Storage.GetAll().Where(i => !i.IsInfinite))
            data.Storage.Add(new ItemSaveEntry { Tid = item.Tid, Count = item.Count.Value + heldBreads.Count(b => b == item.Tid) });

        model.Bread.WriteSave(data);
        model.Placement.WriteSave(data);
        model.Skin.WriteSave(data);
        model.Stand.WriteSave(data);
        model.Oven.WriteSave(data);
        model.Terrace.WriteSave(data);
        model.Farm.WriteSave(data);
        model.Kitchen.WriteSave(data);
        model.Staff.WriteSave(data);
        model.RecipeBook.WriteSave(data);
        model.Delivery.WriteSave(data);
        model.Business.WriteSave(data);
        model.Village.WriteSave(data);
        model.Floor.WriteSave(data);
        model.Chat.WriteSave(data);
        return data;
    }

    #endregion

    #region 불러오기

    private void Load()
    {
        // 읽을 수 없는 파일(.broken)로 새로 시작할 때는 하던 사람이므로 프롤로그를 틀지 않는다.
        IsProloguePending = !SaveSlotFile.Exists(sCurrentSlot);
        PrologueScene = 0;

        var data = ReadFile();
        if (data == null)
        {
            StartNewGame();
            return;
        }

        IsProloguePending = data.IsProloguePending;
        PrologueScene = data.PrologueScene;
        mSlotName = data.SlotName;

        if (data.Version < 1)
        {
            // 옛 세이브는 새 게임 상태를 먼저 깔고, 이어 쓸 수 있는 값만 덮어쓴다.
            StartNewGame();
            // 이미 놓여 있던 오븐은 그대로 쓴다. 층 모양이 바뀐 세이브는 배치를 지우므로 그 전에 센다.
            GameInstance.Model.Oven.RestoreLegacyMax(CountPlaced(data, eFurnitureType.Oven));
            MigrateFloorLayout(data);
            MigrateFurnitureScale(data);
            MigrateToV5(data);
            GameInstance.Model.Cafe.RestoreFromLegacyLevel(data.CafeLevel);
        }
        else
        {
            MigrateFloorLayout(data);
            MigrateFurnitureScale(data);
            GameInstance.Model.Cafe.Restore(data.CafeExp);
        }

        var model = GameInstance.Model;
        foreach (var entry in data.Items)
            model.Item.SetByTid(entry.Tid, entry.Count);
        model.Bread.ReadSave(data);
        foreach (var entry in data.Storage)
            model.Storage.Set(entry.Tid, entry.Count);

        GameInstance.Time.RestorePlayTime(data.PlayTime);
        model.RecipeBook.ReadSave(data);
        model.Floor.ReadSave(data);
        model.Placement.ReadSave(data);
        model.Skin.ReadSave(data);
        model.Business.ReadSave(data);

        if (data.Version >= 1)
        {
            model.Stand.ReadSave(data);
            model.Oven.ReadSave(data);
            model.Terrace.ReadSave(data);
            model.Farm.ReadSave(data);
            model.Kitchen.ReadSave(data);
            model.Staff.ReadSave(data);
            model.Delivery.ReadSave(data);
            model.Village.ReadSave(data);
            model.Chat.ReadSave(data);
        }
        Logger.Log($"[SaveManager] 불러오기 완료: {SaveSlotFile.GetPath(sCurrentSlot)}");
    }

    private static SaveData ReadFile()
    {
        if (!SaveSlotFile.Exists(sCurrentSlot))
        {
            Logger.Log("[SaveManager] 저장 파일이 없어 새 게임으로 시작합니다.");
            return null;
        }

        var data = SaveSlotFile.Read(sCurrentSlot);
        if (data != null)
            return data;

        // 다음 저장이 원본을 덮어쓰지 않도록 따로 남기고 새 게임으로 시작한다.
        SaveSlotFile.KeepBroken(sCurrentSlot);
        return null;
    }

    // 새 게임의 시작 상태. 처음부터 열린 칸·씨앗·레시피·시설은 각 모델의 Init이 채운다.
    private static void StartNewGame()
    {
        var model = GameInstance.Model;
        model.Item.GetWealth(eMoneyType.Gold)?.Set(Balance.StartGold);
        model.Item.SetByTid(ItemModel.TICKET_TID, Balance.StartTicket);

        foreach (var item in model.Storage.GetAll())
        {
            if (item.Ingredient != null)
                item.Set(item.Ingredient.StartCount);
        }

        // 밭과 목장의 첫 칸에는 기본 재료가 자라고 있다. 둘째 칸은 태블릿으로 직접 정한다.
        PlantFirst(eIngredientPlace.Farm);
        PlantFirst(eIngredientPlace.Ranch);

        var staffs = GameInstance.Table.GetTable<StaffRow>();
        if (staffs != null)
        {
            foreach (var row in staffs.All.Values.OrderBy(r => r.Tid).Take(Balance.StartStaff))
                model.Staff.AddStaff(row.Tid, 1);
        }
        model.Staff.ReceiveMorningResumes(true);
        model.Chat.AddGreeting();
    }

    private static void PlantFirst(eIngredientPlace place)
    {
        var seed = FarmModel.GetSeedRows(place).FirstOrDefault(r => r.IsDefaultSeed);
        if (seed != null)
            GameInstance.Model.Farm.TryPlant(GameInstance.Model.Farm.GetSlot(place, 1), seed.Tid);
    }

    #endregion

    #region 옛 세이브

    // 층 모양 버전(SaveData.FloorLayoutVersion). 3 = 웹시안 맵(2026-12-24), 5 = 1.5배 확대로 확정(LobbyMapLayoutData.CellScale 1.5).
    // 맵을 바꾸면 칸 위치가 모두 바뀌므로 이 값을 올려 배치를 다시 깐다.
    private const int FLOOR_LAYOUT_VERSION = 5;

    // 가구 크기 버전(SaveData.FurnitureScaleVersion). 2 = 새 도트 그림으로 시설·진열대·테이블 칸 크기 변경(2026-12-23).
    private const int FURNITURE_SCALE_VERSION = 2;

    // 배치·칠한 바닥타일만 버리고(보유 수는 그대로라 보관 중으로 돌아감) 로비 진입 때 열린 층에 기본 배치를 다시 깐다(UIRootLobby).
    private static void MigrateFloorLayout(SaveData data)
    {
        if (data.FloorLayoutVersion >= FLOOR_LAYOUT_VERSION)
            return;

        if (data.FloorLayoutVersion < 2)
        {
            // B2가 Order 1이던 6층 구성: 열린 층은 "Order 1~HighestUnlockedFloor"였고 지금보다 ID가 1 작다.
            data.UnlockedFloors = Enumerable.Range(1, Mathf.Max(0, data.HighestUnlockedFloor)).Select(f => f + 1).ToList();
        }

        int dropped = data.PlacedFurniture.Count;
        data.PlacedFurniture.Clear();
        data.FloorTiles.Clear();
        GameInstance.Model.Placement.NeedsLayoutRebuild = true;
        data.FloorLayoutVersion = FLOOR_LAYOUT_VERSION;
        Logger.Log($"[SaveManager] 층 모양이 바뀐 옛 세이브라 배치 {dropped}건을 보관함으로 돌리고 기본 배치를 다시 깝니다.");
    }

    private static void MigrateFurnitureScale(SaveData data)
    {
        if (data.FurnitureScaleVersion >= FURNITURE_SCALE_VERSION)
            return;

        int dropped = data.PlacedFurniture.Count;
        data.PlacedFurniture.Clear();
        data.FurnitureScaleVersion = FURNITURE_SCALE_VERSION;
        GameInstance.Model.Placement.NeedsLayoutRebuild = true;
        Logger.Log($"[SaveManager] 가구 크기가 바뀐 옛 세이브라 배치 {dropped}건을 보관함으로 돌리고 기본 배치를 다시 깝니다.");
    }

    // v5에서 이름이 바뀐 재료: 옛 빵 재료(2000NN) → 가공품·원재료.
    private static readonly Dictionary<int, int> LEGACY_INGREDIENT_TIDS = new Dictionary<int, int>
    {
        { 200002, 110001 }, // 버터
        { 200005, 100032 }, // 달걀
        { 200006, 100002 }, // 우유
        { 200007, 110008 }, // 팥앙금
        { 200008, 110006 }, // 치즈
    };

    // 이어 쓰는 값: 골드·연구권·가구·바닥타일·날짜·열린 층·배운 레시피·재료 수량. 나머지(오븐 트레이·공방·옛 직원·옛 의뢰)는 버린다.
    private static void MigrateToV5(SaveData data)
    {
        foreach (var entry in data.Ingredients)
        {
            int tid = LEGACY_INGREDIENT_TIDS.TryGetValue(entry.Tid, out int current) ? current : entry.Tid;
            var saved = data.Storage.Find(s => s.Tid == tid);
            if (saved == null)
                data.Storage.Add(saved = new ItemSaveEntry { Tid = tid });
            saved.Count = Mathf.Min(Balance.StorageMax, saved.Count + entry.Count);
        }

        // 가공 시설의 칸 크기가 바뀌었다. 보관함으로 돌리면 조리실에 들어갈 때 다시 놓인다(PlacementModel.EnsureRequiredFacilities).
        data.PlacedFurniture.RemoveAll(p => !p.IsSub && GameInstance.Table.Get<FurnitureRow>(p.Tid)?.FurnitureType == eFurnitureType.ProcessingMachine);

        // 빵은 진열대가 있어야 팔린다.
        GameInstance.Model.Placement.NeedsFirstStand = CountPlaced(data, eFurnitureType.DessertTable) == 0;

        // 날짜는 잇고, 하던 영업은 그날 준비 상태로 돌린다.
        data.BusinessState = (int)eBusinessState.Preparing;
        data.TodayStats = new BusinessStats();
        data.LastCafeFloor = 0;
        data.CurrentPlace = 0;
        Logger.Log("[SaveManager] 기획서 v5 이전 세이브를 새 형식으로 옮겼습니다.");
    }

    private static int CountPlaced(SaveData data, eFurnitureType type) =>
        data.PlacedFurniture.Count(p => !p.IsSub && GameInstance.Table.Get<FurnitureRow>(p.Tid)?.FurnitureType == type);

    #endregion
}
