using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class FurnitureTable : TableBaseGroup<FurnitureRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 15) continue;

                var row = new FurnitureRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("Furniture", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.Atlas = values[2].Trim();
                row.Icon = values[3].Trim();
                row.VisualPath = values[4].Trim();
                row.Price = long.TryParse(values[5].Trim(), out long _Price) ? _Price : 0;
                row.Width = int.TryParse(values[6].Trim(), out int _Width) ? _Width : 0;
                row.Height = int.TryParse(values[7].Trim(), out int _Height) ? _Height : 0;
                row.GroupId = int.TryParse(values[8].Trim(), out int _GroupId) ? _GroupId : 0;
                row.FixedType = ParseEnum<eFurnitureFixedType>(values[9].Trim(), i, "FixedType");
                row.LayoutOrder = int.TryParse(values[10].Trim(), out int _LayoutOrder) ? _LayoutOrder : 0;
                row.FurnitureType = ParseEnum<eFurnitureType>(values[11].Trim(), i, "FurnitureType");
                row.Category = ParseEnum<eFurnitureCategory>(values[12].Trim(), i, "Category");
                row.UseIncome = int.TryParse(values[13].Trim(), out int _UseIncome) ? _UseIncome : 0;
                row.DescKey = Localize.MakeTableKey("Furniture", "Desc", values[0].Trim());
                row.DescSource = values[14].Trim();

                AddRow(row.Tid, row);
            }
        }
    }
}