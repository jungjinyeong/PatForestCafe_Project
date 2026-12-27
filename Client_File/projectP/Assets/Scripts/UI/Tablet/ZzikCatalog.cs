using System.Collections.Generic;
using System.Linq;
using CTable;

// 찍찍이의 가게: 재료 묶음, 빵 레시피, 연구권, 밭·목장 칸과 씨앗·동물.
public class ZzikCatalog : IShopCatalog
{
    // 밭 시설 탭에서 칸을 늘리는 상품의 번호. 씨앗은 재료 Tid를 그대로 쓴다.
    private const int FARM_SLOT_ID = -1;
    private const int RANCH_SLOT_ID = -2;

    private static CommonModelManager Model => GameInstance.Model;

    public int TabCount => 4;
    public string GetTabName(int tab) => Localize.Get("Shop_Tab" + (eZzikTab)tab);
    public int GetCategoryCount(int tab) => 0;
    public string GetCategoryName(int tab, int category) => string.Empty;

    public List<int> GetIds(int tab, int category)
    {
        switch ((eZzikTab)tab)
        {
            case eZzikTab.Ingredient:
                return GameInstance.Table.GetTable<IngredientRow>().All.Values
                    .Where(r => r.Kind == eIngredientKind.Raw && !r.IsInfinite && r.Price > 0)
                    .OrderBy(r => r.Place).ThenBy(r => r.Tid).Select(r => r.Tid).ToList();

            // 아직 배우지 않은 빵을 앞에 둔다.
            case eZzikTab.Recipe:
                return GameInstance.Table.GetTable<DessertRow>().All.Values
                    .OrderBy(r => Model.RecipeBook.IsDiscovered(r.Tid) ? 1 : 0).ThenBy(r => r.UnlockStage).ThenBy(r => r.SortOrder).Select(r => r.Tid).ToList();

            case eZzikTab.Ticket:
                return new List<int> { ItemModel.TICKET_TID };

            default:
                var ids = new List<int> { FARM_SLOT_ID, RANCH_SLOT_ID };
                ids.AddRange(FarmModel.GetSeedRows(eIngredientPlace.Farm).Concat(FarmModel.GetSeedRows(eIngredientPlace.Ranch))
                    .Where(r => !r.IsDefaultSeed).OrderBy(r => r.UnlockStage).Select(r => r.Tid));
                return ids;
        }
    }

    public ShopGoods Create(int tab, int id)
    {
        switch ((eZzikTab)tab)
        {
            case eZzikTab.Ingredient: return CreateIngredient(id);
            case eZzikTab.Recipe: return CreateRecipe(id);
            case eZzikTab.Ticket: return CreateTicket();
            default:
                return id == FARM_SLOT_ID ? CreateSlot(eIngredientPlace.Farm) : id == RANCH_SLOT_ID ? CreateSlot(eIngredientPlace.Ranch) : CreateSeed(id);
        }
    }

    private static ShopGoods CreateIngredient(int tid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(tid);
        int count = Model.Storage.GetBuyCount(tid);
        long price = row.Price * (count > 0 ? count : Balance.BuyBundle);
        return new ShopGoods
        {
            Icon = Model.Storage.GetIcon(tid),
            Name = row.Name,
            Price = price,
            StateLabel = Localize.Get("Side_Storage"),
            StateValue = Localize.Format("Common_CountOf", Model.Storage.GetCount(tid), Balance.StorageMax),
            Comment = Localize.Get(row.Place == eIngredientPlace.Shop ? "Shop_SayOnlyHere" : "Shop_SayIngredient"),
            ButtonText = Localize.Format("Shop_BtnBuyCount", count > 0 ? count : Balance.BuyBundle),
            LockReason = count == 0 ? Localize.Format("Card_StorageFull", row.Name) : GetGoldReason(price),
            OnBuy = () => ShowBought(row.Name, Model.Storage.Buy(tid)),
        };
    }

    private static ShopGoods CreateRecipe(int tid)
    {
        var row = GameInstance.Table.Get<DessertRow>(tid);
        bool isKnown = Model.RecipeBook.IsDiscovered(tid);
        string name = Model.Storage.GetName(tid);
        return new ShopGoods
        {
            Icon = Model.Storage.GetIcon(tid),
            Name = name,
            IsShadow = !isKnown,
            Price = isKnown ? 0 : row.RecipePrice,
            StateLabel = Localize.Get("Shop_RecipeNeed"),
            StateValue = Model.Storage.GetName(row.ProcessedTid),
            Comment = Localize.Get(isKnown ? "Shop_SayKnown" : "Shop_SayRecipe"),
            ButtonText = Localize.Get(isKnown ? "Shop_Known" : "Shop_BtnBuy"),
            LockReason = isKnown ? Localize.Get("Shop_SayKnown") : FurnitureCard.GetLockReason(row.UnlockStage, row.RecipePrice),
            ConfirmMessage = Localize.Format("Shop_ConfirmRecipe", name, TextFormat.Gold(row.RecipePrice)),
            OnBuy = () =>
            {
                if (Model.RecipeBook.TryBuyBread(row))
                    Model.Alert.ShowToast(Localize.Format("Shop_RecipeDone", name));
            },
        };
    }

