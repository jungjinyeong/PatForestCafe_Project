using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class SeasonRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public float SaleRate;
        public float IceDrinkRate;
        public float HotDrinkRate;
        public string IslandPrefab;
    }
}