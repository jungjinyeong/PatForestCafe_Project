using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using UnityEngine;

// 책장에 꽂힌 순서의 책.
public enum eBookType
{
    Ingredient,
    Dessert,
    Drink,
    Facility,
    Guest,      // 단골 손님 일기. 아직 빈 책이다.
}

// 책마다 어떤 기록이 있고 무엇이 적히는지. 기록의 번호는 재료·메뉴 Tid이고, 시설은 eFurnitureType 값(조리실 시설은 가구 Tid)이다.
public static class BookCatalog
{
    // 재료 책의 탭 순서.
    public static readonly eStorageKind[] INGREDIENT_TABS = { eStorageKind.Raw, eStorageKind.Processed };

    private static readonly eFurnitureType[] FACILITIES =
    {
        eFurnitureType.Counter, eFurnitureType.Kiosk, eFurnitureType.PickupTable, eFurnitureType.DessertTable, eFurnitureType.Oven,
        eFurnitureType.RecipeLab, eFurnitureType.Mailbox, eFurnitureType.Stairwell, eFurnitureType.Exit,
        eFurnitureType.VendingMachine, eFurnitureType.FoodStall,
    };

    private static CommonModelManager Model => GameInstance.Model;

    public static List<int> GetIds(eBookType book, int tab)
    {
        switch (book)
        {
            case eBookType.Ingredient: return Model.Storage.GetByKind(INGREDIENT_TABS[tab]).Select(i => i.Tid).ToList();
            case eBookType.Dessert: return Model.Storage.GetByKind(eStorageKind.Bread).Select(i => i.Tid).Where(tid => !Model.Bread.IsMix(tid)).ToList();
            case eBookType.Drink: return Model.Drink.GetAll().Select(d => d.Row.Tid).OrderBy(tid => tid).ToList();
            case eBookType.Facility: return FACILITIES.Select(f => (int)f).Concat(Model.Kitchen.Facilities.Select(f => f.Row.FurnitureTid)).ToList();
            default: return new List<int>();
        }
    }

    public static bool IsFound(eBookType book, int id)
    {
        switch (book)
        {
            case eBookType.Ingredient: return IsIngredientFound(id);
            case eBookType.Dessert:
            case eBookType.Drink: return Model.RecipeBook.IsDiscovered(id);
            default:
                var kitchen = Model.Kitchen.GetByFurniture(id);
                return kitchen != null ? kitchen.IsUnlocked.Value : GetPlacedCount(id) > 0;
        }
    }

    public static Sprite GetIcon(eBookType book, int id)
    {
        switch (book)
        {
            case eBookType.Drink: return DrinkPortrait.Get(id);
            case eBookType.Facility: return Model.Placement.GetFurnitureIcon(GetFurnitureTid(id), false);
            default: return Model.Storage.GetIcon(id);
        }
    }

    public static string GetName(eBookType book, int id)
    {
        switch (book)
        {
            case eBookType.Drink: return Model.Drink.GetName(id);
            case eBookType.Facility: return Model.Kitchen.GetByFurniture(id)?.Row.Name ?? PlacementModel.GetFacilityTypeName((eFurnitureType)id);
            default: return Model.Storage.GetName(id);
        }
    }

    public static string GetDesc(eBookType book, int id)
    {
        switch (book)
        {
            case eBookType.Ingredient: return GameInstance.Table.Get<IngredientRow>(id)?.Desc;
            case eBookType.Dessert: return GameInstance.Table.Get<DessertRow>(id)?.Desc;
            case eBookType.Drink: return GameInstance.Table.Get<DrinkRow>(id)?.Desc;
            default:
                return Model.Kitchen.GetByFurniture(id) != null ? GameInstance.Table.Get<FurnitureRow>(id)?.Desc : Localize.Get("Book_Facility" + (eFurnitureType)id);
        }
    }

