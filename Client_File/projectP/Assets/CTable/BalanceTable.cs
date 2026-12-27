using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class BalanceTable : TableBaseGroup<BalanceRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 5) continue;

                var row = new BalanceRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Key = values[1].Trim();
                row.Value = float.TryParse(values[2].Trim(), out float _Value) ? _Value : 0f;

                AddRow(row.Tid, row);
            }
        }
    }
}