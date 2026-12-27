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
        public eIngredientKind Kind;
        public eIngredientPlace Place;
        public eCropKind CropKind;
        public string GrowerNameKey;
        public string GrowerNameSource;
        public string GrowerName => Localize.Get(GrowerNameKey, GrowerNameSource);
        public int UnlockStage;
        public long SeedPrice;
        public bool IsDefaultSeed;
        public long Price;
        public int StartCount;
        public bool IsInfinite;
        public bool IsDrink;
        public string Tags;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
        public string Atlas;
        public string Icon;
        public string Color;
    }
}