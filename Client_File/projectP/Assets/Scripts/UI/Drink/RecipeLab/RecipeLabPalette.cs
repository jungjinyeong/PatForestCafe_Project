using System.Collections.Generic;
using UnityEngine;

// 레시피 연구소 재료 색(DrinkIngredient.csv Color, RRGGBB). 컵 액체·노트 연출에서 쓴다.
public static class RecipeLabPalette
{
    private static readonly Color32 FALLBACK = new Color32(0xC0, 0x92, 0x4E, 0xFF);
    private static readonly Dictionary<int, Color32> sCache = new();

    public static Color32 Get(int ingredientTid)
    {
        if (sCache.TryGetValue(ingredientTid, out var cached))
            return cached;

        var row = GameInstance.Table.Get<CTable.DrinkIngredientRow>(ingredientTid);
        var color = FALLBACK;
        if (row != null && !string.IsNullOrEmpty(row.Color) && ColorUtility.TryParseHtmlString("#" + row.Color, out var parsed))
            color = parsed;

        sCache[ingredientTid] = color;
        return color;
    }
}
