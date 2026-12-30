using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using UniRx;
using UnityEngine;

// 창고 탭과 같은 순서(원재료 / 가공품 / 빵).
public enum eStorageKind
{
    Raw,
    Processed,
    Bread,
}

// 창고 한 칸. 재료(Ingredient.csv)와 빵(MenuItem.csv + Dessert.csv)이 같은 표를 쓴다.
public class StorageItemData
{
    public int Tid { get; private set; }
    public eStorageKind Kind { get; private set; }
    public IngredientRow Ingredient { get; private set; }
    public MenuItemRow Bread { get; private set; }

    public IReadOnlyReactiveProperty<int> Count => mCount;
    private readonly ReactiveProperty<int> mCount = new ReactiveProperty<int>(0);

    // 무한 재료(물·얼음)는 줄지 않고 창고에도 보이지 않는다.
    public bool IsInfinite => Ingredient != null && Ingredient.IsInfinite;
    public bool IsFull => !IsInfinite && mCount.Value >= Balance.StorageMax;
    public string Name => Ingredient != null ? Ingredient.Name
        : Bread != null ? BreadModel.GetName(Bread.Tid, GameInstance.Model.Bread.GetExtras(Tid)) : Tid.ToString();
    public Sprite Icon => Ingredient != null ? ExtensionUI.GetAtlasSprite(Ingredient.Atlas, Ingredient.Icon)
        : Bread != null ? ExtensionUI.GetAtlasSprite(Bread.Atlas, Bread.Icon) : null;

    public static StorageItemData Create(IngredientRow row) => new StorageItemData
    {
        Tid = row.Tid,
        Ingredient = row,
        Kind = row.Kind == eIngredientKind.Processed ? eStorageKind.Processed : eStorageKind.Raw,
    };

    // baseTid: 이름과 그림을 가져올 표의 빵. 추가 재료를 넣은 빵은 tid와 다르다.
    public static StorageItemData CreateBread(int tid, int baseTid) => new StorageItemData
    {
        Tid = tid,
        Bread = GameInstance.Table.Get<MenuItemRow>(baseTid),
        Kind = eStorageKind.Bread,
    };

    // 돌려받은 물건은 최대 수를 넘을 수 있어(StorageModel.Return) 위쪽은 막지 않는다.
    public void Set(int count) => mCount.Value = Mathf.Max(0, count);

    public void Dispose() => mCount.Dispose();
}

// 창고. 원재료·가공품·빵 모두 한 칸에 최대 Balance.StorageMax(999)개이고, 새로 들어오는 것은 그만큼만 들어간다.
public class StorageModel : IModelBase
{
    private readonly Dictionary<int, StorageItemData> mItems = new Dictionary<int, StorageItemData>();

    // 새로 들어온 재료(알림 패널의 "들어왔어요" 줄, 화면의 +n 표시용). 값 = (Tid, 들어간 수).
    public IObservable<(int tid, int count)> StockedIn => mStockedIn;
    private readonly Subject<(int tid, int count)> mStockedIn = new Subject<(int tid, int count)>();

    public void Init()
    {
        mItems.Clear();

        var ingredients = GameInstance.Table.GetTable<IngredientRow>();
        if (ingredients != null)
        {
            foreach (var row in ingredients.All.Values)
                mItems[row.Tid] = StorageItemData.Create(row);
        }

        var breads = GameInstance.Table.GetTable<DessertRow>();
        if (breads != null)
        {
            foreach (var row in breads.All.Values)
                AddBread(row.Tid, row.Tid);
        }
    }

    // 추가 재료를 넣은 빵이 처음 생길 때 창고 칸을 만든다(BreadModel).
    public void AddBread(int tid, int baseTid)
    {
        if (!mItems.ContainsKey(tid))
            mItems[tid] = StorageItemData.CreateBread(tid, baseTid);
    }

    public StorageItemData Get(int tid) => mItems.TryGetValue(tid, out var item) ? item : null;

    public int GetCount(int tid) => Get(tid)?.Count.Value ?? 0;

    public bool IsFull(int tid) => Get(tid)?.IsFull ?? false;

    public string GetName(int tid) => Get(tid)?.Name ?? tid.ToString();

    public Sprite GetIcon(int tid) => Get(tid)?.Icon;

    public IEnumerable<StorageItemData> GetAll() => mItems.Values;

