using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class NewsTable : TableBaseGroup<NewsRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 5) continue;

                var row = new NewsRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.Type = ParseEnum<eNewsType>(values[1].Trim(), i, "Type");
                row.Season = int.TryParse(values[2].Trim(), out int _Season) ? _Season : 0;
                row.TitleKey = Localize.MakeTableKey("News", "Title", values[0].Trim());
                row.TitleSource = values[3].Trim();
                row.BodyKey = Localize.MakeTableKey("News", "Body", values[0].Trim());
                row.BodySource = values[4].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}