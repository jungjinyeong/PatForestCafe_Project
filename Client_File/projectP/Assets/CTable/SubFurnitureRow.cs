using System;
using System.Collections.Generic;

namespace CTable
{
    [Serializable]
    public class SubFurnitureRow : TableBaseRow
    {
        public override int key => Tid;
        public int Tid;
        public string Name;
        public string Atlas;
        public string Icon;
        public string VisualPath;
        public long Price;
        public int Width;
        public int Height;
        public int AllowedGroupId;
        public eFurnitureCategory Category;
    }
}