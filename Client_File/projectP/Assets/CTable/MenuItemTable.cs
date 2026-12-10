using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class MenuItemTable : TableBaseGroup<MenuItemRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 6) continue;

                var row = new MenuItemRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("MenuItem", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Atlas = values[2].Trim();
                row.Icon = values[3].Trim();
                row.Price = long.TryParse(values[4].Trim(), out long _Price) ? _Price : 0;
                row.HandIcon = values[5].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}