using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class WeatherTable : TableBaseGroup<WeatherRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 8) continue;

                var row = new WeatherRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Weather", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Icon = values[2].Trim();
                row.DescKey = Localize.MakeTableKey("Weather", "Desc", values[0].Trim());
                row.DescSource = values[3].Trim();
                row.SpringWeight = int.TryParse(values[4].Trim(), out int _SpringWeight) ? _SpringWeight : 0;
                row.SummerWeight = int.TryParse(values[5].Trim(), out int _SummerWeight) ? _SummerWeight : 0;
                row.AutumnWeight = int.TryParse(values[6].Trim(), out int _AutumnWeight) ? _AutumnWeight : 0;
                row.WinterWeight = int.TryParse(values[7].Trim(), out int _WinterWeight) ? _WinterWeight : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}