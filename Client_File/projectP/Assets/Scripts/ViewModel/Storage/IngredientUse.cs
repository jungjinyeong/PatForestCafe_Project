using System.Collections.Generic;
using System.Linq;
using CTable;

// 재료가 어디서 들어오고 어디에 쓰이는지(창고 설명, 태블릿, 재료 책, 밭 카드).
public static class IngredientUse
{
    // 이 재료를 쓰는 음료(ICE/HOT 짝은 하나로 본다). isKnownOnly면 배운 음료만.
    public static List<int> GetDrinks(int ingredientTid, bool isKnownOnly = true)
    {
        var drink = GameInstance.Model.Drink;
        return drink.GetAll().Select(d => d.Row.Tid)
            .Where(tid => (!isKnownOnly || GameInstance.Model.RecipeBook.IsDiscovered(tid)) && drink.GetBaseIngredientTids(tid).Contains(ingredientTid))
            .Select(drink.GetGroupTid).Distinct().OrderBy(tid => tid).ToList();
    }

    // 이 원재료로 만드는 가공품.
    public static List<ProcessRow> GetProducts(int ingredientTid) => GameInstance.Table.GetTable<ProcessRow>().All.Values
        .Where(p => p.RawTids.Contains(ingredientTid)).OrderBy(p => p.Tid).ToList();

    // 이 가공품으로 굽는 빵.
    public static List<DessertRow> GetBreads(int processedTid) => GameInstance.Table.GetTable<DessertRow>().All.Values
        .Where(b => b.ProcessedTid == processedTid).OrderBy(b => b.SortOrder).ToList();

    // "카페라테 외 3" / "치즈 외 1" / "쓰는 메뉴 없음"
    public static string GetSummary(int ingredientTid)
    {
        var storage = GameInstance.Model.Storage;
        var names = GetDrinks(ingredientTid).Select(GameInstance.Model.Drink.GetBaseName)
            .Concat(GetProducts(ingredientTid).Select(p => storage.GetName(p.Tid)))
            .Concat(GetBreads(ingredientTid).Select(b => storage.GetName(b.Tid))).ToList();
        if (names.Count == 0)
            return Localize.Get("Storage_NoUse");
        return names.Count == 1 ? names[0] : Localize.Format("Storage_UseMore", names[0], names.Count - 1);
    }

    // "목장 1, 2번" / "치즈공방" / "찍찍이" / "들어오는 곳이 없어요"
    public static string GetSourceText(int ingredientTid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(ingredientTid);
        switch (row?.Place)
        {
            case eIngredientPlace.Farm:
            case eIngredientPlace.Ranch:
                var slots = GameInstance.Model.Farm.GetSlots(row.Place).Where(s => s.IsUnlocked.Value && s.ItemTid.Value == ingredientTid).Select(s => s.Index).ToList();
                return slots.Count > 0 ? Localize.Format("Storage_SourceSlots", FarmModel.GetPlaceName(row.Place), string.Join(", ", slots)) : Localize.Get("Storage_NoSource");
            case eIngredientPlace.Kitchen:
                return GameInstance.Model.Kitchen.GetMaker(ingredientTid)?.Row.Name ?? Localize.Get("Storage_NoSource");
            case eIngredientPlace.Shop:
                return Localize.Get("Shop_NameZzik");
            default:
                return Localize.Get("Storage_NoSource");
        }
    }
}
