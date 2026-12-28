using System.Collections.Generic;
using System.Linq;
using CTable;

// 똘이의 가게: 가구, 시설 업그레이드(지금은 오븐 수만), 층 해금.
public class TtolCatalog : IShopCatalog
{
    private const int OVEN_ID = 1;

    // 가구 탭의 분류 버튼 순서.
    private static readonly eFurnitureCategory[] CATEGORIES =
        { eFurnitureCategory.All, eFurnitureCategory.Display, eFurnitureCategory.Table, eFurnitureCategory.Light, eFurnitureCategory.Deco, eFurnitureCategory.FloorWall };

    private const int MAX_BUY_COUNT = 99;

    private static CommonModelManager Model => GameInstance.Model;

    public int TabCount => 3;
    public string GetTabName(int tab) => Localize.Get("Shop_Tab" + (eTtolTab)tab);
    public int GetCategoryCount(int tab) => (eTtolTab)tab == eTtolTab.Furniture ? CATEGORIES.Length : 0;
    public string GetCategoryName(int tab, int category) => Localize.Get("Shop_Category" + CATEGORIES[category]);

    // 가구는 Tid, 소품(SubFurniture.csv)은 -Tid로 구분한다.
    public List<int> GetIds(int tab, int category)
    {
        switch ((eTtolTab)tab)
        {
            case eTtolTab.Furniture:
                // 전체 탭도 분류 버튼과 같은 순서로 늘어놓는다(바닥·벽지가 맨 뒤).
                return Model.Placement.BuildFurnitureShopData(CATEGORIES[category])
                    .Where(f => PlacementModel.IsSoldInShop(f.Tid, f.IsSub))
                    .OrderBy(f => System.Array.IndexOf(CATEGORIES, f.Category))
                    .Select(f => f.IsSub ? -f.Tid : f.Tid).ToList();
            case eTtolTab.Facility:
                return new List<int> { OVEN_ID };
            default:
                // 먼저 열 수 있는 층부터.
                return Model.Floor.Floors.Where(f => f.UnlockOrder > 0 && Model.Floor.IsCafeFloor(f.Tid))
                    .OrderByDescending(f => f.IsReleased).ThenBy(f => f.UnlockStage).ThenBy(f => f.UnlockCost).Select(f => f.Tid).ToList();
        }
    }

    public ShopGoods Create(int tab, int id)
    {
        switch ((eTtolTab)tab)
        {
            case eTtolTab.Furniture: return CreateFurniture(System.Math.Abs(id), id < 0);
            case eTtolTab.Facility: return CreateOven();
            default: return CreateFloor(id);
        }
    }

    private static ShopGoods CreateFurniture(int tid, bool isSub)
    {
        var placement = Model.Placement;
        var data = placement.GetFurnitureData(tid, isSub);
        bool isFloorWall = data.Category == eFurnitureCategory.FloorWall;
        bool isOwned = isFloorWall && data.IsUnlimitedUnlocked;
        long price = isOwned ? 0 : data.Price;
        string goldReason = FurnitureCard.GetLockReason(Model.Cafe.Stage.Value, price);
        return new ShopGoods
        {
            Icon = placement.GetFurnitureIcon(tid, isSub, 0),
            Name = data.Name,
            Price = price,
            StateLabel = Localize.Get("Placement_Size"),
            StateValue = Localize.Format("Placement_SizeCells", data.Width, data.Height),
            Comment = string.IsNullOrEmpty(data.Desc) ? Localize.Get(isFloorWall ? "Shop_SayFloorWall" : "Shop_SayFurniture") : data.Desc,
            ButtonText = Localize.Get(isOwned ? "Shop_BtnApply" : "Shop_BtnBuy"),
            LockReason = isFloorWall ? PlacementModel.GetPlaceLockReason(tid, isSub) ?? goldReason : goldReason,
            ConfirmMessage = isFloorWall && !isOwned ? Localize.Format("Shop_ConfirmFloorWall", TextFormat.Gold(price)) : null,
            OnBuy = () => BuyFloorWall(tid),
            CountBuy = isFloorWall ? null : new ShopCountBuy
            {
                MaxCount = (int)System.Math.Max(1, System.Math.Min(MAX_BUY_COUNT, Model.Item.Gold / System.Math.Max(1, price))),
                OnBuy = count => BuyFurniture(tid, isSub, count),
                OnPlace = count => PlaceFurniture(tid, isSub, count),
                PlaceLockReason = PlacementModel.GetPlaceLockReason(tid, isSub),
            },
        };
    }

