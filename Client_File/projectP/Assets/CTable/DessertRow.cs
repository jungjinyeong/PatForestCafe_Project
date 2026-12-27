using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class DessertRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public int ProcessedTid;
        public int ProcessedCount;
        public int UnlockStage;
        public long RecipePrice;
        public bool IsDefaultKnown;
        public int SortOrder;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
    }
}