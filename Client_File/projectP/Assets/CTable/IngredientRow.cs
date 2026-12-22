using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class IngredientRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public eIngredientType Type;
        public long Price;
        public string Category;
        public int Grade;
        public string Tags;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
        public string Atlas;
        public string Icon;
        public bool IsTopping;
        public bool IsInfinite;
        public string Color;
    }
}