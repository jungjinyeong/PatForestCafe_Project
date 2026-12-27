using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class WeatherRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public string Icon;
        public string DescKey;
        public string DescSource;
        public string Desc => Localize.Get(DescKey, DescSource);
        public int SpringWeight;
        public int SummerWeight;
        public int AutumnWeight;
        public int WinterWeight;
    }
}