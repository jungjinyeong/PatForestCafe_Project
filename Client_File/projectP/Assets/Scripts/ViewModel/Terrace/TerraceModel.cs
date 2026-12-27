using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 놓인 자판기·포장마차 한 대의 재고와 오늘 판매.
public class TerraceShopData
{
    public int PlacementId { get; }
    public readonly ReactiveProperty<int> Stock = new ReactiveProperty<int>(0);
    public int TodaySold;
    public int TodayGold;

    public TerraceShopData(int placementId)
    {
        PlacementId = placementId;
        Stock.Value = Balance.VendingStock;
    }

    public void Dispose() => Stock.Dispose();
}

// 테라스 전용 판매(자판기·포장마차). 재고가 있으면 손님이 사 가고, 재고는 유저가 카드에서 채운다.
public class TerraceModel : IModelBase
{
    private readonly Dictionary<int, TerraceShopData> mShops = new Dictionary<int, TerraceShopData>();
    public IReadOnlyCollection<TerraceShopData> Shops => mShops.Values;
    // 유저가 재고를 채운 자판기·포장마차의 배치 id.
    public IObservable<int> Refilled => mRefilled;
    private readonly Subject<int> mRefilled = new Subject<int>();

    public void Init() { }

    public static bool IsShop(eFurnitureType type) => type == eFurnitureType.VendingMachine || type == eFurnitureType.FoodStall;

    public static int GetPrice(eFurnitureType type) => type == eFurnitureType.FoodStall ? Balance.StallPrice : Balance.VendingPrice;

    public TerraceShopData Get(int placementId) => mShops.TryGetValue(placementId, out var shop) ? shop : null;

    public TerraceShopData Attach(int placementId)
    {
        if (!mShops.TryGetValue(placementId, out var shop))
            mShops[placementId] = shop = new TerraceShopData(placementId);
        return shop;
    }

    public void Detach(int placementId)
    {
        if (mShops.TryGetValue(placementId, out var shop))
        {
            mShops.Remove(placementId);
            shop.Dispose();
        }
    }

    public bool HasStock(int placementId) => (Get(placementId)?.Stock.Value ?? 0) > 0;

    // 손님이 하나 산다. 받은 골드를 돌려준다(재고가 없으면 0).
    public int Sell(int placementId, eFurnitureType type)
    {
        var shop = Get(placementId);
        if (shop == null || shop.Stock.Value <= 0)
            return 0;

        int gold = GetPrice(type);
        shop.Stock.Value--;
        shop.TodaySold++;
        shop.TodayGold += gold;
        GameInstance.Model.Business.RecordTerraceSale(gold);
        return gold;
    }

    // 재고 채우기. 비용은 아직 정해지지 않아 받지 않는다.
    public bool Refill(int placementId)
    {
        var shop = Get(placementId);
        if (shop == null || shop.Stock.Value >= Balance.VendingStock)
            return false;

        shop.Stock.Value = Balance.VendingStock;
        mRefilled.OnNext(placementId);
        GameInstance.Save.RequestSave();
        return true;
    }

    public void ResetToday()
    {
        foreach (var shop in mShops.Values)
        {
            shop.TodaySold = 0;
            shop.TodayGold = 0;
        }
    }

    public void WriteSave(SaveData data)
    {
        foreach (var shop in mShops.Values)
            data.TerraceShops.Add(new TerraceShopSaveEntry { PlacementId = shop.PlacementId, Stock = shop.Stock.Value, TodaySold = shop.TodaySold, TodayGold = shop.TodayGold });
    }

    public void ReadSave(SaveData data)
    {
        var placedIds = new HashSet<int>(GameInstance.Model.Placement.GetAllPlacements().Select(p => p.Key));
        foreach (var entry in data.TerraceShops)
        {
            if (!placedIds.Contains(entry.PlacementId))
                continue;
            var shop = Attach(entry.PlacementId);
            shop.Stock.Value = UnityEngine.Mathf.Clamp(entry.Stock, 0, Balance.VendingStock);
            shop.TodaySold = entry.TodaySold;
            shop.TodayGold = entry.TodayGold;
        }
    }

    public void Dispose()
    {
        foreach (var shop in mShops.Values)
            shop.Dispose();
        mShops.Clear();
        mRefilled.Dispose();
    }
}
