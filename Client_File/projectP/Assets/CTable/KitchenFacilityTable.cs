using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class KitchenFacilityTable : TableBaseGroup<KitchenFacilityRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 6) continue;

                var row = new KitchenFacilityRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NameKey = Localize.MakeTableKey("KitchenFacility", "Name", values[0].Trim());
                row.NameSource = values[1].Trim();
                row.DescKey = Localize.MakeTableKey("KitchenFacility", "Desc", values[0].Trim());
                row.DescSource = values[2].Trim();
                row.IsDefaultOpen = bool.TryParse(values[3].Trim(), out bool _IsDefaultOpen) && _IsDefaultOpen;
                row.DefaultProductTid = int.TryParse(values[4].Trim(), out int _DefaultProductTid) ? _DefaultProductTid : 0;
                row.FurnitureTid = int.TryParse(values[5].Trim(), out int _FurnitureTid) ? _FurnitureTid : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}