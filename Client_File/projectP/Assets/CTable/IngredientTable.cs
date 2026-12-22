using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class IngredientTable : TableBaseGroup<IngredientRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 13) continue;

                var row = new IngredientRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Ingredient", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Type = ParseEnum<eIngredientType>(values[2].Trim(), i, "Type");
                row.Price = long.TryParse(values[3].Trim(), out long _Price) ? _Price : 0;
                row.Category = values[4].Trim();
                row.Grade = int.TryParse(values[5].Trim(), out int _Grade) ? _Grade : 0;
                row.Tags = values[6].Trim();
                row.DescKey = Localize.MakeTableKey("Ingredient", "Desc", values[0].Trim());
                row.DescSource = values[7].Trim();
                row.Atlas = values[8].Trim();
                row.Icon = values[9].Trim();
                row.IsTopping = bool.TryParse(values[10].Trim(), out bool _IsTopping) && _IsTopping;
                row.IsInfinite = bool.TryParse(values[11].Trim(), out bool _IsInfinite) && _IsInfinite;
                row.Color = values[12].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}