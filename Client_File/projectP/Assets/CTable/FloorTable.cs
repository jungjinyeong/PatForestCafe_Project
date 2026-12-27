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
                if (values.Length < 10) continue;

                var row = new FloorRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Floor", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.FloorType = ParseEnum<eFloorType>(values[2].Trim(), i, "FloorType");
                row.SortOrder = int.TryParse(values[3].Trim(), out int _SortOrder) ? _SortOrder : 0;
                row.UnlockOrder = int.TryParse(values[4].Trim(), out int _UnlockOrder) ? _UnlockOrder : 0;
                row.UnlockCost = long.TryParse(values[5].Trim(), out long _UnlockCost) ? _UnlockCost : 0;
                row.UnlockStage = int.TryParse(values[6].Trim(), out int _UnlockStage) ? _UnlockStage : 0;
                row.IsReleased = bool.TryParse(values[7].Trim(), out bool _IsReleased) && _IsReleased;
                row.DescKey = Localize.MakeTableKey("Floor", "Desc", values[0].Trim());
                row.DescSource = values[8].Trim();
                row.MaxPlacement = int.TryParse(values[9].Trim(), out int _MaxPlacement) ? _MaxPlacement : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}