    // 아직 찾지 못한 기록에 적히는 말. 연구에서 받은 힌트가 있으면 함께 적는다.
    public static string GetUnknownDesc(eBookType book, int id)
    {
        if (book == eBookType.Dessert)
            return Localize.Get("Book_UnknownBread");
        if (book == eBookType.Drink && Model.RecipeBook.Hints.TryGetValue(id, out var hints) && hints.Count > 0)
            return Localize.Format("Book_UnknownHint", string.Join(", ", hints.Select(Model.Storage.GetName)));
        return Localize.Get("Book_Unknown");
    }

    // 오른쪽 쪽 아래에 적히는 줄(이름, 값).
    public static List<(string label, string value)> GetLines(eBookType book, int id)
    {
        var lines = new List<(string label, string value)>();
        switch (book)
        {
            case eBookType.Ingredient:
                lines.Add((Localize.Get("Book_Source"), IngredientUse.GetSourceText(id)));
                lines.Add((Localize.Get("Book_Use"), IngredientUse.GetSummary(id)));
                lines.Add((Localize.Get("Side_Storage"), Localize.Format("Common_Count", Model.Storage.GetCount(id))));
                break;

            case eBookType.Dessert:
                var bread = GameInstance.Table.Get<DessertRow>(id);
                lines.Add((Localize.Get("Book_Material"), Model.Storage.GetName(bread.ProcessedTid)));
                AddSales(lines, id);
                break;

            case eBookType.Drink:
                lines.Add((Localize.Get("Book_Material"), GetDrinkMaterials(id)));
                AddSales(lines, id);
                break;

            case eBookType.Facility:
                lines.Add((Localize.Get("Book_Placed"), Localize.Format("Book_PlacedCount", GetPlacedCount(id))));
                break;
        }
        return lines;
    }

    private static void AddSales(List<(string label, string value)> lines, int menuTid)
    {
        lines.Add((Localize.Get("Book_Price"), TextFormat.Gold(Model.Business.GetSalePrice(menuTid))));
        lines.Add((Localize.Get("Book_Sold"), Localize.Format("Common_Count", Model.Business.GetTotalSold(menuTid))));
    }

    // "원두, 우유 2" (물과 얼음도 적는다)
    private static string GetDrinkMaterials(int drinkTid)
    {
        var tids = Model.Drink.GetBaseIngredientTids(drinkTid).ToList();
        if (Model.Drink.GetIceCount(drinkTid) > 0)
            tids.Add(DrinkModel.ICE_INGREDIENT_TID);
        return string.Join(", ", tids.GroupBy(tid => tid).Select(g => g.Count() > 1 ? $"{Model.Storage.GetName(g.Key)} {g.Count()}" : Model.Storage.GetName(g.Key)));
    }

    // 가지고 있거나 지금 구할 길이 열려 있으면 찾은 것으로 본다.
    private static bool IsIngredientFound(int tid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(tid);
        if (row == null || Model.Storage.GetCount(tid) > 0)
            return row != null;
        switch (row.Place)
        {
            case eIngredientPlace.Farm:
            case eIngredientPlace.Ranch: return Model.Farm.IsSeedUnlocked(tid);
            case eIngredientPlace.Kitchen: return Model.Kitchen.GetMaker(tid)?.IsUnlocked.Value ?? false;
            default: return row.UnlockStage <= Model.Cafe.Stage.Value;
        }
    }

    private static int GetPlacedCount(int id) => Model.Kitchen.GetByFurniture(id) != null
        ? Model.Placement.GetPlacedCount(id, false) : Model.Placement.GetPlacementIds((eFurnitureType)id).Count;

    // 시설 기록의 그림: 놓은 것이 있으면 그 테마, 없으면 첫 테마.
    private static int GetFurnitureTid(int id)
    {
        if (Model.Kitchen.GetByFurniture(id) != null)
            return id;
        var type = (eFurnitureType)id;
        var placed = Model.Placement.GetPlacementIds(type);
        return placed.Count > 0 ? Model.Placement.GetRecord(placed[0]).Tid
            : GameInstance.Table.GetTable<FurnitureRow>().All.Values.Where(r => r.FurnitureType == type).OrderBy(r => r.Tid).FirstOrDefault()?.Tid ?? 0;
    }
}
