using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class StaffRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string NameKey;
        public string NameSource;
        public string Name => Localize.Get(NameKey, NameSource);
        public eStaffJob WishJob;
        public string CareerKey;
        public string CareerSource;
        public string Career => Localize.Get(CareerKey, CareerSource);
        public string CommentKey;
        public string CommentSource;
        public string Comment => Localize.Get(CommentKey, CommentSource);
        public string Look;
    }
}