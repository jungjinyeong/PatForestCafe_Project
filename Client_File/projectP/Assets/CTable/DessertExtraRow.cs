using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class DessertExtraRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public int Value;
        public int SortOrder;
    }
}