using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DrinkIngredientTable : TableBaseGroup<DrinkIngredientRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 10) continue;

                var row = new DrinkIngredientRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("DrinkIngredient", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Price = long.TryParse(values[2].Trim(), out long _Price) ? _Price : 0;
                row.Tags = values[3].Trim();
                row.DescKey = Localize.MakeTableKey("DrinkIngredient", "Desc", values[0].Trim());
                row.DescSource = values[4].Trim();
                row.Atlas = values[5].Trim();
                row.Icon = values[6].Trim();
                row.IsTopping = bool.TryParse(values[7].Trim(), out bool _IsTopping) && _IsTopping;
                row.IsInfinite = bool.TryParse(values[8].Trim(), out bool _IsInfinite) && _IsInfinite;
                row.Color = values[9].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}