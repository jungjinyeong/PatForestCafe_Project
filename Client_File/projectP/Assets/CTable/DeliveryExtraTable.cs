using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DeliveryExtraTable : TableBaseGroup<DeliveryExtraRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 6) continue;

                var row = new DeliveryExtraRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("DeliveryExtra", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.IngredientTid = int.TryParse(values[2].Trim(), out int _IngredientTid) ? _IngredientTid : 0;
                row.SmallCount = int.TryParse(values[3].Trim(), out int _SmallCount) ? _SmallCount : 0;
                row.LargeCount = int.TryParse(values[4].Trim(), out int _LargeCount) ? _LargeCount : 0;
                row.Icon = values[5].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}