    private static ShopGoods CreateTicket()
    {
        var row = GameInstance.Table.Get<ItemRow>(ItemModel.TICKET_TID);
        return new ShopGoods
        {
            Icon = GameIcons.Get("icon_ticket"),
            Name = row.ItemName,
            Price = row.Price,
            StateLabel = Localize.Get("Shop_HaveTicket"),
            StateValue = Localize.Format("Common_Sheet", Model.Item.Ticket),
            Comment = Localize.Get("Shop_SayTicket"),
            ButtonText = Localize.Get("Shop_BtnBuyTicket"),
            LockReason = GetGoldReason(row.Price),
            OnBuy = () => ShowBought(row.ItemName, Model.Item.TryBuyTicket() ? 1 : 0),
        };
    }

    private static ShopGoods CreateSlot(eIngredientPlace place)
    {
        int next = Model.Farm.GetNextSlotIndex(place);
        long cost = next > 0 ? FarmModel.GetSlotCost(place, next) : 0;
        string placeName = FarmModel.GetPlaceName(place);
        return new ShopGoods
        {
            Icon = GameIcons.Get(place == eIngredientPlace.Ranch ? "icon_ranch_slot" : "icon_farm_slot"),
            Name = next > 0 ? Localize.Format("Shop_SlotName", placeName, next) : Localize.Format("Shop_SlotNameAll", placeName),
            Price = cost,
            StateLabel = Localize.Get("Shop_Now"),
            StateValue = Localize.Format("Shop_SlotCount", Model.Farm.GetUnlockedCount(place), FarmModel.SLOT_COUNT),
            Comment = Localize.Get(place == eIngredientPlace.Ranch ? "Shop_SayRanchSlot" : "Shop_SayFarmSlot"),
            ButtonText = Localize.Get(next > 0 ? "Shop_BtnExtend" : "Shop_Complete"),
            LockReason = next > 0 ? FurnitureCard.GetLockReason(FarmModel.GetSlotStage(place, next), cost) : Localize.Get("Shop_SlotDone"),
            ConfirmMessage = Localize.Format("Shop_ConfirmGold", TextFormat.Gold(cost)),
            OnBuy = () =>
            {
                if (Model.Farm.TryBuySlot(place))
                    Model.Alert.ShowToast(Localize.Format("Shop_SlotOpened", placeName, next));
            },
        };
    }

    private static ShopGoods CreateSeed(int tid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(tid);
        bool isOwned = Model.Farm.IsSeedUnlocked(tid);
        bool isAnimal = row.Place == eIngredientPlace.Ranch;
        return new ShopGoods
        {
            Icon = Model.Storage.GetIcon(tid),
            Name = Localize.Format(isAnimal ? "Shop_AnimalName" : "Shop_SeedName", row.GrowerName),
            Price = isOwned ? 0 : row.SeedPrice,
            StateLabel = Localize.Get("Shop_SeedPlace"),
            StateValue = FarmModel.GetPlaceName(row.Place),
            Comment = Localize.Get(isOwned ? "Shop_SaySeedOwned" : isAnimal ? "Shop_SayAnimal" : "Shop_SaySeed"),
            ButtonText = Localize.Get(isOwned ? "Shop_Owned" : "Shop_BtnBuy"),
            LockReason = isOwned ? Localize.Get("Shop_SaySeedOwned") : FurnitureCard.GetLockReason(row.UnlockStage, row.SeedPrice),
            ConfirmMessage = Localize.Format("Shop_ConfirmGold", TextFormat.Gold(row.SeedPrice)),
            OnBuy = () =>
            {
                if (Model.Farm.TryBuySeed(tid))
                    Model.Alert.ShowToast(Localize.Format("Shop_SeedDone", row.GrowerName));
            },
        };
    }

    // 골드가 모자라면 그 금액, 아니면 null.
    private static string GetGoldReason(long price) => FurnitureCard.GetLockReason(Model.Cafe.Stage.Value, price);

    private static void ShowBought(string name, int count)
    {
        if (count > 0)
            Model.Alert.ShowToast(Localize.Format("Shop_Bought", name, count));
    }
}
