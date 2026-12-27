using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 층과 장소. ID는 Floor.csv Tid이고 씬의 WaypointGroup.Order와 같다. 카페 층(매장·테라스)은 똘이에게서 해금하고,
// 조리실·밭·목장은 손님이 오지 않으며 처음부터 열려 있다.
public class FloorModel : IModelBase
{
    private readonly List<FloorRow> mFloors = new List<FloorRow>();
    private readonly HashSet<int> mUnlockedFloors = new HashSet<int>();

    // 층 이동 패널에 보이는 순서(Floor.csv SortOrder).
    public IReadOnlyList<FloorRow> Floors => mFloors;
    public IEnumerable<int> UnlockedFloors => mUnlockedFloors;

    // 처음 화면에 보여 줄 층 = 처음부터 열린 매장층(1F).
    public int DefaultViewFloor { get; private set; }

    // 해금 상태가 바뀔 때마다 발행(상점·층 이동 패널 갱신).
    public IReadOnlyReactiveProperty<int> UnlockedCount => mUnlockedCount;
    private readonly ReactiveProperty<int> mUnlockedCount = new ReactiveProperty<int>(0);

    // 플레이 중 층을 새로 해금했을 때 그 층 ID를 발행한다(세이브 복원 때는 발행하지 않음). 층 기본 배치 적용(UIRootLobby)용.
    public IObservable<int> FloorUnlocked => mFloorUnlocked;
    private readonly Subject<int> mFloorUnlocked = new Subject<int>();

    // 지금 보고 있는 곳(LobbyFloorCameraController가 갱신). 가구를 사면 이 층에 놓는다.
    public IReadOnlyReactiveProperty<int> ViewingFloor => mViewingFloor;
    private readonly ReactiveProperty<int> mViewingFloor = new ReactiveProperty<int>(0);

    // 마지막으로 본 카페 층. 조리실·밭·목장에서 카페로 돌아갈 때 쓴다.
    public int LastCafeFloor { get; private set; }

    public void Init()
    {
        mFloors.Clear();
        var table = GameInstance.Table?.GetTable<FloorRow>();
        if (table != null)
            mFloors.AddRange(table.All.Values.OrderBy(r => r.SortOrder));

        DefaultViewFloor = mFloors.Where(f => f.FloorType == eFloorType.Store).OrderBy(f => f.UnlockOrder).FirstOrDefault()?.Tid ?? 0;
        LastCafeFloor = DefaultViewFloor;
        mViewingFloor.Value = DefaultViewFloor;

        mUnlockedFloors.Clear();
        foreach (var row in mFloors)
        {
            if (row.UnlockOrder <= 0)
                mUnlockedFloors.Add(row.Tid);
        }
        mUnlockedCount.Value = mUnlockedFloors.Count;
    }

    public FloorRow GetFloor(int floor) => mFloors.Find(f => f.Tid == floor);
    public bool Exists(int floor) => GetFloor(floor) != null;
    public string GetName(int floor) => GetFloor(floor)?.Name ?? floor.ToString();
    public eFloorType GetFloorType(int floor) => GetFloor(floor)?.FloorType ?? eFloorType.Store;
    public bool IsUnlocked(int floor) => mUnlockedFloors.Contains(floor);

    // 손님이 빵과 음료를 사러 가는 매장층인지.
    public bool IsStoreFloor(int floor) => GetFloor(floor)?.FloorType == eFloorType.Store;
    // 손님이 다니고 가구를 놓는 카페 층(매장·테라스)인지.
    public bool IsCafeFloor(int floor) => IsStoreFloor(floor) || GetFloor(floor)?.FloorType == eFloorType.Terrace;

    // 그 종류의 장소(조리실·밭·목장)는 하나씩이다. 없으면 0.
    public int GetPlaceFloor(eFloorType type) => mFloors.FirstOrDefault(f => f.FloorType == type)?.Tid ?? 0;

    // step만큼 위(+)·아래(-)에 있는 열린 카페 층. 끝이면 그대로 돌려준다.
    public int GetNextCafeFloor(int floor, int step)
    {
        // SortOrder는 위층부터 매긴다.
        var opened = mFloors.Where(f => IsCafeFloor(f.Tid) && IsUnlocked(f.Tid)).Select(f => f.Tid).ToList();
        int index = opened.IndexOf(floor);
        return index < 0 ? floor : opened[Math.Max(0, Math.Min(opened.Count - 1, index - step))];
    }

    public void SetViewingFloor(int floor)
    {
        if (!Exists(floor))
            return;
        if (IsCafeFloor(floor))
            LastCafeFloor = floor;
        mViewingFloor.Value = floor;
    }

    #region 해금

    // 지금 살 수 있는지. 못 사는 까닭은 GetLockReason으로 보여 준다.
    public bool CanUnlock(int floor) => string.IsNullOrEmpty(GetLockReason(floor)) && !IsUnlocked(floor);

    // 잠긴 까닭 한 줄. 골드만 있으면 열 수 있으면 빈 문자열.
    public string GetLockReason(int floor)
    {
        var row = GetFloor(floor);
        if (row == null || IsUnlocked(floor))
            return string.Empty;
        if (!row.IsReleased)
            return Localize.Get("Floor_LockLater");
        if (row.UnlockStage > GameInstance.Model.Cafe.Stage.Value)
            return Localize.Format("Floor_LockStage", row.UnlockStage);

        var previous = mFloors.FirstOrDefault(f => f.FloorType == row.FloorType && f.UnlockOrder == row.UnlockOrder - 1);
        return previous != null && !IsUnlocked(previous.Tid) ? Localize.Format("Floor_LockOrder", previous.Name) : string.Empty;
    }

    public bool TryUnlock(int floor)
    {
        if (!CanUnlock(floor) || !GameInstance.Model.Item.TrySpendGold(GetFloor(floor).UnlockCost))
            return false;

        mUnlockedFloors.Add(floor);
        mUnlockedCount.Value = mUnlockedFloors.Count;
        mFloorUnlocked.OnNext(floor);
        GameInstance.Save.RequestSave();
        return true;
    }

    #endregion

    public void WriteSave(SaveData data)
    {
        data.UnlockedFloors.AddRange(mUnlockedFloors);
        data.CurrentPlace = mViewingFloor.Value;
        data.LastCafeFloor = LastCafeFloor;
    }

    // 처음부터 열린 층에 저장된 층을 더한다. 표에 없는 층 ID는 무시한다.
    public void ReadSave(SaveData data)
    {
        foreach (int floor in data.UnlockedFloors)
        {
            if (Exists(floor))
                mUnlockedFloors.Add(floor);
        }
        mUnlockedCount.Value = mUnlockedFloors.Count;

        if (IsUnlocked(data.LastCafeFloor) && IsCafeFloor(data.LastCafeFloor))
            LastCafeFloor = data.LastCafeFloor;
        if (IsUnlocked(data.CurrentPlace))
            SetViewingFloor(data.CurrentPlace);
    }

    public void Dispose()
    {
        mFloors.Clear();
        mUnlockedFloors.Clear();
        mUnlockedCount.Dispose();
        mFloorUnlocked.Dispose();
        mViewingFloor.Dispose();
    }
}
