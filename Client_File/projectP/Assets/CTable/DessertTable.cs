using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DessertTable : TableBaseGroup<DessertRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 9) continue;

                var row = new DessertRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.ProcessedTid = int.TryParse(values[2].Trim(), out int _ProcessedTid) ? _ProcessedTid : 0;
                row.ProcessedCount = int.TryParse(values[3].Trim(), out int _ProcessedCount) ? _ProcessedCount : 0;
                row.UnlockStage = int.TryParse(values[4].Trim(), out int _UnlockStage) ? _UnlockStage : 0;
                row.RecipePrice = long.TryParse(values[5].Trim(), out long _RecipePrice) ? _RecipePrice : 0;
                row.IsDefaultKnown = bool.TryParse(values[6].Trim(), out bool _IsDefaultKnown) && _IsDefaultKnown;
                row.SortOrder = int.TryParse(values[7].Trim(), out int _SortOrder) ? _SortOrder : 0;
                row.DescKey = Localize.MakeTableKey("Dessert", "Desc", values[0].Trim());
                row.DescSource = values[8].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}