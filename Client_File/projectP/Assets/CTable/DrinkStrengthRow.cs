using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class DrinkStrengthRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public string Level1Key;
        public string Level1Source;
        public string Level1 => Localize.Get(Level1Key, Level1Source);
        public string Level2Key;
        public string Level2Source;
        public string Level2 => Localize.Get(Level2Key, Level2Source);
        public string Level3Key;
        public string Level3Source;
        public string Level3 => Localize.Get(Level3Key, Level3Source);
        public string Hint1Key;
        public string Hint1Source;
        public string Hint1 => Localize.Get(Hint1Key, Hint1Source);
        public string Hint2Key;
        public string Hint2Source;
        public string Hint2 => Localize.Get(Hint2Key, Hint2Source);
        public string Hint3Key;
        public string Hint3Source;
        public string Hint3 => Localize.Get(Hint3Key, Hint3Source);
        public string ReviewKey;
        public string ReviewSource;
        public string Review => Localize.Get(ReviewKey, ReviewSource);
        public List<int> Ingredients;
    }
}