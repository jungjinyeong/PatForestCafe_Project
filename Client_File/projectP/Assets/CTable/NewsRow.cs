using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class NewsRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public eNewsType Type;
        public int Season;
        public string TitleKey;
        public string TitleSource;
        public string Title => Localize.Get(TitleKey, TitleSource);
        public string BodyKey;
        public string BodySource;
        public string Body => Localize.Get(BodyKey, BodySource);
    }
}