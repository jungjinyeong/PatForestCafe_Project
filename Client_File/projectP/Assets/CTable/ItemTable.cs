using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class ItemTable : TableBaseGroup<ItemRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 6) continue;

                var row = new ItemRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.ItemType = ParseEnum<eItemType>(values[1].Trim(), i, "ItemType");
                row.ItemNameKey = Localize.MakeTableKey("Item", "ItemName", values[0].Trim());
                row.ItemNameSource = values[2].Trim();
                row.Atlas = values[3].Trim();
                row.Icon = values[4].Trim();
                row.Price = long.TryParse(values[5].Trim(), out long _Price) ? _Price : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}