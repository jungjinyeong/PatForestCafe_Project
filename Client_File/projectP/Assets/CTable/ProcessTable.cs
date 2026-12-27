using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class ProcessTable : TableBaseGroup<ProcessRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 4) continue;

                var row = new ProcessRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.FacilityTid = int.TryParse(values[1].Trim(), out int _FacilityTid) ? _FacilityTid : 0;
                row.RawTids = string.IsNullOrEmpty(values[2].Trim()) ? new List<int>() : values[2].Trim().Split('|').Select(int.Parse).ToList();
                row.RawCounts = string.IsNullOrEmpty(values[3].Trim()) ? new List<int>() : values[3].Trim().Split('|').Select(int.Parse).ToList();

                AddRow(row.Tid, row);
            }
        }
    }
}