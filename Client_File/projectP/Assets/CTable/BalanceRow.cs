using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class BalanceRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string Key;
        public float Value;
    }
}