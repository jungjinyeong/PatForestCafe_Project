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
                string[] values = line.Split(',');
                if (values.Length < 4) continue;

                var row = new IngredientFacilityRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Name = values[1].Trim();
                row.Ingredients = string.IsNullOrEmpty(values[2].Trim()) ? new List<int>() : values[2].Trim().Split('|').Select(int.Parse).ToList();
                row.Desc = values[3].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}