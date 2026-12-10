using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class ItemMoneyTable : TableBaseGroup<ItemMoneyRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 3) continue;

                var row = new ItemMoneyRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.MoneyType = ParseEnum<eMoneyType>(values[2].Trim(), i, "MoneyType");

                AddRow(row.Tid, row);
            }
        }
    }
}