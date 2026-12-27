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

        private static IEnumerable<string> ParseTags(string tags)
        {
            if (string.IsNullOrEmpty(tags))
                return Enumerable.Empty<string>();

            return tags.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0);
        }

    }
}