    // 창고 탭에 보이는 칸(무한 재료 제외). 빵은 Dessert.csv SortOrder, 재료는 Tid 순.
    // 추가 재료를 넣은 빵은 원래 빵 바로 뒤에 오고, 가지고 있을 때만 보인다.
    public List<StorageItemData> GetByKind(eStorageKind kind)
    {
        var bread = GameInstance.Model.Bread;
        var list = mItems.Values.Where(i => i.Kind == kind && !i.IsInfinite && (i.Count.Value > 0 || !bread.IsMix(i.Tid)));
        return kind == eStorageKind.Bread
            ? list.OrderBy(i => bread.GetRow(i.Tid)?.SortOrder ?? 0).ThenBy(i => i.Tid).ToList()
            : list.OrderBy(i => i.Tid).ToList();
    }

    // 그 종류가 하나라도 있는지. 진열대가 매 프레임 묻는다.
    public bool HasAny(eStorageKind kind)
    {
        foreach (var item in mItems.Values)
        {
            if (item.Kind == kind && item.Count.Value > 0)
                return true;
        }
        return false;
    }

    // 가지고 있거나 지금 구할 길이 열려 있는 재료인지(책장의 찾은 재료, 배달 주문에 나올 추가 재료).
    public bool IsIngredientFound(int tid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(tid);
        if (row == null || GetCount(tid) > 0)
            return row != null;
        switch (row.Place)
        {
            case eIngredientPlace.Farm:
            case eIngredientPlace.Ranch: return GameInstance.Model.Farm.IsSeedUnlocked(tid);
            case eIngredientPlace.Kitchen: return GameInstance.Model.Kitchen.GetMaker(tid)?.IsUnlocked.Value ?? false;
            default: return row.UnlockStage <= GameInstance.Model.Cafe.Stage.Value;
        }
    }

    public bool HasEnough(int tid, int amount)
    {
        var item = Get(tid);
        return item != null && (item.IsInfinite || item.Count.Value >= amount);
    }

    // 넣은 수를 돌려준다(998개에 2개를 넣으면 1). notify = 들어왔다는 알림을 낼지(구매처럼 화면에 이미 보이면 false).
    public int Add(int tid, int amount, bool notify = true)
    {
        var item = Get(tid);
        if (item == null || item.IsInfinite || amount <= 0)
            return 0;

        int added = Mathf.Clamp(Balance.StorageMax - item.Count.Value, 0, amount);
        if (added == 0)
            return 0;

        item.Set(item.Count.Value + added);
        if (notify)
            mStockedIn.OnNext((tid, added));
        return added;
    }

    // 이미 가지고 있던 것을 되돌려 놓는다(치운 진열대의 빵, 굽던 오븐의 가공품 …). 잃어버리지 않게 최대 수를 넘어도 모두 넣는다.
    public void Return(int tid, int amount)
    {
        var item = Get(tid);
        if (item != null && !item.IsInfinite && amount > 0)
            item.Set(item.Count.Value + amount);
    }

    // 찍찍이에게서 한 번에 사는 수. 창고에 들어갈 수 있는 만큼만 산다.
    public int GetBuyCount(int tid) => Mathf.Clamp(Balance.StorageMax - GetCount(tid), 0, Balance.BuyBundle);

    // 재료 한 묶음을 산다. 산 수를 돌려준다(골드가 모자라거나 창고가 가득 차면 0).
    public int Buy(int tid)
    {
        var row = Get(tid)?.Ingredient;
        int count = GetBuyCount(tid);
        if (row == null || row.IsInfinite || count == 0 || !GameInstance.Model.Item.TrySpendGold(row.Price * count))
            return 0;

        Add(tid, count, false);
        GameInstance.Save.RequestSave();
        return count;
    }

    public bool TryConsume(int tid, int amount)
    {
        if (!HasEnough(tid, amount))
            return false;

        var item = Get(tid);
        if (!item.IsInfinite)
            item.Set(item.Count.Value - amount);
        return true;
    }

    // 여러 재료를 한 번에 쓴다. 하나라도 모자라면 아무것도 쓰지 않는다.
    public bool TryConsume(IReadOnlyDictionary<int, int> counts)
    {
        foreach (var pair in counts)
        {
            if (!HasEnough(pair.Key, pair.Value))
                return false;
        }

        foreach (var pair in counts)
            TryConsume(pair.Key, pair.Value);
        return true;
    }

    // 세이브 복원·치트용.
    public void Set(int tid, int count) => Get(tid)?.Set(count);

    public void Dispose()
    {
        foreach (var item in mItems.Values)
            item.Dispose();
        mItems.Clear();
        mStockedIn.Dispose();
    }
}
