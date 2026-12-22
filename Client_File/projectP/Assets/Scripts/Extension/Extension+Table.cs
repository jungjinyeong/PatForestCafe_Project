using CTable;
using System.Collections.Generic;
using System.Linq;

namespace Extension
{
    public static class ExtensionTable
    {
        public static DrinkRow GetDrinkrow(this MenuItemRow menuItemRow)
        {
            return GameInstance.Table.Get<DrinkRow>(menuItemRow.Tid);
        }

        public static DessertRow GetDessertRow(this MenuItemRow menuItemRow)
        {
            return GameInstance.Table.Get<DessertRow>(menuItemRow.Tid);
        }

        // 테이블의 Tags 컬럼은 CSV 구분자(,)와 겹치지 않도록 '|'로 구분해 저장한다.
        public static IEnumerable<string> GetTags(this IngredientRow ingredientRow) => ParseTags(ingredientRow?.Tags);
        public static IEnumerable<string> GetTags(this DessertRow dessertRow) => ParseTags(dessertRow?.Tags);

        // 음료 제작(커피머신·레시피 연구소·배달)에 쓰는 재료인지. Both(우유 등 공용)도 포함.
        public static bool IsDrink(this IngredientRow ingredientRow) =>
            ingredientRow != null && (ingredientRow.Type == eIngredientType.Drink || ingredientRow.Type == eIngredientType.Both);

        // 빵 제작(오븐 반죽·미니게임)에 쓰는 재료인지. Both(우유 등 공용)도 포함.
        public static bool IsDessert(this IngredientRow ingredientRow) =>
            ingredientRow != null && (ingredientRow.Type == eIngredientType.Dessert || ingredientRow.Type == eIngredientType.Both);

        // DessertIngredient1~5 중 0이 아닌 재료 Tid(중복 포함, 순서 유지).
        public static List<int> GetIngredientTids(this DessertRow dessertRow)
        {
            var list = new List<int>();
            if (dessertRow == null) return list;

            foreach (int tid in new[] { dessertRow.DessertIngredient1, dessertRow.DessertIngredient2, dessertRow.DessertIngredient3, dessertRow.DessertIngredient4, dessertRow.DessertIngredient5 })
            {
                if (tid != 0) list.Add(tid);
            }
            return list;
        }

        private static IEnumerable<string> ParseTags(string tags)
        {
            if (string.IsNullOrEmpty(tags))
                return Enumerable.Empty<string>();

            return tags.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0);
        }

    }
}