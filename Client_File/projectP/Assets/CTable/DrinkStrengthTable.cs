using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DrinkStrengthTable : TableBaseGroup<DrinkStrengthRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 10) continue;

                var row = new DrinkStrengthRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("DrinkStrength", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Level1Key = Localize.MakeTableKey("DrinkStrength", "Level1", values[0].Trim());
                row.Level1Source = values[2].Trim();
                row.Level2Key = Localize.MakeTableKey("DrinkStrength", "Level2", values[0].Trim());
                row.Level2Source = values[3].Trim();
                row.Level3Key = Localize.MakeTableKey("DrinkStrength", "Level3", values[0].Trim());
                row.Level3Source = values[4].Trim();
                row.Hint1Key = Localize.MakeTableKey("DrinkStrength", "Hint1", values[0].Trim());
                row.Hint1Source = values[5].Trim();
                row.Hint2Key = Localize.MakeTableKey("DrinkStrength", "Hint2", values[0].Trim());
                row.Hint2Source = values[6].Trim();
                row.Hint3Key = Localize.MakeTableKey("DrinkStrength", "Hint3", values[0].Trim());
                row.Hint3Source = values[7].Trim();
                row.ReviewKey = Localize.MakeTableKey("DrinkStrength", "Review", values[0].Trim());
                row.ReviewSource = values[8].Trim();
                row.Ingredients = string.IsNullOrEmpty(values[9].Trim()) ? new List<int>() : values[9].Trim().Split('|').Select(int.Parse).ToList();

                AddRow(row.Tid, row);
            }
        }
    }
}