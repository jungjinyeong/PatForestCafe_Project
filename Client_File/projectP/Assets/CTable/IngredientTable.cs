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
                if (values.Length < 18) continue;

                var row = new IngredientRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Ingredient", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Kind = ParseEnum<eIngredientKind>(values[2].Trim(), i, "Kind");
                row.Place = ParseEnum<eIngredientPlace>(values[3].Trim(), i, "Place");
                row.CropKind = ParseEnum<eCropKind>(values[4].Trim(), i, "CropKind");
                row.GrowerNameKey = Localize.MakeTableKey("Ingredient", "GrowerName", values[0].Trim());
                row.GrowerNameSource = values[5].Trim();
                row.UnlockStage = int.TryParse(values[6].Trim(), out int _UnlockStage) ? _UnlockStage : 0;
                row.SeedPrice = long.TryParse(values[7].Trim(), out long _SeedPrice) ? _SeedPrice : 0;
                row.IsDefaultSeed = bool.TryParse(values[8].Trim(), out bool _IsDefaultSeed) && _IsDefaultSeed;
                row.Price = long.TryParse(values[9].Trim(), out long _Price) ? _Price : 0;
                row.StartCount = int.TryParse(values[10].Trim(), out int _StartCount) ? _StartCount : 0;
                row.IsInfinite = bool.TryParse(values[11].Trim(), out bool _IsInfinite) && _IsInfinite;
                row.IsDrink = bool.TryParse(values[12].Trim(), out bool _IsDrink) && _IsDrink;
                row.Tags = values[13].Trim();
                row.DescKey = Localize.MakeTableKey("Ingredient", "Desc", values[0].Trim());
                row.DescSource = values[14].Trim();
                row.Atlas = values[15].Trim();
                row.Icon = values[16].Trim();
                row.Color = values[17].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}