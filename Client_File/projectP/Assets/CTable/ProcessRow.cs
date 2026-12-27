using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class ProcessRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public int FacilityTid;
        public List<int> RawTids;
        public List<int> RawCounts;
    }
}