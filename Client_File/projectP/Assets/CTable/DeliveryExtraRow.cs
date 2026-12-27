using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class DeliveryExtraRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public int IngredientTid;
        public int SmallCount;
        public int LargeCount;
        public string Icon;
    }
}