using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class StaffLevelRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public long Wage;
    }
}