using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class StaffRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public float WorkSpeed;
    }
}