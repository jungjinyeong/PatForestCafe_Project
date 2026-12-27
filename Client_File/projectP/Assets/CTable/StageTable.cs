using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{
    public class StageTable : TableBaseGroup<StageRow>
    {
        public override void Load(string[] lines)
        {
            for (int i = 3; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < 18) continue;

                var row = new StageRow();
                row.Tid = int.TryParse(values[0].Trim(), out int _Tid) ? _Tid : 0;
                row.NeedExp = int.TryParse(values[1].Trim(), out int _NeedExp) ? _NeedExp : 0;
                row.GuestPerHour = float.TryParse(values[2].Trim(), out float _GuestPerHour) ? _GuestPerHour : 0f;
                row.BreadBuyRate = float.TryParse(values[3].Trim(), out float _BreadBuyRate) ? _BreadBuyRate : 0f;
                row.FarmSlotMax = int.TryParse(values[4].Trim(), out int _FarmSlotMax) ? _FarmSlotMax : 0;
                row.RanchSlotMax = int.TryParse(values[5].Trim(), out int _RanchSlotMax) ? _RanchSlotMax : 0;
                row.FacilityMax = int.TryParse(values[6].Trim(), out int _FacilityMax) ? _FacilityMax : 0;
                row.OvenMax = int.TryParse(values[7].Trim(), out int _OvenMax) ? _OvenMax : 0;
                row.TrayMax = int.TryParse(values[8].Trim(), out int _TrayMax) ? _TrayMax : 0;
                row.StaffLevelMax = int.TryParse(values[9].Trim(), out int _StaffLevelMax) ? _StaffLevelMax : 0;
                row.StaffMax = int.TryParse(values[10].Trim(), out int _StaffMax) ? _StaffMax : 0;
                row.FarmSlotCost = long.TryParse(values[11].Trim(), out long _FarmSlotCost) ? _FarmSlotCost : 0;
                row.RanchSlotCost = long.TryParse(values[12].Trim(), out long _RanchSlotCost) ? _RanchSlotCost : 0;
                row.HireCost = long.TryParse(values[13].Trim(), out long _HireCost) ? _HireCost : 0;
                row.StaffLevelCost = long.TryParse(values[14].Trim(), out long _StaffLevelCost) ? _StaffLevelCost : 0;
                row.FacilityCost = long.TryParse(values[15].Trim(), out long _FacilityCost) ? _FacilityCost : 0;
                row.OvenCost = long.TryParse(values[16].Trim(), out long _OvenCost) ? _OvenCost : 0;
                row.TrayCost = long.TryParse(values[17].Trim(), out long _TrayCost) ? _TrayCost : 0;

                AddRow(row.Tid, row);
            }
        }
    }
}