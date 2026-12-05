using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class IngredientFacilityRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string Name;
        public List<int> Ingredients;
        public string Desc;
    }
}