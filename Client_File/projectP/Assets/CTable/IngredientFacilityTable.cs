using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class IngredientFacilityTable : TableBaseGroup<IngredientFacilityRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 5) continue;

                var row = new IngredientFacilityRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("IngredientFacility", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Ingredients = string.IsNullOrEmpty(values[2].Trim()) ? new List<int>() : values[2].Trim().Split('|').Select(int.Parse).ToList();
                row.DescKey = Localize.MakeTableKey("IngredientFacility", "Desc", values[0].Trim());
                row.DescSource = values[3].Trim();
                row.MachineTids = string.IsNullOrEmpty(values[4].Trim()) ? new List<int>() : values[4].Trim().Split('|').Select(int.Parse).ToList();

                AddRow(row.Tid, row);
            }
        }
    }
}