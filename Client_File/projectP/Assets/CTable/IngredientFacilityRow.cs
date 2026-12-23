using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class IngredientFacilityRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public List<int> Ingredients;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
        public List<int> MachineTids;
    }
}