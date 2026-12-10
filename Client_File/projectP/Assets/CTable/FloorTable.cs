using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class FloorTable : TableBaseGroup<FloorRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 7) continue;

                var row = new FloorRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Name = values[1].Trim();
                row.FloorType = ParseEnum<eFloorType>(values[2].Trim(), i, "FloorType");
                row.UnlockOrder = int.TryParse(values[3].Trim(), out int _UnlockOrder) ? _UnlockOrder : 0;
                row.UnlockCost = long.TryParse(values[4].Trim(), out long _UnlockCost) ? _UnlockCost : 0;
                row.DescKey = Localize.MakeTableKey("Floor", "Desc", values[0].Trim());
                row.DescSource = values[5].Trim();
                row.MaxPlacement = int.TryParse(values[6].Trim(), out int _MaxPlacement) ? _MaxPlacement : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}