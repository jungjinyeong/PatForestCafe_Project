using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class FurnitureRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public string Atlas;
        public string Icon;
        public string VisualPath;
        public long Price;
        public int Width;
        public int Height;
        public int GroupId;
        public eFurnitureFixedType FixedType;
        public int LayoutOrder;
        public eFurnitureType FurnitureType;
        public eFurnitureCategory Category;
        public int UseIncome;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
    }
}