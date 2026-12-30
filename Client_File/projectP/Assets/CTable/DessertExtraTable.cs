using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class DessertExtraTable : TableBaseGroup<DessertExtraRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 4) continue;

                var row = new DessertExtraRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Value = int.TryParse(values[2].Trim(), out int _Value) ? _Value : 0;
                row.SortOrder = int.TryParse(values[3].Trim(), out int _SortOrder) ? _SortOrder : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}