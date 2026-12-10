using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class MenuItemRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public string Atlas;
        public string Icon;
        public long Price;
        public string HandIcon;
    }
}