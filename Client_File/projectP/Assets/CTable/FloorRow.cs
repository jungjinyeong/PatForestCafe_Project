using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class FloorRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public eFloorType FloorType;
        public int SortOrder;
        public int UnlockOrder;
        public long UnlockCost;
        public int UnlockStage;
        public bool IsReleased;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
        public int MaxPlacement;
    }
}