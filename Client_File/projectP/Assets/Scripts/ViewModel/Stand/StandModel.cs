using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 놓인 빵 진열대 한 대. 칸마다 빵 하나(0 = 빈 칸)이고, 한 진열대에 여러 종류가 섞일 수 있다.
public class StandData
{
    public int PlacementId { get; }
    public int[] Slots { get; }

    // 놓인 빵이 바뀔 때마다 올라간다(진열 그림·카드 갱신).
    public readonly ReactiveProperty<int> Version = new ReactiveProperty<int>(0);

    public int Count => Slots.Count(s => s != 0);
    public bool HasSpace => Array.IndexOf(Slots, 0) >= 0;
    public int CountOf(int breadTid) => Slots.Count(s => s == breadTid);

    public StandData(int placementId)
    {
        PlacementId = placementId;
        Slots = new int[Balance.StandSlots];
    }

    public void Dispose() => Version.Dispose();
}

// 빵 진열대. 자리가 나면 창고의 빵으로 저절로 채운다. 손님이 고른 빵은 진열대에서 빠지고 키오스크에서 결제한다.
public class StandModel : IModelBase
{
    private readonly Dictionary<int, StandData> mStands = new Dictionary<int, StandData>();
    public IReadOnlyCollection<StandData> Stands => mStands.Values;

    public void Init() { }

    public StandData Get(int placementId) => mStands.TryGetValue(placementId, out var stand) ? stand : null;

    // 진열대 가구가 놓이거나 세이브에서 복원될 때(Intaraction_DessertStand).
    public StandData Attach(int placementId)
    {
        if (!mStands.TryGetValue(placementId, out var stand))
            mStands[placementId] = stand = new StandData(placementId);
        return stand;
    }

    // 진열대를 치울 때 놓여 있던 빵은 창고로 돌아간다.
    public void Detach(int placementId)
    {
        if (!mStands.TryGetValue(placementId, out var stand))
            return;

        foreach (int bread in stand.Slots)
        {
            if (bread != 0)
                GameInstance.Model.Storage.Return(bread, 1);
        }
        mStands.Remove(placementId);
        stand.Dispose();
    }

    public int GetFloorCount(int floor) => GetOnFloor(floor).Sum(s => s.Count);
    public int GetFloorCount(int floor, int breadTid) => GetOnFloor(floor).Sum(s => s.CountOf(breadTid));

    public IEnumerable<StandData> GetOnFloor(int floor) =>
        mStands.Values.Where(s => GameInstance.Model.Placement.GetFloorOf(s.PlacementId) == floor);

    // 진열대에 놓인 것 가운데 이 빵과 여기에 추가 재료를 넣은 빵의 종류.
    public List<int> GetDisplayedKinds(int baseTid) => mStands.Values.SelectMany(s => s.Slots)
        .Where(tid => tid != 0 && GameInstance.Model.Bread.GetBaseTid(tid) == baseTid).Distinct().ToList();

    // 손님이 빵 하나를 집는다.
    public bool TryTake(int placementId, int breadTid)
    {
        var stand = Get(placementId);
        if (stand == null || breadTid == 0)
            return false;

        int index = Array.IndexOf(stand.Slots, breadTid);
        if (index < 0)
            return false;

        stand.Slots[index] = 0;
        stand.Version.Value++;
        return true;
    }

    // 결제하지 못한 빵을 돌려놓는다. 자리가 없으면 창고로 간다.
    public void Return(int placementId, int breadTid)
    {
        var stand = Get(placementId);
        int index = stand != null ? Array.IndexOf(stand.Slots, 0) : -1;
        if (index < 0)
        {
            GameInstance.Model.Storage.Return(breadTid, 1);
            return;
        }

        stand.Slots[index] = breadTid;
        stand.Version.Value++;
    }

    // 빈 칸을 창고의 빵으로 채운다. 그 층에 가장 적게 놓인 종류부터 골라 여러 종류가 고르게 놓이게 한다.
    public void Fill()
    {
        // 매 프레임 불리므로 넣을 빵이 없으면 목록을 만들지 않고 끝낸다.
        var storage = GameInstance.Model.Storage;
        if (!storage.HasAny(eStorageKind.Bread))
            return;

        List<int> breads = null;

        foreach (var stand in mStands.Values)
        {
            if (!stand.HasSpace)
                continue;

            breads ??= storage.GetByKind(eStorageKind.Bread).Where(i => i.Count.Value > 0).Select(i => i.Tid).ToList();
            if (breads.Count == 0)
                return;

            int floor = GameInstance.Model.Placement.GetFloorOf(stand.PlacementId);
            bool isChanged = false;
            for (int i = 0; i < stand.Slots.Length; i++)
            {
                if (stand.Slots[i] != 0)
                    continue;

                int pick = 0, least = int.MaxValue;
                foreach (int tid in breads)
                {
                    if (storage.GetCount(tid) <= 0)
                        continue;
                    int count = GetFloorCount(floor, tid);
                    if (count < least)
                    {
                        least = count;
                        pick = tid;
                    }
                }
                if (pick == 0)
                    break;

                storage.TryConsume(pick, 1);
                stand.Slots[i] = pick;
                isChanged = true;
            }

            if (isChanged)
                stand.Version.Value++;
        }
    }

    #region 저장

    public void WriteSave(SaveData data)
    {
        foreach (var stand in mStands.Values)
            data.Stands.Add(new StandSaveEntry { PlacementId = stand.PlacementId, BreadTids = stand.Slots.Where(s => s != 0).ToList() });
    }

    // 배치 기록이 먼저 복원돼 있어야 한다. 치워진 진열대의 빵은 창고로 돌린다.
    public void ReadSave(SaveData data)
    {
        var placedIds = new HashSet<int>(GameInstance.Model.Placement.GetAllPlacements().Select(p => p.Key));
        foreach (var entry in data.Stands)
        {
            var stand = placedIds.Contains(entry.PlacementId) ? Attach(entry.PlacementId) : null;
            int index = 0;
            foreach (int tid in entry.BreadTids)
            {
                if (GameInstance.Model.Bread.GetRow(tid) == null)
                    continue;
                if (stand != null && index < stand.Slots.Length)
                    stand.Slots[index++] = tid;
                else
                    GameInstance.Model.Storage.Return(tid, 1);
            }
        }
    }

    #endregion

    public void Dispose()
    {
        foreach (var stand in mStands.Values)
            stand.Dispose();
        mStands.Clear();
    }
}
