using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class StageRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public int NeedExp;
        public float GuestPerHour;
        public float BreadBuyRate;
        public int FarmSlotMax;
        public int RanchSlotMax;
        public int FacilityMax;
        public int OvenMax;
        public int TrayMax;
        public int StaffLevelMax;
        public int StaffMax;
        public long FarmSlotCost;
        public long RanchSlotCost;
        public long HireCost;
        public long StaffLevelCost;
        public long FacilityCost;
        public long OvenCost;
        public long TrayCost;
    }
}