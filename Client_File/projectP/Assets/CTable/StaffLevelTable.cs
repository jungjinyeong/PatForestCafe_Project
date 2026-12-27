using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class StaffLevelTable : TableBaseGroup<StaffLevelRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 2) continue;

                var row = new StaffLevelRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Wage = long.TryParse(values[1].Trim(), out long _Wage) ? _Wage : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}