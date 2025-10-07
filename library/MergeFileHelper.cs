using log4net;
using System.Collections.Generic;
using System.Reflection;

namespace Library
{
    public class MergeFileHelper
    {

        private static MergeFileHelper instance;
        private readonly List<string> MergeFileList;

        private MergeFileHelper()
        {
            MergeFileList = new List<string>();
        }

        public static MergeFileHelper Instance
        {
            get
            {
                if (instance == null)
                    instance = new MergeFileHelper();
                return instance;
            }
        }

        public void AddFile(string BaseFileName)
        {
            MergeFileList.Add(BaseFileName);
        }

        public bool InUse(string BaseFileName)
        {
            bool contains = MergeFileList.Contains(BaseFileName);

            return contains;
        }

        public bool RemoveFile(string BaseFileName)
        {
            bool removed = MergeFileList.Remove(BaseFileName);

            return removed;
        }
    }
}