using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;

// 배운 레시피(음료·빵)와 연구 기록(해 본 조합, 음료마다 찾은 힌트).
public class RecipeBookModel : IModelBase
{
    private readonly HashSet<int> mDiscoveredTids = new();
    // 실패했던 조합(DrinkModel.BuildSignature). 다시 담으면 "전에 해 봤어요"라고 알려 준다.
    private readonly HashSet<string> mFailedCombos = new();
    // 연구가 빗나갔을 때 받은 힌트("이 재료는 맞아요"). 음료 Tid → 맞는 재료 Tid 목록.
    private readonly Dictionary<int, List<int>> mHints = new();
    // 새로 배운 뒤 책장에서 아직 보지 않은 레시피. 책등과 칸에 빨간 점으로 보인다.
    private readonly HashSet<int> mNewTids = new();

    // 레시피를 새로 배웠을 때. 값 = Tid.
    public IObservable<int> Discovered => mDiscovered;
    private readonly Subject<int> mDiscovered = new();

    public IReadOnlyDictionary<int, List<int>> Hints => mHints;

    public void Init()
    {
        foreach (var row in GameInstance.Table.GetTable<CTable.DrinkRow>()?.All.Values.Where(r => r.IsDefaultKnown) ?? Enumerable.Empty<CTable.DrinkRow>())
            mDiscoveredTids.Add(row.Tid);
        foreach (var row in GameInstance.Table.GetTable<CTable.DessertRow>()?.All.Values.Where(r => r.IsDefaultKnown) ?? Enumerable.Empty<CTable.DessertRow>())
            mDiscoveredTids.Add(row.Tid);
    }

    public bool Discover(int tid)
    {
        if (!mDiscoveredTids.Add(tid))
            return false;

        mHints.Remove(tid);
        mNewTids.Add(tid);
        mDiscovered.OnNext(tid);
        return true;
    }

    public bool IsDiscovered(int tid) => mDiscoveredTids.Contains(tid);

    // 찍찍이에게서 빵 레시피를 산다. 배우는 즉시 오븐에서 고를 수 있다.
    public bool TryBuyBread(CTable.DessertRow row)
    {
        if (row == null || IsDiscovered(row.Tid) || row.UnlockStage > GameInstance.Model.Cafe.Stage.Value || !GameInstance.Model.Item.TrySpendGold(row.RecipePrice))
            return false;

        Discover(row.Tid);
        GameInstance.Save.RequestSave();
        return true;
    }

    public IReadOnlyCollection<int> GetDiscoveredTids() => mDiscoveredTids;

    public bool HasNew => mNewTids.Count > 0;
    public bool IsNew(int tid) => mNewTids.Contains(tid);
    public void MarkSeen(int tid) => mNewTids.Remove(tid);

    // 새 기록은 레시피가 생기는 디저트·음료 책에만 있다.
    public bool HasNewIn(eBookType book)
    {
        switch (book)
        {
            case eBookType.Dessert: return mNewTids.Any(t => GameInstance.Table.Get<CTable.DessertRow>(t) != null);
            case eBookType.Drink: return mNewTids.Any(t => GameInstance.Table.Get<CTable.DrinkRow>(t) != null);
            default: return false;
        }
    }

    public List<int> GetKnownBreads()
    {
        var table = GameInstance.Table.GetTable<CTable.DessertRow>();
        return table == null ? new List<int>() : table.All.Values.Where(r => IsDiscovered(r.Tid)).OrderBy(r => r.SortOrder).Select(r => r.Tid).ToList();
    }

    public bool IsFailedCombo(string signature) => mFailedCombos.Contains(signature);
    public void AddFailedCombo(string signature) => mFailedCombos.Add(signature);

    public bool AddHint(int drinkTid, int ingredientTid)
    {
        if (!mHints.TryGetValue(drinkTid, out var list))
            mHints[drinkTid] = list = new List<int>();
        if (list.Contains(ingredientTid))
            return false;
        list.Add(ingredientTid);
        return true;
    }

    public void WriteSave(SaveData data)
    {
        data.DiscoveredRecipeTids.AddRange(mDiscoveredTids);
        data.NewRecipeTids.AddRange(mNewTids);
        data.FailedCombos.AddRange(mFailedCombos);
        foreach (var pair in mHints)
            data.RecipeHints.Add(new RecipeHintSaveEntry { DrinkTid = pair.Key, IngredientTids = new List<int>(pair.Value) });
    }

    // 표에 없는 레시피는 버리고, 처음부터 아는 레시피는 항상 남긴다.
    public void ReadSave(SaveData data)
    {
        foreach (int tid in data.DiscoveredRecipeTids)
        {
            if (GameInstance.Table.Get<CTable.DrinkRow>(tid) != null || GameInstance.Table.Get<CTable.DessertRow>(tid) != null)
                mDiscoveredTids.Add(tid);
        }
        mNewTids.UnionWith(data.NewRecipeTids.Where(mDiscoveredTids.Contains));
        foreach (string combo in data.FailedCombos)
            mFailedCombos.Add(combo);
        foreach (var entry in data.RecipeHints)
            mHints[entry.DrinkTid] = new List<int>(entry.IngredientTids);
    }

    public void Dispose()
    {
        mDiscoveredTids.Clear();
        mNewTids.Clear();
        mFailedCombos.Clear();
        mHints.Clear();
        mDiscovered.Dispose();
    }
}
