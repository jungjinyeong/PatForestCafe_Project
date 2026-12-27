using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DrinkTable : TableBaseGroup<DrinkRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 12) continue;

                var row = new DrinkRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Drink", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.DrinkType = ParseEnum<eDrinkType>(values[2].Trim(), i, "DrinkType");
                row.DrinkTempType = ParseEnum<eDrinkTempType>(values[3].Trim(), i, "DrinkTempType");
                row.DrinkIngredient1 = int.TryParse(values[4].Trim(), out int _DrinkIngredient1) ? _DrinkIngredient1 : 0;
                row.DrinkIngredient2 = int.TryParse(values[5].Trim(), out int _DrinkIngredient2) ? _DrinkIngredient2 : 0;
                row.DrinkIngredient3 = int.TryParse(values[6].Trim(), out int _DrinkIngredient3) ? _DrinkIngredient3 : 0;
                row.DrinkIngredient4 = int.TryParse(values[7].Trim(), out int _DrinkIngredient4) ? _DrinkIngredient4 : 0;
                row.DrinkIngredient5 = int.TryParse(values[8].Trim(), out int _DrinkIngredient5) ? _DrinkIngredient5 : 0;
                row.Weight = int.TryParse(values[9].Trim(), out int _Weight) ? _Weight : 0;
                row.DescKey = Localize.MakeTableKey("Drink", "Desc", values[0].Trim());
                row.DescSource = values[10].Trim();
                row.IsDefaultKnown = bool.TryParse(values[11].Trim(), out bool _IsDefaultKnown) && _IsDefaultKnown;

                AddRow(row.Tid, row);
            }
        }
    }
}