    // 바닥·벽지는 보고 있는 층에 바로 깐다.
    private static void BuyFloorWall(int tid)
    {
        if (Model.Placement.TryBuyAndApplyToFloor(tid))
            Model.Alert.ShowToast(Localize.Get("Shop_FloorWallDone"));
    }

    private static void BuyFurniture(int tid, bool isSub, int count)
    {
        if (Model.Placement.TryBuyToStorage(tid, isSub, 0, count))
            Model.Alert.ShowToast(Localize.Format("Shop_FurnitureBought", count));
    }

    // 팝업을 닫고 들어 올린다. 골드는 자리를 정하는 순간 하나씩 쓴다.
    private static void PlaceFurniture(int tid, bool isSub, int count)
    {
        GameInstance.UI.Close(eUIType.PopupTablet);
        Model.Placement.SetEditMode(true);
        Model.Placement.TryBeginPurchase(tid, isSub, 0, count);
    }

    private static ShopGoods CreateOven()
    {
        int stage = Model.Oven.GetNextOvenStage();
        int limit = CafeModel.GetStages().Max(s => s.OvenMax);
        long cost = Model.Oven.GetNextOvenCost();
        bool isDone = Model.Oven.OvenMax.Value >= limit;
        return new ShopGoods
        {
            Icon = GameIcons.Get("icon_oven"),
            Name = Localize.Format("Shop_OvenName", System.Math.Min(limit, Model.Oven.OvenMax.Value + 1)),
            Price = isDone ? 0 : cost,
            StateLabel = Localize.Get("Shop_Now"),
            StateValue = Localize.Format("Shop_OvenCount", Model.Oven.Ovens.Count, Model.Oven.OvenMax.Value),
            Comment = Localize.Get("Shop_SayOven"),
            ButtonText = Localize.Get(isDone ? "Shop_Complete" : "Shop_BtnUnlock"),
            LockReason = isDone ? Localize.Get("Shop_OvenAll") : FurnitureCard.GetLockReason(stage, cost),
            ConfirmMessage = Localize.Format("Shop_ConfirmGold", TextFormat.Gold(cost)),
            OnBuy = () =>
            {
                if (Model.Oven.TryBuyOven())
                    Model.Alert.ShowToast(Localize.Get("Shop_OvenDone"));
            },
        };
    }

    private static ShopGoods CreateFloor(int floor)
    {
        var row = Model.Floor.GetFloor(floor);
        bool isOpen = Model.Floor.IsUnlocked(floor);
        string lockReason = Model.Floor.GetLockReason(floor);
        return new ShopGoods
        {
            IconText = row.Name,
            Name = row.Desc,
            Price = isOpen || !row.IsReleased ? 0 : row.UnlockCost,
            StateLabel = Localize.Get("Shop_NeedStage"),
            StateValue = row.IsReleased || isOpen ? Localize.Format("Topbar_Stage", row.UnlockStage) : Localize.Get("Floor_LockLater"),
            Comment = Localize.Get(row.FloorType == eFloorType.Terrace ? "Shop_SayTerrace" : "Shop_SayBasement"),
            ButtonText = Localize.Get(isOpen ? "Shop_FloorOpened" : "Shop_BtnUnlock"),
            LockReason = isOpen ? Localize.Get("Shop_FloorOpened") : !string.IsNullOrEmpty(lockReason) ? lockReason : FurnitureCard.GetLockReason(row.UnlockStage, row.UnlockCost),
            ConfirmMessage = Localize.Format("Shop_ConfirmGold", TextFormat.Gold(row.UnlockCost)),
            OnBuy = () =>
            {
                if (!Model.Floor.TryUnlock(floor))
                    return;
                Model.Alert.ShowToast(Localize.Format("Shop_FloorDone", row.Name));
                LobbyNavigator.GoFloor(floor);
            },
        };
    }
}
